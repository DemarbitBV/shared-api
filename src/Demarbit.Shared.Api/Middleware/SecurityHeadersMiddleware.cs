using Demarbit.Shared.Api.Configuration;
using Demarbit.Shared.Api.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Demarbit.Shared.Api.Middleware;

/// <summary>
/// Middleware that applies configurable security response headers to every request.
/// <para>
/// All headers have sensible defaults for a JSON API. Any header can be disabled
/// by setting its value to <c>null</c> in <see cref="SecurityHeadersOptions"/>.
/// </para>
/// </summary>
public sealed class SecurityHeadersMiddleware(
    RequestDelegate next,
    IOptions<SecurityHeadersOptions> options)
{
    // Capture once — options don't change at runtime.
    private readonly SecurityHeadersOptions _options = options.Value;
    
    /// <summary />
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        if (_options.XContentTypeOptions is not null)
            headers[HttpHeaders.XContentTypeOptions] = _options.XContentTypeOptions;

        if (_options.XFrameOptions is not null)
            headers[HttpHeaders.XFrameOptions] = _options.XFrameOptions;

        if (_options.ReferrerPolicy is not null)
            headers[HttpHeaders.ReferrerPolicy] = _options.ReferrerPolicy;

        if (_options.PermissionsPolicy is not null)
            headers[HttpHeaders.PermissionsPolicy] = _options.PermissionsPolicy;

        if (_options.ContentSecurityPolicy is not null)
            headers[HttpHeaders.ContentSecurityPolicy] = _options.ContentSecurityPolicy;

        if (_options.StrictTransportSecurity is not null)
            headers[HttpHeaders.StrictTransportSecurity] = _options.StrictTransportSecurity;

        if (_options.XPermittedCrossDomainPolicies is not null)
            headers[HttpHeaders.XPermittedCrossDomainPolicies] = _options.XPermittedCrossDomainPolicies;

        return next(context);
    }
}