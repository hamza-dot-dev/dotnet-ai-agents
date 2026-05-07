using System.Diagnostics;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;

namespace NetAgents.Infrastructure.AI.Agents;

/// <summary>
/// Single agent that handles any request by chaining tool calls until the model produces a final
/// answer. Simple questions resolve in one tool call; multi-step operations chain calls in sequence.
/// The <see cref="Microsoft.Extensions.AI.FunctionInvokingChatClient"/> loop handles dispatch automatically.
/// </summary>
/// <remarks>
/// Creates the agent from the factory, history store, runtime options, and logger.
/// </remarks>
public sealed class UnifiedAgent(
    AgentTeamFactory agentFactory,
    ISessionMemoryStore historyStore,
    AgentRuntimeOptions runtimeOptions,
    ILogger<UnifiedAgent> logger) : IUnifiedAgent
{
    private readonly AgentTeamFactory _agentFactory = agentFactory;
    private readonly ISessionMemoryStore _historyStore = historyStore;
    private readonly AgentRuntimeOptions _runtimeOptions = runtimeOptions;
    private readonly ILogger<UnifiedAgent> _logger = logger;

    /// <inheritdoc />
    public async ValueTask<AgentMessage> RunAsync(
        string sessionId,
        string message,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var sw = Stopwatch.StartNew();
        _logger.LogInformation(
            "[Agent] Received | session {SessionId} | {MessagePreview}",
            sessionId,
            message.Length > 80 ? message[..80] + "…" : message);

        var userMessage = new AgentMessage(
            Guid.NewGuid().ToString("N"),
            sessionId,
            AgentMessageRole.User,
            message,
            DateTimeOffset.UtcNow);

        await _historyStore.AppendAsync(userMessage, cancellationToken);

        var history = await _historyStore.GetRecentAsync(
            sessionId,
            _runtimeOptions.MaxHistoryMessages,
            cancellationToken);

        // Subtract 1 to exclude the user message we just appended.
        var priorCount = Math.Max(0, history.Count() - 1);
        _logger.LogInformation("[Agent] Context | {Count} message(s) in history", priorCount);

        var (client, options) = await _agentFactory.CreateSingleClientAsync(cancellationToken);

        var chatMessages = history
            .Select(m => new ChatMessage(ToRole(m.Role), m.Content))
            .ToList();

        var response = await client.GetResponseAsync(chatMessages, options, cancellationToken);

        var replyText = response.Text ?? string.Empty;

        _logger.LogInformation(
            "[Agent] Complete | {ElapsedMs}ms | {Preview}",
            sw.ElapsedMilliseconds,
            replyText.Length > 80 ? replyText[..80] + "…" : replyText);

        var assistantMessage = new AgentMessage(
            Guid.NewGuid().ToString("N"),
            sessionId,
            AgentMessageRole.Assistant,
            replyText,
            DateTimeOffset.UtcNow);

        await _historyStore.AppendAsync(assistantMessage, cancellationToken);
        return assistantMessage;
    }

    private static ChatRole ToRole(AgentMessageRole role) => role switch
    {
        AgentMessageRole.User      => ChatRole.User,
        AgentMessageRole.Assistant => ChatRole.Assistant,
        AgentMessageRole.System    => ChatRole.System,
        AgentMessageRole.Tool      => ChatRole.Tool,
        _                          => ChatRole.User
    };
}
