using NetAgents.Application.Common;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;

namespace NetAgents.Application.UseCases.Knowledge;

/// <summary>
/// Request for ingesting one plain text document.
/// </summary>
/// <param name="DocumentId">Stable document identifier supplied by the caller.</param>
/// <param name="Source">Original path, URI, or display name for the document.</param>
/// <param name="Content">Plain text content to chunk and store.</param>
/// <param name="Metadata">Optional metadata copied into generated chunks.</param>
public sealed record IngestDocumentCommand(
    string DocumentId,
    string Source,
    string Content,
    IReadOnlyDictionary<string, string>? Metadata = null);

/// <summary>
/// Response returned after document ingestion.
/// </summary>
/// <param name="DocumentId">Document identifier that was ingested.</param>
/// <param name="ChunkCount">Number of chunks produced and stored.</param>
/// <param name="ChunkIds">Chunk identifiers created by the ingester.</param>
public sealed record IngestDocumentResponse(
    string DocumentId,
    int ChunkCount,
    IReadOnlyList<string> ChunkIds);

/// <summary>
/// Orchestrates document ingestion through the Core ingester contract.
/// </summary>
/// <remarks>
/// Creates the handler from the Core document ingestion contract.
/// </remarks>
public sealed class IngestDocumentHandler(IKnowledgeIngester documentIngester) : ICommandHandler<IngestDocumentCommand, IngestDocumentResponse>
{
    private readonly IKnowledgeIngester _documentIngester = documentIngester;

    /// <inheritdoc />
    public async ValueTask<IngestDocumentResponse> HandleAsync(
        IngestDocumentCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.DocumentId);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Source);
        ArgumentException.ThrowIfNullOrWhiteSpace(command.Content);

        var chunks = await _documentIngester.IngestAsync(
            new Document(command.DocumentId, command.Source, command.Content, command.Metadata),
            cancellationToken);

        return new IngestDocumentResponse(
            command.DocumentId,
            chunks.Count,
            chunks.Select(chunk => chunk.Id).ToArray());
    }
}
