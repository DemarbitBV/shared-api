namespace Demarbit.Shared.Api.Configuration;

/// <summary>
/// Configuration for HTTP security response headers.
/// All headers have sensible defaults for a JSON API. Set any value to <c>null</c> to disable it.
/// </summary>
/// <example>
/// <code>
/// services.AddSharedApi(options =&gt;
/// {
///     options.SecurityHeaders.StrictTransportSecurity = null; // disable HSTS
///     options.SecurityHeaders.ContentSecurityPolicy = "default-src 'self'"; // custom CSP
/// });
/// </code>
/// </example>
public sealed class SecurityHeadersOptions
{
    /// <summary>
    /// Prevents MIME type sniffing. Default: <c>"nosniff"</c>.
    /// </summary>
    public string? XContentTypeOptions { get; set; } = "nosniff";

    /// <summary>
    /// Prevents clickjacking by controlling iframe embedding. Default: <c>"DENY"</c>.
    /// </summary>
    public string? XFrameOptions { get; set; } = "DENY";

    /// <summary>
    /// Controls referrer information sent with requests.
    /// Default: <c>"strict-origin-when-cross-origin"</c>.
    /// </summary>
    public string? ReferrerPolicy { get; set; } = "strict-origin-when-cross-origin";

    /// <summary>
    /// Restricts browser features and APIs.
    /// Default: <c>"geolocation=(), microphone=(), camera=()"</c>.
    /// </summary>
    public string? PermissionsPolicy { get; set; } = "geolocation=(), microphone=(), camera=()";

    /// <summary>
    /// Content Security Policy. Default is restrictive for APIs (no resource loading).
    /// Default: <c>"default-src 'none'; frame-ancestors 'none'"</c>.
    /// </summary>
    public string? ContentSecurityPolicy { get; set; } = "default-src 'none'; frame-ancestors 'none'";

    /// <summary>
    /// HTTP Strict Transport Security. Forces HTTPS for all subsequent requests.
    /// Default: <c>"max-age=31536000; includeSubDomains"</c>. Set to <c>null</c> for
    /// development environments or non-HTTPS deployments.
    /// </summary>
    public string? StrictTransportSecurity { get; set; } = "max-age=31536000; includeSubDomains";

    /// <summary>
    /// Prevents Adobe Flash/PDF cross-domain loading. Default: <c>"none"</c>.
    /// </summary>
    public string? XPermittedCrossDomainPolicies { get; set; } = "none";
}
