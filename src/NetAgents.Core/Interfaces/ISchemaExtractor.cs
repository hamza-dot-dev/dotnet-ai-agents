using NetAgents.Core.Models;

namespace NetAgents.Core.Interfaces;

/// <summary>
/// Instructs the agent to return a JSON response conforming to a caller-supplied schema.
/// </summary>
public interface ISchemaExtractor
{
    /// <summary>
    /// Sends <paramref name="message"/> to the agent and returns a response that is valid JSON
    /// matching <paramref name="jsonSchema"/>. Throws if the model does not return valid JSON.
    /// </summary>
    ValueTask<AgentMessage> ExtractAsync(
        string sessionId,
        string message,
        string jsonSchema,
        CancellationToken cancellationToken = default);
}
