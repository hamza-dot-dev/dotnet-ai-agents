using Microsoft.AspNetCore.Mvc;
using NetAgents.Application.Common;
using NetAgents.Application.UseCases.Extraction;

namespace NetAgents.Api.Controllers;

/// <summary>
/// HTTP endpoints for schema-constrained structured data extraction.
/// </summary>
/// <remarks>
/// Creates the controller from Application handlers.
/// </remarks>
[ApiController]
[Route("api/extraction")]
public sealed class ExtractionController(ICommandHandler<ExtractSchemaCommand, AgentResponse> extractSchema) : ControllerBase
{
    private readonly ICommandHandler<ExtractSchemaCommand, AgentResponse> _extractSchema = extractSchema;

    /// <summary>
    /// Forces the agent to respond with valid JSON conforming to the caller-supplied schema.
    /// The schema constraint is injected into the system prompt so this works across all providers.
    /// Throws if the model does not return parseable JSON.
    /// </summary>
    [HttpPost("structured")]
    public async ValueTask<ActionResult<AgentResponse>> ExtractStructuredAsync(
        ExtractSchemaRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _extractSchema.HandleAsync(
            new ExtractSchemaCommand(request.SessionId, request.Message, request.JsonSchema),
            cancellationToken);

        return Ok(response);
    }
}

/// <summary>
/// HTTP request body for schema-constrained extraction.
/// </summary>
/// <param name="SessionId">Conversation identifier used to isolate session memory.</param>
/// <param name="Message">User message or content to extract structured data from.</param>
/// <param name="JsonSchema">JSON schema string the response must conform to.</param>
public sealed record ExtractSchemaRequest(string SessionId, string Message, string JsonSchema);
