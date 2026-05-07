using NetAgents.Core.Models;

namespace NetAgents.Application.Common;

/// <summary>
/// API-neutral response returned by agent use cases.
/// </summary>
/// <param name="MessageId">Stable message identifier assigned by the underlying service.</param>
/// <param name="SessionId">Conversation identifier supplied by the caller.</param>
/// <param name="Role">Message role as a string so transports do not need to reference Core enums.</param>
/// <param name="Content">Plain text assistant output.</param>
/// <param name="CreatedAtUtc">UTC timestamp for display and ordering.</param>
/// <param name="Metadata">Optional provider or agent metadata.</param>
public sealed record AgentResponse(
    string MessageId,
    string SessionId,
    string Role,
    string Content,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyDictionary<string, string>? Metadata)
{
    /// <summary>
    /// Converts a Core message to the response shape used by Application.
    /// </summary>
    public static AgentResponse FromMessage(AgentMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return new AgentResponse(
            message.Id,
            message.SessionId,
            message.Role.ToString(),
            message.Content,
            message.CreatedAtUtc,
            message.Metadata);
    }
}
