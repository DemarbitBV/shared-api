using System.Diagnostics.CodeAnalysis;

namespace Demarbit.Shared.Api.Configuration;

/// <summary>
/// Describes how an exception maps to a ProblemDetails response.
/// Produced by <see cref="ExceptionProblemDetailsMap.Resolve"/>.
/// </summary>
public sealed class ProblemDetailsDescriptor
{
    /// <summary>
    /// HTTP status code (e.g. 400, 404, 422, 500).
    /// </summary>
    public required int StatusCode { get; init; }

    /// <summary>
    /// Short, human-readable summary (e.g. "Validation failed", "Not found").
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// URI reference that identifies the problem type (e.g. "https://httpstatuses.io/400").
    /// </summary>
    public required string TypeUri { get; init; }

    /// <summary>
    /// Optional human-readable detail message. If <c>null</c>, the exception message is used.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// Default 500 descriptor used when no mapping matches.
    /// </summary>
    [SuppressMessage("SonarAnalyzer.CSharp", "S1075", 
        Justification = "The hardcoded paths warning is ignored as these are only used for providing links to well known HTTP status pages")]
    internal static ProblemDetailsDescriptor InternalServerError => new()
    {
        StatusCode = 500,
        Title = "Unexpected error",
        TypeUri = "https://httpstatuses.io/500",
        Detail = "An unexpected error occurred."
    };
}