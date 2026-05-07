using NetAgents.Core.Models;

namespace NetAgents.Core.Interfaces;

/// <summary>
/// Runs a single capable agent that handles any request, from a simple document lookup to a
/// multi-step operation, by chaining tool calls until the model produces a final answer.
/// </summary>
public interface IUnifiedAgent
{
    /// <summary>
    /// Processes a user message within the given session and returns the assistant reply.
    /// </summary>
    ValueTask<AgentMessage> RunAsync(
        string sessionId,
        string message,
        CancellationToken cancellationToken = default);
}
