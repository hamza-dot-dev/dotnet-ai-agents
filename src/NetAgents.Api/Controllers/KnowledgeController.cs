using Microsoft.AspNetCore.Mvc;
using NetAgents.Application.Common;
using NetAgents.Application.UseCases.Knowledge;

namespace NetAgents.Api.Controllers;

/// <summary>
/// HTTP endpoints for ingesting and searching the agent knowledge store.
/// </summary>
/// <remarks>
/// Creates the controller from Application handlers.
/// </remarks>
[ApiController]
[Route("api/knowledge")]
public sealed class KnowledgeController(
    ICommandHandler<IngestDocumentCommand, IngestDocumentResponse> ingestDocument,
    ICommandHandler<SearchDocumentsCommand, IReadOnlyList<SearchDocumentsResponse>> searchDocuments) : ControllerBase
{
    private readonly ICommandHandler<IngestDocumentCommand, IngestDocumentResponse> _ingestDocument = ingestDocument;
    private readonly ICommandHandler<SearchDocumentsCommand, IReadOnlyList<SearchDocumentsResponse>> _searchDocuments = searchDocuments;

    /// <summary>
    /// Ingests one plain text document into the agent knowledge store.
    /// The document is chunked, embedded, and stored in the vector store for retrieval.
    /// </summary>
    [HttpPost("ingest")]
    public async ValueTask<ActionResult<IngestDocumentResponse>> IngestAsync(
        IngestDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _ingestDocument.HandleAsync(
            new IngestDocumentCommand(
                request.DocumentId,
                request.Source,
                request.Content,
                request.Metadata),
            cancellationToken);

        return Ok(response);
    }

    /// <summary>
    /// Reads a plain text file from the given path and ingests its content into the agent knowledge store.
    /// Supported formats: .txt, .md, .json, .csv, .html, and any other UTF-8 text file.
    /// Binary formats such as .pdf, .docx, and .xlsx are not supported. Extract text from those before ingesting.
    /// The file path is resolved relative to the application working directory.
    /// </summary>
    [HttpPost("ingest/file")]
    public async ValueTask<ActionResult<IngestDocumentResponse>> IngestFileAsync(
        IngestFileRequest request,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveFilePath(request.FilePath);

        if (fullPath is null)
            return NotFound($"File not found: {request.FilePath}");

        var content = await System.IO.File.ReadAllTextAsync(fullPath, cancellationToken);
        var documentId = request.DocumentId ?? Path.GetFileNameWithoutExtension(fullPath);

        var response = await _ingestDocument.HandleAsync(
            new IngestDocumentCommand(documentId, request.FilePath, content, request.Metadata),
            cancellationToken);

        return Ok(response);
    }

    private static string? ResolveFilePath(string filePath)
    {
        if (Path.IsPathRooted(filePath))
            return System.IO.File.Exists(filePath) ? filePath : null;

        var dir = AppContext.BaseDirectory;
        while (dir is not null)
        {
            var candidate = Path.GetFullPath(Path.Combine(dir, filePath));
            if (System.IO.File.Exists(candidate))
                return candidate;
            dir = Path.GetDirectoryName(dir);
        }

        return null;
    }

    /// <summary>
    /// Searches indexed knowledge with a caller-provided embedding vector.
    /// Returns ranked results with content and source citations.
    /// </summary>
    [HttpPost("search")]
    public async ValueTask<ActionResult<IReadOnlyList<SearchDocumentsResponse>>> SearchAsync(
        SearchKnowledgeRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _searchDocuments.HandleAsync(
            new SearchDocumentsCommand(request.QueryEmbedding, request.Limit),
            cancellationToken);

        return Ok(response);
    }
}

/// <summary>
/// HTTP request body for knowledge ingestion.
/// </summary>
/// <param name="DocumentId">Stable document identifier supplied by the caller.</param>
/// <param name="Source">Original path, URI, or display name.</param>
/// <param name="Content">Plain text document content.</param>
/// <param name="Metadata">Optional metadata copied into chunks.</param>
public sealed record IngestDocumentRequest(
    string DocumentId,
    string Source,
    string Content,
    IReadOnlyDictionary<string, string>? Metadata = null);

/// <summary>
/// HTTP request body for file-based knowledge ingestion.
/// </summary>
/// <param name="FilePath">Path to a plain text file (.txt, .md, .json, .csv, .html, etc.), resolved relative to the application working directory. Binary formats such as .pdf and .docx are not supported.</param>
/// <param name="DocumentId">Optional stable identifier. Defaults to the file name without extension.</param>
/// <param name="Metadata">Optional metadata copied into chunks.</param>
public sealed record IngestFileRequest(
    string FilePath,
    string? DocumentId = null,
    IReadOnlyDictionary<string, string>? Metadata = null);

/// <summary>
/// HTTP request body for knowledge search.
/// </summary>
/// <param name="QueryEmbedding">Embedding generated by the configured provider.</param>
/// <param name="Limit">Maximum number of matches to return.</param>
public sealed record SearchKnowledgeRequest(
    float[] QueryEmbedding,
    int Limit = 5);
