using System.Diagnostics;
using Demarbit.Shared.Api.Middleware;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace Demarbit.Shared.Api.Extensions;

/// <summary>
/// Pipeline registration extensions for the shared API library.
/// </summary>
public static class WebApplicationExtensions
{
    /// <summary>
    /// Registers the shared middleware in the correct order:
    /// <list type="number">
    ///   <item>Security headers (outermost — applies to all responses)</item>
    ///   <item>Correlation ID (before error handler so errors include it)</item>
    ///   <item>Global error handler (ProblemDetails fallback for unhandled middleware exceptions)</item>
    /// </list>
    /// <para>
    /// The consumer registers their own middleware after this call:
    /// </para>
    /// <code>
    /// app.UseSharedApi();
    ///
    /// // Consumer middleware (project-specific):
    /// app.UseCors();
    /// app.UseRateLimiter();
    /// app.UseAuthentication();
    /// app.UseAuthorization();
    /// app.UseMiddleware&lt;SessionResolutionMiddleware&gt;();
    ///
    /// // Endpoints:
    /// app.MapControllers();
    /// app.MapSharedHealthChecks();
    /// </code>
    /// </summary>
    public static WebApplication UseSharedApi(this WebApplication app)
    {
        // 1. Security headers — outermost, applies to every response including errors.
        app.UseMiddleware<SecurityHeadersMiddleware>();

        // 2. Correlation ID — reads/generates X-Correlation-ID before error handler
        //    so that error responses always include it.
        app.UseMiddleware<CorrelationIdMiddleware>();

        // 3. Global error handler — catches unhandled exceptions from the middleware
        //    pipeline (not controller exceptions — those are handled by the
        //    ProblemDetailsExceptionFilter). Returns consistent ProblemDetails format.
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exceptionFeature = context.Features.Get<IExceptionHandlerFeature>();
                var exception = exceptionFeature?.Error;

                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/problem+json";

                var pd = BuildProblemDetails(context, exception, app.Environment.IsDevelopment());

                await context.Response.WriteAsJsonAsync(pd, context.RequestAborted);
            });
        });

        return app;
    }

    /// <summary>
    /// Maps the standard Kubernetes health check endpoints:
    /// <list type="bullet">
    ///   <item><c>/healthz</c> — liveness probe (checks tagged <c>"live"</c>)</item>
    ///   <item><c>/readyz</c>  — readiness probe (checks tagged <c>"ready"</c>)</item>
    /// </list>
    /// <para>
    /// The shared library registers a self-check tagged <c>"live"</c> automatically.
    /// Consumer adds readiness checks (database, external services) in their own DI setup
    /// using the <c>"ready"</c> tag.
    /// </para>
    /// </summary>
    /// <example>
    /// <code>
    /// // In the consumer's DI setup:
    /// builder.Services.AddHealthChecks()
    ///     .AddDbContextCheck&lt;AppDbContext&gt;(name: "database", tags: ["ready"])
    ///     .AddNpgSql(connectionString, name: "postgres", tags: ["ready"]);
    ///
    /// // In the consumer's pipeline:
    /// app.MapSharedHealthChecks();
    /// </code>
    /// </example>
    public static WebApplication MapSharedHealthChecks(this WebApplication app)
    {
        // Liveness: only "live" tagged checks (self-check).
        // Kubernetes uses this to determine if the pod should be restarted.
        app.MapHealthChecks("/healthz", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("live")
        });

        // Readiness: only "ready" tagged checks (database, external services).
        // Kubernetes uses this to determine if the pod should receive traffic.
        app.MapHealthChecks("/readyz", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains("ready")
        });

        return app;
    }

    private static ProblemDetails BuildProblemDetails(HttpContext context, Exception? exception, bool isDevelopment)
    {
        var traceId = GetTraceId(context);
        var correlationId = GetCorrelationId(context);

        var pd = new ProblemDetails
        {
            Type = "https://httpstatuses.io/500",
            Title = "Unexpected error",
            Status = StatusCodes.Status500InternalServerError,
            Instance = context.Request.Path
        };

        // In development, include diagnostic details.
        pd.Detail = GetExceptionDetails(exception, isDevelopment);

        AddExtensions(pd, traceId, correlationId);
        
        return pd;
    }

    private static string GetTraceId(HttpContext context)
    {
        return Activity.Current?.Id ?? context.TraceIdentifier;
    }

    private static string? GetCorrelationId(HttpContext context)
    {
        return context.Items.TryGetValue(
            CorrelationIdMiddleware.HttpContextItemKey, out var corrId)
            ? corrId as string
            : null;
    }

    private static string GetExceptionDetails(Exception? exception, bool isDevelopment)
    {
        if (!isDevelopment || exception is null) return "An unexpected error occurred.";
        
        var detail = exception.Message;
        if (exception.StackTrace is not null)
            detail += $"\n\nStack Trace:\n{exception.StackTrace}";
        if (exception.InnerException is { } inner)
            detail += $"\n\nInner Exception: {inner.GetType().Name}: {inner.Message}\n{inner.StackTrace}";

        return detail;
    }

    private static void AddExtensions(ProblemDetails pd, string? traceId, string? correlationId)
    {
        if (!string.IsNullOrWhiteSpace(traceId)) pd.Extensions["traceId"] = traceId;
        if (!string.IsNullOrWhiteSpace(correlationId)) pd.Extensions["correlationId"] = correlationId;
    }
}
