using Demarbit.Shared.Api.Configuration;
using Demarbit.Shared.Api.Contracts;
using Demarbit.Shared.Api.Filters;
using Demarbit.Shared.Application.Exceptions;
using Demarbit.Shared.Application.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NSubstitute;
using MSOptions = Microsoft.Extensions.Options;

namespace Demarbit.Shared.Api.Tests.Filters;

public class ProblemDetailsExceptionFilterTests
{
    private readonly ILogger<ProblemDetailsExceptionFilter> _logger =
        Substitute.For<ILogger<ProblemDetailsExceptionFilter>>();
    private readonly IWebHostEnvironment _env = Substitute.For<IWebHostEnvironment>();
    private readonly ICorrelationIdAccessor _correlationId = Substitute.For<ICorrelationIdAccessor>();

    private ProblemDetailsExceptionFilter CreateFilter(SharedApiOptions? options = null)
    {
        var opts = options ?? new SharedApiOptions();
        opts.ExceptionMapping.RegisterDefaults();
        return new ProblemDetailsExceptionFilter(
            _logger, _env, _correlationId, MSOptions.Options.Create(opts));
    }

    private static ExceptionContext CreateExceptionContext(Exception exception, string path = "/api/test")
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Path = path;
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var context = new ExceptionContext(actionContext, [])
        {
            Exception = exception
        };
        return context;
    }

    [Fact]
    public void OnException_NotFoundException_Returns404ProblemDetails()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new NotFoundException("User"));

        filter.OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(404, result.StatusCode);
        var pd = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal("Not found", pd.Title);
        Assert.Equal("https://httpstatuses.io/404", pd.Type);
        Assert.Equal(404, pd.Status);
    }

    [Fact]
    public void OnException_ValidationFailedException_Returns400WithErrors()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var errors = new List<ValidationError>
        {
            new("Name", "Name is required"),
            new("Email", "Invalid email format")
        };
        var context = CreateExceptionContext(new ValidationFailedException("CreateUser", errors));

        filter.OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(400, result.StatusCode);
        var pd = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal("Validation failed", pd.Title);
        Assert.Equal("One or more fields are invalid.", pd.Detail);
        Assert.True(pd.Extensions.ContainsKey("errors"));
    }

    [Fact]
    public void OnException_ForbiddenException_Returns403()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new ForbiddenException("Not allowed"));

        filter.OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public void OnException_ConflictException_Returns409()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new ConflictException("Already exists"));

        filter.OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public void OnException_AppException_Returns400()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new AppException("Something went wrong"));

        filter.OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public void OnException_UnmappedException_Returns500()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new InvalidOperationException("Unexpected"));

        filter.OnException(context);

        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(500, result.StatusCode);
        var pd = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal("Unexpected error", pd.Title);
    }

    [Fact]
    public void OnException_IncludesTraceIdExtension()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new AppException("error"));

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.True(pd.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public void OnException_WithCorrelationId_IncludesCorrelationIdExtension()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        _correlationId.CorrelationId.Returns("test-corr-id");
        var filter = CreateFilter();
        var context = CreateExceptionContext(new AppException("error"));

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.True(pd.Extensions.ContainsKey("correlationId"));
        Assert.Equal("test-corr-id", pd.Extensions["correlationId"]);
    }

    [Fact]
    public void OnException_WithoutCorrelationId_OmitsCorrelationIdExtension()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        _correlationId.CorrelationId.Returns((string?)null);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new AppException("error"));

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.False(pd.Extensions.ContainsKey("correlationId"));
    }

    [Fact]
    public void OnException_SetsInstanceToRequestPath()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new AppException("error"), "/api/users/42");

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.Equal("/api/users/42", pd.Instance);
    }

    [Fact]
    public void OnException_MarksExceptionAsHandled()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new AppException("error"));

        filter.OnException(context);

        Assert.True(context.ExceptionHandled);
    }

    [Fact]
    public void OnException_InDevelopment_IncludesStackTrace()
    {
        _env.EnvironmentName.Returns(Environments.Development);
        var filter = CreateFilter();
        Exception exception;
        try { throw new AppException("test error"); }
        catch (AppException ex) { exception = ex; }
        var context = CreateExceptionContext(exception);

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.Contains("Stack Trace:", pd.Detail);
    }

    [Fact]
    public void OnException_InProduction_ExcludesStackTrace()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        Exception exception;
        try { throw new AppException("test error"); }
        catch (AppException ex) { exception = ex; }
        var context = CreateExceptionContext(exception);

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.DoesNotContain("Stack Trace:", pd.Detail);
    }

    [Fact]
    public void OnException_InDevelopment_IncludesInnerException()
    {
        _env.EnvironmentName.Returns(Environments.Development);
        var filter = CreateFilter();
        var inner = new InvalidOperationException("inner problem");
        var exception = new AppException("outer problem", inner);
        var context = CreateExceptionContext(exception);

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.Contains("Inner Exception:", pd.Detail);
        Assert.Contains("inner problem", pd.Detail);
    }

    [Fact]
    public void OnException_InProduction_UsesDescriptorDetail_WhenAvailable()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var errors = new List<ValidationError> { new("Name", "Required") };
        var context = CreateExceptionContext(new ValidationFailedException("Cmd", errors));

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        Assert.Equal("One or more fields are invalid.", pd.Detail);
    }

    [Fact]
    public void OnException_InProduction_UsesExceptionMessage_WhenNoDescriptorDetail()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new NotFoundException("User"));

        filter.OnException(context);

        var pd = Assert.IsType<ProblemDetails>(((ObjectResult)context.Result!).Value);
        // NotFoundException has no detail factory, so exception message is used
        Assert.Contains("User", pd.Detail);
    }

    [Fact]
    public void OnException_ClientError_LogsWarning()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new NotFoundException("Entity"));

        filter.OnException(context);

        _logger.Received(1).Log(
            LogLevel.Warning,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception>(),
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public void OnException_ServerError_LogsError()
    {
        _env.EnvironmentName.Returns(Environments.Production);
        var filter = CreateFilter();
        var context = CreateExceptionContext(new InvalidOperationException("Unexpected"));

        filter.OnException(context);

        _logger.Received(1).Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception>(),
            Arg.Any<Func<object, Exception?, string>>());
    }
}
