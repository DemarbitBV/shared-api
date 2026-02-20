using System.Diagnostics;
using Demarbit.Shared.Api.Configuration;
using Demarbit.Shared.Api.Contracts;
using Demarbit.Shared.Application.Exceptions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Demarbit.Shared.Api.Filters;

/// <summary>
/// Global exception filter that converts exceptions to RFC 7807 ProblemDetails responses.
/// <para>
/// Uses <see cref="ExceptionProblemDetailsMap"/> to resolve exception types to HTTP status codes,
/// titles, and type URIs. The map ships with sensible defaults for the <c>Demarbit.Shared</c>
/// exception hierarchy and can be extended by the consumer.
/// </para>
/// <para>
/// Every response includes <c>traceId</c> and <c>correlationId</c> extensions.
/// In development, stack traces and inner exception details are included.
/// </para>
/// </summary>
public sealed class ProblemDetailsExceptionFilter(
    ILogger<ProblemDetailsExceptionFilter> logger,
    IWebHostEnvironment env,
    ICorrelationIdAccessor correlationId,
    IOptions<SharedApiOptions> options) : IExceptionFilter
{
    /// <inheritdoc />
    public void OnException(ExceptionContext context)
    {
        var map = options.Value.ExceptionMapping;
        var descriptor = map.Resolve(context.Exception);

        var pd = new ProblemDetails
        {
            Type = descriptor.TypeUri,
            Title = descriptor.Title,
            Status = descriptor.StatusCode,
            Detail = GetDetail(context.Exception, descriptor),
            Instance = context.HttpContext.Request.Path
        };

        // Structured validation errors — attach the error list for 400 responses.
        if (context.Exception is ValidationFailedException vex)
        {
            pd.Extensions["errors"] = vex.Errors;
        }

        // Observability extensions.
        pd.Extensions["traceId"] = Activity.Current?.Id ?? context.HttpContext.TraceIdentifier;

        var corrId = correlationId.CorrelationId;
        if (!string.IsNullOrWhiteSpace(corrId))
        {
            pd.Extensions["correlationId"] = corrId;
        }

        // Log: warnings for client errors, errors for server errors.
        if (descriptor.StatusCode >= 500)
        {
            logger.LogError(context.Exception,
                "Unhandled error {StatusCode} at {Path}",
                descriptor.StatusCode, context.HttpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(context.Exception,
                "Handled error {StatusCode} at {Path}",
                descriptor.StatusCode, context.HttpContext.Request.Path);
        }

        context.Result = new ObjectResult(pd) { StatusCode = pd.Status };
        context.ExceptionHandled = true;
    }

    /// <summary>
    /// Produces the detail message. In development, includes stack traces and inner exceptions.
    /// In production, uses the descriptor's detail or the exception message.
    /// </summary>
    private string GetDetail(Exception ex, ProblemDetailsDescriptor descriptor)
    {
        if (!env.IsDevelopment())
        {
            return descriptor.Detail ?? ex.Message;
        }

        // Development: include full diagnostic info.
        var detail = ex.Message;

        if (ex.StackTrace is not null)
        {
            detail += $"\n\nStack Trace:\n{ex.StackTrace}";
        }

        if (ex.InnerException is { } inner)
        {
            detail += $"\n\nInner Exception: {inner.GetType().Name}: {inner.Message}";
            if (inner.StackTrace is not null)
            {
                detail += $"\n{inner.StackTrace}";
            }
        }

        return detail;
    }
}
