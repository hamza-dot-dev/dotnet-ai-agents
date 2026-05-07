using NetAgents.Core.Models;

namespace NetAgents.Core.Interfaces;

/// <summary>
/// Converts source documents into chunks that can be embedded and stored for retrieval.
/// The contract stays provider-neutral so ingestion can be tested without Docker or an LLM provider.
/// </summary>
/// <remarks>
/// See: /docs/concepts/02-rag-explained.md#ingestion-pipeline
/// </remarks>
public interface IKnowledgeIngester
{
    /// <summary>
    /// Splits a document into deterministic chunks ready for storage.
    /// Chunk IDs must be stable across re-ingestion so replacing a vector store does not change deduplication behavior.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/02-rag-explained.md#chunking
    /// </remarks>
    ValueTask<IReadOnlyList<DocumentChunk>> ChunkAsync(
        Document document,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Chunks and stores a document through the configured vector store.
    /// Implementations should preserve source metadata so retrieval results can cite where facts came from.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/02-rag-explained.md#ingestion-pipeline
    /// </remarks>
    ValueTask<IReadOnlyList<DocumentChunk>> IngestAsync(
        Document document,
        CancellationToken cancellationToken = default);
}
