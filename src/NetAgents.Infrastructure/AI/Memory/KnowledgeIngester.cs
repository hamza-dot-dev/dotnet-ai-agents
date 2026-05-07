using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;
using NetAgents.Infrastructure.AI.Providers;

namespace NetAgents.Infrastructure.AI.Memory;

/// <summary>
/// Chunks documents, generates embeddings, and stores them through the configured vector store.
/// </summary>
/// <remarks>
/// Creates the ingestion pipeline.
/// </remarks>
public sealed class KnowledgeIngester(
    IVectorStore vectorStore,
    AgentRuntimeFactory providerFactory,
    ILogger<KnowledgeIngester> logger,
    DocumentChunkingOptions? chunkingOptions = null) : IKnowledgeIngester
{
    private readonly IVectorStore _vectorStore = vectorStore;
    private readonly AgentRuntimeFactory _providerFactory = providerFactory;
    private readonly DocumentChunkingOptions _chunkingOptions = chunkingOptions ?? new DocumentChunkingOptions();
    private readonly ILogger<KnowledgeIngester> _logger = logger;

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<DocumentChunk>> ChunkAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(document);
        ValidateChunkingOptions();

        var content = document.Content.Trim();
        if (content.Length == 0)
        {
            return ValueTask.FromResult<IReadOnlyList<DocumentChunk>>([]);
        }

        var chunks = new List<DocumentChunk>();
        var index = 0;
        var cursor = 0;

        while (cursor < content.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var length = Math.Min(_chunkingOptions.MaxChunkCharacters, content.Length - cursor);
            var end = FindChunkEnd(content, cursor, length);
            var chunkText = content[cursor..end].Trim();

            if (chunkText.Length > 0)
            {
                chunks.Add(new DocumentChunk(
                    CreateChunkId(document.Source, index),
                    document.Id,
                    document.Source,
                    index,
                    chunkText,
                    document.Metadata));

                index++;
            }

            if (end == content.Length)
            {
                break;
            }

            // Overlap is character-based so re-ingestion remains deterministic across
            // platforms and does not depend on tokenizer implementations.
            // See: /docs/concepts/02-rag-explained.md#chunking
            cursor = Math.Max(end - _chunkingOptions.OverlapCharacters, cursor + 1);
        }

        return ValueTask.FromResult<IReadOnlyList<DocumentChunk>>(chunks);
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<DocumentChunk>> IngestAsync(
        Document document,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        _logger.LogInformation(
            "[Ingest] Starting | documentId: {DocumentId}, source: {Source}, content: {Characters} chars",
            document.Id, document.Source, document.Content.Length);

        var chunks = await ChunkAsync(document, cancellationToken);
        if (chunks.Count == 0)
        {
            _logger.LogWarning("[Ingest] No chunks produced for documentId: {DocumentId}, content may be empty", document.Id);
            return chunks;
        }

        _logger.LogInformation(
            "[Ingest] Chunked into {ChunkCount} chunk(s) (max {MaxChars} chars, {OverlapChars} overlap)",
            chunks.Count, _chunkingOptions.MaxChunkCharacters, _chunkingOptions.OverlapCharacters);

        var embeddingGenerator = _providerFactory.Create().EmbeddingGenerator;

        for (var i = 0; i < chunks.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var chunk = chunks[i];

            _logger.LogInformation(
                "[Ingest] Embedding chunk {Current}/{Total} | chunkId: {ChunkId}, length: {Length} chars",
                i + 1, chunks.Count, chunk.Id, chunk.Content.Length);

            var embedding = await embeddingGenerator.GenerateVectorAsync(
                chunk.Content,
                cancellationToken: cancellationToken);

            await _vectorStore.UpsertAsync(chunk, embedding, cancellationToken);

            _logger.LogDebug("[Ingest] Stored chunk {Current}/{Total} in vector store", i + 1, chunks.Count);
        }

        _logger.LogInformation(
            "[Ingest] Complete | documentId: {DocumentId}, {ChunkCount} chunk(s) stored in {ElapsedMs}ms",
            document.Id, chunks.Count, sw.ElapsedMilliseconds);

        return chunks;
    }

    private void ValidateChunkingOptions()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_chunkingOptions.MaxChunkCharacters);
        ArgumentOutOfRangeException.ThrowIfNegative(_chunkingOptions.OverlapCharacters);

        if (_chunkingOptions.OverlapCharacters >= _chunkingOptions.MaxChunkCharacters)
        {
            throw new InvalidOperationException("Chunk overlap must be smaller than the maximum chunk size.");
        }
    }

    private static int FindChunkEnd(string content, int start, int length)
    {
        var hardEnd = start + length;
        if (hardEnd >= content.Length)
        {
            return content.Length;
        }

        for (var i = hardEnd; i > start; i--)
        {
            if (char.IsWhiteSpace(content[i - 1]))
            {
                return i;
            }
        }

        return hardEnd;
    }

    private static string CreateChunkId(string source, int index)
    {
        var input = $"{source}:{index}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));

        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
