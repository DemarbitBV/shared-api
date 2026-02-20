using Demarbit.Shared.Api.Contracts;
using Demarbit.Shared.Domain.Contracts;
using Microsoft.AspNetCore.Http;

namespace Demarbit.Shared.Api.Middleware;

/// <summary>
/// Middleware that resolves the authenticated user's identity and populates the
/// <see cref="ICurrentUserProvider"/> and <see cref="ICurrentTenantProvider" /> for the current request scope.
/// <para>
/// Delegates to an <see cref="ISessionResolver"/> registered by the consuming project.
/// If no resolver is registered, this middleware is a no-op — unauthenticated requests
/// and applications without session resolution pass through cleanly.
/// </para>
/// </summary>
/// <example>
/// <code>
/// // In Program.cs — register after UseAuthentication/UseAuthorization:
/// app.UseAuthentication();
/// app.UseAuthorization();
/// app.UseMiddleware&lt;SessionResolutionMiddleware&gt;();
/// </code>
/// </example>
public sealed class SessionResolutionMiddleware(RequestDelegate next)
{
    /// <summary />
    public async Task InvokeAsync(
        HttpContext context,
        ICurrentUserProvider currentUserProvider,
        ICurrentTenantProvider currentTenantProvider,
        ISessionResolver? resolver = null)
    {
        if (resolver is not null && context.User.Identity?.IsAuthenticated == true)
        {
            await resolver.ResolveAsync(context, context.User, currentUserProvider, currentTenantProvider);
        }

        await next(context);
    }
}