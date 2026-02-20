namespace Demarbit.Shared.Api.Constants;

/// <summary>
/// Shared HTTP header name constants used across middleware, filters, and services.
/// </summary>
public static class HttpHeaders
{
    /// <summary>
    /// Correlation ID header for request tracing across service boundaries.
    /// </summary>
    public const string CorrelationId = "X-Correlation-ID";

    /// <summary>
    /// Prevents MIME type sniffing.
    /// </summary>
    public const string XContentTypeOptions = "X-Content-Type-Options";

    /// <summary>
    /// Prevents clickjacking by controlling iframe embedding.
    /// </summary>
    public const string XFrameOptions = "X-Frame-Options";

    /// <summary>
    /// Controls how much referrer information is sent with requests.
    /// </summary>
    public const string ReferrerPolicy = "Referrer-Policy";

    /// <summary>
    /// Restricts browser features and APIs.
    /// </summary>
    public const string PermissionsPolicy = "Permissions-Policy";

    /// <summary>
    /// Content Security Policy for controlling resource loading.
    /// </summary>
    public const string ContentSecurityPolicy = "Content-Security-Policy";

    /// <summary>
    /// HTTP Strict Transport Security — forces HTTPS usage.
    /// </summary>
    public const string StrictTransportSecurity = "Strict-Transport-Security";

    /// <summary>
    /// Prevents Adobe Flash/PDF cross-domain loading.
    /// </summary>
    public const string XPermittedCrossDomainPolicies = "X-Permitted-Cross-Domain-Policies";
}
