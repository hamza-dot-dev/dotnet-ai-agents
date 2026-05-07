namespace NetAgents.Application.Common;

/// <summary>
/// Handles one application use case without tying the API layer to a specific dispatching library.
/// </summary>
/// <typeparam name="TCommand">Request type accepted by the use case.</typeparam>
/// <typeparam name="TResponse">Response type returned by the use case.</typeparam>
public interface ICommandHandler<in TCommand, TResponse>
{
    /// <summary>
    /// Executes the use case and returns its response.
    /// </summary>
    ValueTask<TResponse> HandleAsync(
        TCommand command,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Handles a streaming application use case without making Application depend on ASP.NET Core or SSE types.
/// </summary>
/// <typeparam name="TCommand">Request type accepted by the use case.</typeparam>
/// <typeparam name="TResponse">Item type yielded by the stream.</typeparam>
public interface IStreamCommandHandler<in TCommand, out TResponse>
{
    /// <summary>
    /// Executes the use case and yields response items as they become available.
    /// </summary>
    IAsyncEnumerable<TResponse> HandleAsync(
        TCommand command,
        CancellationToken cancellationToken = default);
}
