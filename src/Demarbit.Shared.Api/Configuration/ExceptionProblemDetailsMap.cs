using System.Diagnostics.CodeAnalysis;
using Demarbit.Shared.Application.Exceptions;
using Demarbit.Shared.Domain.Exceptions;

namespace Demarbit.Shared.Api.Configuration;

/// <summary>
/// Configurable mapping from exception types to ProblemDetails descriptors.
/// <para>
/// Mappings are resolved most-specific-first: the exact exception type is checked first,
/// then its base types up the hierarchy. This means <c>NotFoundException</c> (registered
/// as 404) resolves before the catch-all <c>AppException</c> (registered as 400).
/// </para>
/// </summary>
/// <example>
/// <code>
/// // Add a custom mapping in AddSharedApi():
/// services.AddSharedApi(options =&gt;
/// {
///     options.ExceptionMapping.Map&lt;PaymentDeclinedException&gt;(
///         402, "Payment Required", "https://httpstatuses.io/402");
/// });
/// </code>
/// </example>
public sealed class ExceptionProblemDetailsMap
{
    // Ordered list preserves registration order — most specific types should be registered first.
    private readonly List<ExceptionMapping> _mappings = [];

    /// <summary>
    /// Registers a mapping from an exception type to a ProblemDetails descriptor.
    /// Register the most specific exception types first (e.g. <c>NotFoundException</c>
    /// before <c>AppException</c>).
    /// </summary>
    /// <typeparam name="TException">The exception type to map.</typeparam>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="title">Short title for the ProblemDetails response.</param>
    /// <param name="typeUri">URI reference identifying the problem type.</param>
    /// <param name="detailFactory">
    /// Optional factory to produce a custom detail message from the exception.
    /// If <c>null</c>, the exception's <c>Message</c> property is used.
    /// </param>
    /// <returns>This map instance for chaining.</returns>
    public ExceptionProblemDetailsMap Map<TException>(
        int statusCode,
        string title,
        string typeUri,
        Func<TException, string>? detailFactory = null)
        where TException : Exception
    {
        _mappings.Add(new ExceptionMapping(
            ExceptionType: typeof(TException),
            StatusCode: statusCode,
            Title: title,
            TypeUri: typeUri,
            DetailFactory: detailFactory is not null
                ? ex => detailFactory((TException)ex)
                : null));

        return this;
    }

    /// <summary>
    /// Resolves the ProblemDetails descriptor for a given exception.
    /// Checks exact type first, then walks up the inheritance hierarchy.
    /// Falls back to 500 Internal Server Error if no mapping matches.
    /// </summary>
    internal ProblemDetailsDescriptor Resolve(Exception exception)
    {
        var exceptionType = exception.GetType();

        // Walk the type hierarchy from most specific to least specific.
        var currentType = exceptionType;
        while (currentType is not null && currentType != typeof(object))
        {
            foreach (var mapping in _mappings)
            {
                if (mapping.ExceptionType == currentType)
                {
                    return new ProblemDetailsDescriptor
                    {
                        StatusCode = mapping.StatusCode,
                        Title = mapping.Title,
                        TypeUri = mapping.TypeUri,
                        Detail = mapping.DetailFactory?.Invoke(exception)
                    };
                }
            }

            currentType = currentType.BaseType;
        }

        return ProblemDetailsDescriptor.InternalServerError;
    }

    /// <summary>
    /// Registers the default mappings for the <c>Demarbit.Shared</c> exception hierarchy.
    /// Called automatically by <c>AddSharedApi()</c>.
    /// </summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S1075", 
        Justification = "The hardcoded paths warning is ignored as these are only used for providing links to well known HTTP status pages")]
    internal void RegisterDefaults()
    {
        // Most specific first — order matters for hierarchy resolution.
        Map<ValidationFailedException>(400, "Validation failed", "https://httpstatuses.io/400",
            _ => "One or more fields are invalid.");
        Map<NotFoundException>(404, "Not found", "https://httpstatuses.io/404");
        Map<ForbiddenException>(403, "Forbidden", "https://httpstatuses.io/403");
        Map<ConflictException>(409, "Conflict", "https://httpstatuses.io/409");
        Map<AppException>(400, "Application error", "https://httpstatuses.io/400");
        Map<DomainException>(422, "Domain rule violation", "https://httpstatuses.io/422");
    }

    private sealed record ExceptionMapping(
        Type ExceptionType,
        int StatusCode,
        string Title,
        string TypeUri,
        Func<Exception, string>? DetailFactory);
}