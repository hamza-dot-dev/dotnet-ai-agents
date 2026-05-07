using System.Collections.Concurrent;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;

namespace NetAgents.Infrastructure.AI.Memory;

/// <summary>
/// In-memory chat history store keyed by session ID.
/// </summary>
public sealed class SessionMemoryStore : ISessionMemoryStore
{
    private readonly ConcurrentDictionary<string, List<AgentMessage>> _sessions = new();

    /// <inheritdoc />
    public ValueTask AppendAsync(
        AgentMessage message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(message);

        var messages = _sessions.GetOrAdd(message.SessionId, _ => []);

        lock (messages)
        {
            // Message IDs are idempotency keys so transient retries do not duplicate
            // context and change what the model sees on the next turn.
            // See: /docs/concepts/03-memory-types.md#idempotent-history
            if (messages.Exists(existing => existing.Id == message.Id))
            {
                return ValueTask.CompletedTask;
            }

            messages.Add(message);
            messages.Sort((left, right) => left.CreatedAtUtc.CompareTo(right.CreatedAtUtc));
        }

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<AgentMessage>> GetRecentAsync(
        string sessionId,
        int maxMessages,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxMessages);

        if (!_sessions.TryGetValue(sessionId, out var messages))
        {
            return ValueTask.FromResult<IReadOnlyList<AgentMessage>>([]);
        }

        lock (messages)
        {
            var start = Math.Max(0, messages.Count - maxMessages);
            return ValueTask.FromResult<IReadOnlyList<AgentMessage>>(
                messages.Skip(start).ToArray());
        }
    }

    /// <inheritdoc />
    public ValueTask ClearAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);

        _sessions.TryRemove(sessionId, out _);
        return ValueTask.CompletedTask;
    }
}
