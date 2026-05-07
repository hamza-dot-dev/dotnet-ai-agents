using Microsoft.AspNetCore.Mvc;
using NetAgents.Application.Common;
using NetAgents.Application.UseCases.Chat;

namespace NetAgents.Api.Controllers;

/// <summary>
/// Unified chat endpoint. One agent with all tools.
/// The model decides whether to answer directly, do RAG, or chain multiple tool calls.
/// </summary>
/// <remarks>
/// Creates the controller from the chat handler.
/// </remarks>
[ApiController]
public sealed class ChatController(ICommandHandler<ChatCommand, AgentResponse> chat) : ControllerBase
{
    private readonly ICommandHandler<ChatCommand, AgentResponse> _chat = chat;

    /// <summary>
    /// Sends a message to the agent and returns its response.
    /// The agent has access to document search, HTTP API calls, date-time, and memory tools.
    /// Simple questions are answered directly; complex tasks are handled by chaining tool calls automatically.
    /// </summary>
    [HttpPost("/api/chat")]
    public async ValueTask<ActionResult<AgentResponse>> ChatAsync(
        ChatRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _chat.HandleAsync(
            new ChatCommand(request.SessionId, request.Message),
            cancellationToken);

        return Ok(response);
    }
}

/// <summary>
/// HTTP request body for the unified chat endpoint.
/// </summary>
/// <param name="SessionId">Conversation identifier used to isolate session memory.</param>
/// <param name="Message">User message sent to the agent.</param>
public sealed record ChatRequest(string SessionId, string Message);
