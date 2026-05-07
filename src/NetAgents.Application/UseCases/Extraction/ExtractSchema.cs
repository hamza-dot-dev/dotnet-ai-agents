using NetAgents.Application.Common;
using NetAgents.Core.Interfaces;

namespace NetAgents.Application.UseCases.Extraction;

/// <summary>
/// Request for extracting structured JSON output from an agent response.
/// </summary>
/// <param name="SessionId">Conversation identifier that isolates chat history.</param>
/// <param name="Message">User message or content to extract structured data from.</param>
/// <param name="JsonSchema">JSON schema string the response must conform to.</param>
public sealed record ExtractSchemaCommand(string SessionId, string Message, string JsonSchema);

/// <summary>
/// Runs a single agent call constrained to return JSON matching the supplied schema.
/// </summary>
/// <remarks>
/// Creates the handler from the Core structured output contract.
/// </remarks>
public sealed class ExtractSchemaHandler(ISchemaExtractor schemaExtractor) : ICommandHandler<ExtractSchemaCommand, AgentResponse>
{
    private readonly ISchemaExtractor _schemaExtractor = schemaExtractor;

    /// <inheritdoc />
    public async ValueTask<AgentResponse> HandleAsync(
        ExtractSchemaCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.SessionId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Message);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.JsonSchema);

        var message = await _schemaExtractor.ExtractAsync(
            command.SessionId,
            command.Message,
            command.JsonSchema,
            cancellationToken);

        return AgentResponse.FromMessage(message);
    }
}
