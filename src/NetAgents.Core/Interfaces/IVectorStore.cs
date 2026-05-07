using NetAgents.Core.Models;

namespace NetAgents.Core.Interfaces;

/// <summary>
/// Stores and searches embedded document chunks without exposing a specific vector database.
/// Implementations may use Qdrant, an in-memory test store, or another vector database behind the same contract.
/// </summary>
/// <remarks>
/// See: /docs/concepts/02-rag-explained.md#vector-store-contract
/// </remarks>
public interface IVectorStore
{
    /// <summary>
    /// Stores a document chunk and its embedding in the vector store.
    /// The chunk ID must be globally unique and deterministic so re-ingestion can update rather than duplicate content.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/02-rag-explained.md#ingestion-pipeline
    /// </remarks>
    ValueTask UpsertAsync(
        DocumentChunk chunk,
        ReadOnlyMemory<float> embedding,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for chunks nearest to a query embedding and returns ranked results.
    /// The limit belongs in the contract so every store enforces caller-controlled retrieval size.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/02-rag-explained.md#retrieval
    /// </remarks>
    ValueTask<IReadOnlyList<SearchResult>> SearchAsync(
        ReadOnlyMemory<float> queryEmbedding,
        int limit,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes all chunks associated with one source document.
    /// Document-level deletion is required so re-ingestion and privacy workflows do not depend on vector-store-specific filters.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/02-rag-explained.md#document-lifecycle
    /// </remarks>
    ValueTask DeleteDocumentAsync(
        string documentId,
        CancellationToken cancellationToken = default);
}
