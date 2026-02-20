using Demarbit.Shared.Api.Constants;
using Demarbit.Shared.Api.Contracts;
using Microsoft.AspNetCore.Http;

namespace Demarbit.Shared.Api.Middleware;

/// <summary>
/// Middleware that reads or generates a correlation ID for each request.
/// <para>
/// If the incoming request contains an <c>X-Correlation-ID</c> header, that value is used.
/// Otherwise, a new GUID is generated. The correlation ID is:
/// </para>
/// <list type="bullet">
///   <item>Written to the response header</item>
///   <item>Stored in <see cref="HttpContext.Items"/> for access via <see cref="ICorrelationIdAccessor"/></item>
/// </list>
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    /// <summary>
    /// Key used to store the correlation ID in <see cref="HttpContext.Items"/>.
    /// </summary>
    internal const string HttpContextItemKey = "Demarbit.CorrelationId";

    /// <summary />
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers.TryGetValue(HttpHeaders.CorrelationId, out var values)
                            && !string.IsNullOrWhiteSpace(values)
            ? values.ToString()
            : Guid.NewGuid().ToString("N");

        // Store for ICorrelationIdAccessor and downstream middleware.
        context.Items[HttpContextItemKey] = correlationId;

        // Echo back on the response.
        context.Response.Headers[HttpHeaders.CorrelationId] = correlationId;

        await next(context);
    }
}