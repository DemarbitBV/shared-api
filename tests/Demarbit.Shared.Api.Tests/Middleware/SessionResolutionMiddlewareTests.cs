using System.Security.Claims;
using Demarbit.Shared.Api.Contracts;
using Demarbit.Shared.Api.Middleware;
using Demarbit.Shared.Domain.Contracts;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Demarbit.Shared.Api.Tests.Middleware;

public class SessionResolutionMiddlewareTests
{
    private readonly ICurrentUserProvider _userProvider = Substitute.For<ICurrentUserProvider>();
    private readonly ICurrentTenantProvider _tenantProvider = Substitute.For<ICurrentTenantProvider>();

    [Fact]
    public async Task InvokeAsync_WithResolverAndAuthenticatedUser_CallsResolver()
    {
        var resolver = Substitute.For<ISessionResolver>();
        var context = CreateAuthenticatedContext();
        var nextCalled = false;
        var middleware = new SessionResolutionMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, _userProvider, _tenantProvider, resolver);

        await resolver.Received(1).ResolveAsync(context, context.User, _userProvider, _tenantProvider);
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_WithNullResolver_SkipsResolution()
    {
        var context = CreateAuthenticatedContext();
        var nextCalled = false;
        var middleware = new SessionResolutionMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, _userProvider, _tenantProvider, resolver: null);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_WithUnauthenticatedUser_SkipsResolution()
    {
        var resolver = Substitute.For<ISessionResolver>();
        var context = new DefaultHttpContext(); // unauthenticated by default
        var nextCalled = false;
        var middleware = new SessionResolutionMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, _userProvider, _tenantProvider, resolver);

        await resolver.DidNotReceive().ResolveAsync(
            Arg.Any<HttpContext>(),
            Arg.Any<ClaimsPrincipal>(),
            Arg.Any<ICurrentUserProvider>(),
            Arg.Any<ICurrentTenantProvider>());
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_AlwaysCallsNextMiddleware_EvenWhenResolverIsNull()
    {
        var context = new DefaultHttpContext();
        var nextCalled = false;
        var middleware = new SessionResolutionMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context, _userProvider, _tenantProvider);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_WithResolverButNoIdentity_SkipsResolution()
    {
        var resolver = Substitute.For<ISessionResolver>();
        var context = new DefaultHttpContext();
        // User exists but Identity is null
        var middleware = new SessionResolutionMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context, _userProvider, _tenantProvider, resolver);

        await resolver.DidNotReceive().ResolveAsync(
            Arg.Any<HttpContext>(),
            Arg.Any<ClaimsPrincipal>(),
            Arg.Any<ICurrentUserProvider>(),
            Arg.Any<ICurrentTenantProvider>());
    }

    private static DefaultHttpContext CreateAuthenticatedContext()
    {
        var context = new DefaultHttpContext();
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())],
            "TestAuth");
        context.User = new ClaimsPrincipal(identity);
        return context;
    }
}
