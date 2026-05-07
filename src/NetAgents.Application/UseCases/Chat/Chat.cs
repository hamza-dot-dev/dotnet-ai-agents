using NetAgents.Application.Common;
using NetAgents.Core.Interfaces;

namespace NetAgents.Application.UseCases.Chat;

/// <summary>
/// Sends a user message to the unified agent and returns the assistant reply.
/// </summary>
public sealed record ChatCommand(string SessionId, string Message);

/// <summary>
/// Dispatches a chat request to the unified agent.
/// </summary>
/// <remarks>
/// Creates the handler from the unified agent.
/// </remarks>
public sealed class ChatHandler(IUnifiedAgent agent) : ICommandHandler<ChatCommand, AgentResponse>
{
    private readonly IUnifiedAgent _agent = agent;

    /// <inheritdoc />
    public async ValueTask<AgentResponse> HandleAsync(
        ChatCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Message);

        var message = await _agent.RunAsync(command.SessionId, command.Message, cancellationToken);
        return AgentResponse.FromMessage(message);
    }
}
