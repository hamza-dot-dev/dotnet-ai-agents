using System.Text.Json;
using Microsoft.Extensions.AI;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;

namespace NetAgents.Infrastructure.AI.Agents;

/// <summary>
/// Runs a single agent call with a schema-enforcing system prompt and validates the response
/// is parseable JSON before returning. Works across all providers because the schema is injected
/// into the prompt rather than relying on provider-specific response format APIs.
/// </summary>
/// <remarks>
/// Creates the service from the agent factory and session history store.
/// </remarks>
public sealed class SchemaExtractor(
    AgentTeamFactory agentFactory,
    ISessionMemoryStore historyStore) : ISchemaExtractor
{
    private readonly AgentTeamFactory _agentFactory = agentFactory;
    private readonly ISessionMemoryStore _historyStore = historyStore;

    /// <inheritdoc />
    public async ValueTask<AgentMessage> ExtractAsync(
        string sessionId,
        string message,
        string jsonSchema,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(jsonSchema);

        await _historyStore.AppendAsync(
            new AgentMessage(
                Guid.NewGuid().ToString("N"),
                sessionId,
                AgentMessageRole.User,
                message,
                DateTimeOffset.UtcNow),
            cancellationToken);

        // Schema is injected into the system prompt so the constraint is provider-neutral.
        // No provider-specific response_format API is used.
        var systemPrompt =
            $"You must respond with valid JSON that conforms exactly to this schema. " +
            $"Do not include any text outside the JSON object.\n\nSchema:\n{jsonSchema}";

        var (chatClient, _) = await _agentFactory.CreateSingleClientAsync(cancellationToken);

        var chatOptions = new ChatOptions
        {
            Instructions = systemPrompt,
            ToolMode = ChatToolMode.None
        };

        var messages = new List<ChatMessage>
        {
            new(ChatRole.User, message)
        };

        var response = await chatClient.GetResponseAsync(messages, chatOptions, cancellationToken);
        var text = response.Text ?? string.Empty;

        // Validate before storing so callers do not receive unparseable content silently.
        try
        {
            JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                $"Model did not return valid JSON. Response was: {text}");
        }

        var assistantMessage = new AgentMessage(
            Guid.NewGuid().ToString("N"),
            sessionId,
            AgentMessageRole.Assistant,
            text,
            DateTimeOffset.UtcNow,
            new Dictionary<string, string>
            {
                ["agent"] = "structured-output",
                ["schema"] = jsonSchema
            });

        await _historyStore.AppendAsync(assistantMessage, cancellationToken);
        return assistantMessage;
    }
}
