using Demarbit.Shared.Api.Constants;
using Demarbit.Shared.Api.Middleware;
using Microsoft.AspNetCore.Http;

namespace Demarbit.Shared.Api.Tests.Middleware;

public class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithExistingHeader_UsesProvidedCorrelationId()
    {
        var expectedId = "existing-correlation-id";
        var context = new DefaultHttpContext();
        context.Request.Headers[HttpHeaders.CorrelationId] = expectedId;
        var nextCalled = false;
        var middleware = new CorrelationIdMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(expectedId, context.Items[CorrelationIdMiddleware.HttpContextItemKey]);
        Assert.Equal(expectedId, context.Response.Headers[HttpHeaders.CorrelationId].ToString());
    }

    [Fact]
    public async Task InvokeAsync_WithoutHeader_GeneratesNewCorrelationId()
    {
        var context = new DefaultHttpContext();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var correlationId = context.Items[CorrelationIdMiddleware.HttpContextItemKey] as string;
        Assert.NotNull(correlationId);
        Assert.NotEmpty(correlationId);
        // Generated GUID format "N" is 32 hex characters without dashes
        Assert.Equal(32, correlationId.Length);
    }

    [Fact]
    public async Task InvokeAsync_WithEmptyHeader_GeneratesNewCorrelationId()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HttpHeaders.CorrelationId] = "";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var correlationId = context.Items[CorrelationIdMiddleware.HttpContextItemKey] as string;
        Assert.NotNull(correlationId);
        Assert.Equal(32, correlationId.Length);
    }

    [Fact]
    public async Task InvokeAsync_WithWhitespaceHeader_GeneratesNewCorrelationId()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[HttpHeaders.CorrelationId] = "   ";
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var correlationId = context.Items[CorrelationIdMiddleware.HttpContextItemKey] as string;
        Assert.NotNull(correlationId);
        Assert.Equal(32, correlationId.Length);
    }

    [Fact]
    public async Task InvokeAsync_StoresCorrelationIdInHttpContextItems()
    {
        var context = new DefaultHttpContext();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        Assert.True(context.Items.ContainsKey(CorrelationIdMiddleware.HttpContextItemKey));
    }

    [Fact]
    public async Task InvokeAsync_WritesCorrelationIdToResponseHeader()
    {
        var context = new DefaultHttpContext();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        var responseHeader = context.Response.Headers[HttpHeaders.CorrelationId].ToString();
        var storedId = context.Items[CorrelationIdMiddleware.HttpContextItemKey] as string;
        Assert.Equal(storedId, responseHeader);
    }

    [Fact]
    public async Task InvokeAsync_CallsNextMiddleware()
    {
        var context = new DefaultHttpContext();
        var nextCalled = false;
        var middleware = new CorrelationIdMiddleware(_ => { nextCalled = true; return Task.CompletedTask; });

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
    }

    [Fact]
    public void HttpContextItemKey_HasExpectedValue()
    {
        Assert.Equal("Demarbit.CorrelationId", CorrelationIdMiddleware.HttpContextItemKey);
    }
}
