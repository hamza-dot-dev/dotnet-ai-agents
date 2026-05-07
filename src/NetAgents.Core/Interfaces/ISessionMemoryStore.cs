using NetAgents.Core.Models;

namespace NetAgents.Core.Interfaces;

/// <summary>
/// Stores and retrieves conversation history by session without depending on a specific database.
/// Implementations may use memory, Redis, SQL, or another store as long as ordering and isolation hold.
/// </summary>
/// <remarks>
/// See: /docs/concepts/03-memory-types.md#conversation-history
/// </remarks>
public interface ISessionMemoryStore
{
    /// <summary>
    /// Appends a message to the session history.
    /// Stores should treat message IDs as idempotency keys so retries do not duplicate history.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/03-memory-types.md#idempotent-history
    /// </remarks>
    ValueTask AppendAsync(
        AgentMessage message,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the latest messages for a session in chronological order.
    /// The max message count prevents old context from silently exhausting provider token limits.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/03-memory-types.md#bounded-history
    /// </remarks>
    ValueTask<IReadOnlyList<AgentMessage>> GetRecentAsync(
        string sessionId,
        int maxMessages,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes all history for a session.
    /// This is part of the Core contract because privacy and test isolation cannot depend on one store.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/03-memory-types.md#forgetting-history
    /// </remarks>
    ValueTask ClearAsync(
        string sessionId,
        CancellationToken cancellationToken = default);
}
