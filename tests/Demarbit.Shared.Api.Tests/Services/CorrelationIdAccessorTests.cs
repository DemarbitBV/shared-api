using Demarbit.Shared.Api.Middleware;
using Demarbit.Shared.Api.Services;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Demarbit.Shared.Api.Tests.Services;

public class CorrelationIdAccessorTests
{
    [Fact]
    public void CorrelationId_WhenStoredInHttpContext_ReturnsValue()
    {
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        httpContext.Items[CorrelationIdMiddleware.HttpContextItemKey] = "test-correlation-id";
        httpContextAccessor.HttpContext.Returns(httpContext);
        var accessor = new CorrelationIdAccessor(httpContextAccessor);

        var result = accessor.CorrelationId;

        Assert.Equal("test-correlation-id", result);
    }

    [Fact]
    public void CorrelationId_WhenHttpContextIsNull_ReturnsNull()
    {
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        httpContextAccessor.HttpContext.Returns((HttpContext?)null);
        var accessor = new CorrelationIdAccessor(httpContextAccessor);

        var result = accessor.CorrelationId;

        Assert.Null(result);
    }

    [Fact]
    public void CorrelationId_WhenKeyNotInItems_ReturnsNull()
    {
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        httpContextAccessor.HttpContext.Returns(httpContext);
        var accessor = new CorrelationIdAccessor(httpContextAccessor);

        var result = accessor.CorrelationId;

        Assert.Null(result);
    }

    [Fact]
    public void CorrelationId_WhenItemValueIsNotString_ReturnsNull()
    {
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        httpContext.Items[CorrelationIdMiddleware.HttpContextItemKey] = 12345; // not a string
        httpContextAccessor.HttpContext.Returns(httpContext);
        var accessor = new CorrelationIdAccessor(httpContextAccessor);

        var result = accessor.CorrelationId;

        Assert.Null(result);
    }
}
