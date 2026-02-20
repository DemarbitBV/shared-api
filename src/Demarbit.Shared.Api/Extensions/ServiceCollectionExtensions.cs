using Demarbit.Shared.Api.Configuration;
using Demarbit.Shared.Api.Contracts;
using Demarbit.Shared.Api.Filters;
using Demarbit.Shared.Api.Services;
using Demarbit.Shared.Application.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Demarbit.Shared.Api.Extensions;

/// <summary>
/// DI registration extensions for the shared API library.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the shared API services: ProblemDetails exception filter, correlation ID
    /// accessor, <c>OptionalJsonConverterFactory</c>, health checks, and configurable options.
    /// <para>
    /// Does NOT register authentication, CORS, rate limiting, or OpenAPI — these are
    /// project-specific concerns that the consumer configures themselves.
    /// </para>
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">
    /// Optional action to customize exception mappings, security headers, and other options.
    /// </param>
    /// <returns>The service collection for chaining.</returns>
    /// <example>
    /// <code>
    /// // Basic setup with defaults:
    /// services.AddSharedApi();
    ///
    /// // Customized setup:
    /// services.AddSharedApi(options =&gt;
    /// {
    ///     options.SecurityHeaders.StrictTransportSecurity = null; // disable HSTS
    ///
    ///     options.ExceptionMapping.Map&lt;PaymentDeclinedException&gt;(
    ///         402, "Payment Required", "https://httpstatuses.io/402");
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddSharedApi(
        this IServiceCollection services,
        Action<SharedApiOptions>? configure = null)
    {
        services.SetupApiOptions(configure);

        // Controllers + global exception filter + Optional<T> JSON support.
        services.SetupControllers();

        // HttpContextAccessor is required for CorrelationIdAccessor.
        services.AddHttpContextAccessor();

        // Correlation ID accessor — scoped to the current request.
        services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();

        // Liveness health check — always healthy. Consumer adds readiness checks
        // (database, external services, etc.) in their own DI setup.
        services.SetupHealthChecks();

        return services;
    }

    private static void SetupApiOptions(this IServiceCollection services, Action<SharedApiOptions>? configure = null)
    {
        // Build options: register defaults first, then let consumer add/override.
        var options = new SharedApiOptions();
        options.ExceptionMapping.RegisterDefaults();
        configure?.Invoke(options);

        // Register options for injection into filter and middleware.
        services.Configure<SharedApiOptions>(o =>
        {
            o.ExceptionMapping = options.ExceptionMapping;
            o.SecurityHeaders = options.SecurityHeaders;
        });
        
        services.SetupSecurityHeaders(options);
    }

    private static void SetupSecurityHeaders(this IServiceCollection services, SharedApiOptions options)
    {
        services.Configure<SecurityHeadersOptions>(o =>
        {
            o.XContentTypeOptions = options.SecurityHeaders.XContentTypeOptions;
            o.XFrameOptions = options.SecurityHeaders.XFrameOptions;
            o.ReferrerPolicy = options.SecurityHeaders.ReferrerPolicy;
            o.PermissionsPolicy = options.SecurityHeaders.PermissionsPolicy;
            o.ContentSecurityPolicy = options.SecurityHeaders.ContentSecurityPolicy;
            o.StrictTransportSecurity = options.SecurityHeaders.StrictTransportSecurity;
            o.XPermittedCrossDomainPolicies = options.SecurityHeaders.XPermittedCrossDomainPolicies;
        });
    }

    private static void SetupControllers(this IServiceCollection services)
    {
        services.AddControllers(cfg =>
            {
                cfg.Filters.Add<ProblemDetailsExceptionFilter>();
            })
            .AddJsonOptions(json =>
            {
                json.JsonSerializerOptions.Converters.Add(new OptionalJsonConverterFactory());
            });
    }

    private static void SetupHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"]);
    }
}