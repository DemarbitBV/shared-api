using Demarbit.Shared.Api.Contracts;
using Demarbit.Shared.Api.Middleware;
using Microsoft.AspNetCore.Http;

namespace Demarbit.Shared.Api.Services;

/// <summary>
/// Scoped implementation of <see cref="ICorrelationIdAccessor"/> that reads
/// the correlation ID from the current <see cref="HttpContext"/>.
/// </summary>
internal sealed class CorrelationIdAccessor(IHttpContextAccessor httpContextAccessor) : ICorrelationIdAccessor
{
    public string? CorrelationId
    {
        get
        {
            var context = httpContextAccessor.HttpContext;
            if (context is null) return null;

            return context.Items.TryGetValue(CorrelationIdMiddleware.HttpContextItemKey, out var value)
                ? value as string
                : null;
        }
    }
}