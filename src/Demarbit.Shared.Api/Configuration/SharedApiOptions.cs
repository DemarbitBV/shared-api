namespace Demarbit.Shared.Api.Configuration;

/// <summary>
/// Top-level options for <c>AddSharedApi()</c>. Configured via the action delegate.
/// </summary>
/// <example>
/// <code>
/// services.AddSharedApi(options =&gt;
/// {
///     // Customize security headers
///     options.SecurityHeaders.StrictTransportSecurity = null;
///
///     // Add custom exception mappings
///     options.ExceptionMapping.Map&lt;PaymentDeclinedException&gt;(
///         402, "Payment Required", "https://httpstatuses.io/402");
/// });
/// </code>
/// </example>
public sealed class SharedApiOptions
{
    /// <summary>
    /// Configurable exception → ProblemDetails mappings.
    /// Ships with defaults for the <c>Demarbit.Shared</c> exception hierarchy.
    /// Add custom mappings or override existing ones.
    /// </summary>
    public ExceptionProblemDetailsMap ExceptionMapping { get; set; } = new();

    /// <summary>
    /// Security header values applied to every response.
    /// All headers have sensible defaults. Set any value to <c>null</c> to disable it.
    /// </summary>
    public SecurityHeadersOptions SecurityHeaders { get; set; } = new();
}