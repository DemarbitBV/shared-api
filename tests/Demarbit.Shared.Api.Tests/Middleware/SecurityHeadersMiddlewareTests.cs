using Demarbit.Shared.Api.Configuration;
using Demarbit.Shared.Api.Constants;
using Demarbit.Shared.Api.Middleware;
using Microsoft.AspNetCore.Http;
using MSOptions = Microsoft.Extensions.Options;

namespace Demarbit.Shared.Api.Tests.Middleware;

public class SecurityHeadersMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithDefaults_AppliesAllSecurityHeaders()
    {
        var context = new DefaultHttpContext();
        var options = MSOptions.Options.Create(new SecurityHeadersOptions());
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, options);

        await middleware.InvokeAsync(context);

        Assert.Equal("nosniff", context.Response.Headers[HttpHeaders.XContentTypeOptions]);
        Assert.Equal("DENY", context.Response.Headers[HttpHeaders.XFrameOptions]);
        Assert.Equal("strict-origin-when-cross-origin", context.Response.Headers[HttpHeaders.ReferrerPolicy]);
        Assert.Equal("geolocation=(), microphone=(), camera=()", context.Response.Headers[HttpHeaders.PermissionsPolicy]);
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", context.Response.Headers[HttpHeaders.ContentSecurityPolicy]);
        Assert.Equal("max-age=31536000; includeSubDomains", context.Response.Headers[HttpHeaders.StrictTransportSecurity]);
        Assert.Equal("none", context.Response.Headers[HttpHeaders.XPermittedCrossDomainPolicies]);
    }

    [Fact]
    public async Task InvokeAsync_WithNullHeaders_SkipsThoseHeaders()
    {
        var context = new DefaultHttpContext();
        var securityOptions = new SecurityHeadersOptions
        {
            XContentTypeOptions = null,
            XFrameOptions = null,
            ReferrerPolicy = null,
            PermissionsPolicy = null,
            ContentSecurityPolicy = null,
            StrictTransportSecurity = null,
            XPermittedCrossDomainPolicies = null
        };
        var options = MSOptions.Options.Create(securityOptions);
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, options);

        await middleware.InvokeAsync(context);

        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.XContentTypeOptions));
        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.XFrameOptions));
        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.ReferrerPolicy));
        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.PermissionsPolicy));
        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.ContentSecurityPolicy));
        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.StrictTransportSecurity));
        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.XPermittedCrossDomainPolicies));
    }

    [Fact]
    public async Task InvokeAsync_WithPartialNullHeaders_AppliesOnlyNonNullHeaders()
    {
        var context = new DefaultHttpContext();
        var securityOptions = new SecurityHeadersOptions
        {
            StrictTransportSecurity = null, // disabled
            XFrameOptions = "SAMEORIGIN"    // custom value
        };
        var options = MSOptions.Options.Create(securityOptions);
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, options);

        await middleware.InvokeAsync(context);

        Assert.False(context.Response.Headers.ContainsKey(HttpHeaders.StrictTransportSecurity));
        Assert.Equal("SAMEORIGIN", context.Response.Headers[HttpHeaders.XFrameOptions]);
        // Other defaults should still be applied
        Assert.Equal("nosniff", context.Response.Headers[HttpHeaders.XContentTypeOptions]);
    }

    [Fact]
    public async Task InvokeAsync_CallsNextMiddleware()
    {
        var context = new DefaultHttpContext();
        var nextCalled = false;
        var options = MSOptions.Options.Create(new SecurityHeadersOptions());
        var middleware = new SecurityHeadersMiddleware(
            _ => { nextCalled = true; return Task.CompletedTask; }, options);

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_WithCustomValues_AppliesCustomValues()
    {
        var context = new DefaultHttpContext();
        var securityOptions = new SecurityHeadersOptions
        {
            ContentSecurityPolicy = "default-src 'self'",
            XFrameOptions = "SAMEORIGIN"
        };
        var options = MSOptions.Options.Create(securityOptions);
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask, options);

        await middleware.InvokeAsync(context);

        Assert.Equal("default-src 'self'", context.Response.Headers[HttpHeaders.ContentSecurityPolicy]);
        Assert.Equal("SAMEORIGIN", context.Response.Headers[HttpHeaders.XFrameOptions]);
    }
}
