namespace Demarbit.Shared.Api.Contracts;

/// <summary>
/// Provides access to the current request's correlation ID from anywhere in the DI scope.
/// <para>
/// Use this to include the correlation ID in outbound HTTP calls, message queue
/// messages, or log entries outside the middleware pipeline.
/// </para>
/// </summary>
public interface ICorrelationIdAccessor
{
    /// <summary>
    /// The current request's correlation ID, or <c>null</c> if not available
    /// (e.g. outside an HTTP request scope).
    /// </summary>
    string? CorrelationId { get; }
}