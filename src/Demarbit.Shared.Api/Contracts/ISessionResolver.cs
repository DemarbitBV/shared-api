using System.Security.Claims;
using Demarbit.Shared.Domain.Contracts;
using Microsoft.AspNetCore.Http;

namespace Demarbit.Shared.Api.Contracts;

/// <summary>
/// Implement in the consuming project to resolve user identity from JWT claims
/// and populate the <see cref="ICurrentUserProvider"/> and <see cref="ICurrentTenantProvider" />.
/// <para>
/// The <see cref="Middleware.SessionResolutionMiddleware"/> calls this after authentication
/// succeeds. If no <see cref="ISessionResolver"/> is registered in DI, the middleware
/// becomes a no-op.
/// </para>
/// </summary>
/// <example>
/// <code>
/// internal sealed class AppSessionResolver(IUserProfileRepository userRepo) : ISessionResolver
/// {
///     public async Task ResolveAsync(HttpContext context, ISessionContext session, ClaimsPrincipal user)
///     {
///         var authIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
///         if (Guid.TryParse(authIdClaim, out var authId))
///         {
///             var profile = await userRepo.FindByAuthIdAsync(authId);
///             if (profile is not null)
///             {
///                 session.SetUserId(profile.Id);
///                 session.SetLocale(profile.Locale);
///                 session.SetTimeZone(profile.TimeZone);
///             }
///         }
///     }
/// }
///
/// // DI registration:
/// services.AddScoped&lt;ISessionResolver, AppSessionResolver&gt;();
/// </code>
/// </example>
public interface ISessionResolver
{
    /// <summary>
    /// Resolves the authenticated user's identity and populates the session context.
    /// </summary>
    /// <param name="context">The current HTTP context.</param>
    /// <param name="user">The authenticated <see cref="ClaimsPrincipal"/> from the JWT.</param>
    /// <param name="userProvider">The provider storing the current user</param>
    /// <param name="tenantProvider">The provider storing the current tenant</param>
    Task ResolveAsync(HttpContext context, ClaimsPrincipal user, ICurrentUserProvider userProvider, ICurrentTenantProvider tenantProvider);
}