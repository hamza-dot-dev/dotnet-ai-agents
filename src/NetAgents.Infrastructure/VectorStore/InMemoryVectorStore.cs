using System.Collections.Concurrent;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;

namespace NetAgents.Infrastructure.VectorStore;

/// <summary>
/// In-memory vector store intended for tests and local workflows that should not require Docker.
/// </summary>
public sealed class InMemoryVectorStore : IVectorStore
{
    private readonly ConcurrentDictionary<string, StoredVector> _vectors = new();

    /// <inheritdoc />
    public ValueTask UpsertAsync(
        DocumentChunk chunk,
        ReadOnlyMemory<float> embedding,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(chunk);

        _vectors[chunk.Id] = new StoredVector(chunk, embedding.ToArray());
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<SearchResult>> SearchAsync(
        ReadOnlyMemory<float> queryEmbedding,
        int limit,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var query = queryEmbedding.ToArray();

        // Cosine similarity mirrors Qdrant's configured distance so unit tests exercise
        // the same ranking semantics without depending on a running vector database.
        // See: /docs/concepts/02-rag-explained.md#retrieval
        var results = _vectors.Values
            .Select(item => new
            {
                item.Chunk,
                Score = CosineSimilarity(query, item.Embedding)
            })
            .OrderByDescending(item => item.Score)
            .Take(limit)
            .Select((item, index) => new SearchResult(item.Chunk, item.Score, index + 1))
            .ToArray();

        return ValueTask.FromResult<IReadOnlyList<SearchResult>>(results);
    }

    /// <inheritdoc />
    public ValueTask DeleteDocumentAsync(
        string documentId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentException.ThrowIfNullOrWhiteSpace(documentId);

        foreach (var item in _vectors)
        {
            if (item.Value.Chunk.DocumentId == documentId)
            {
                _vectors.TryRemove(item.Key, out _);
            }
        }

        return ValueTask.CompletedTask;
    }

    private static double CosineSimilarity(float[] left, float[] right)
    {
        if (left.Length == 0 || right.Length == 0 || left.Length != right.Length)
        {
            return 0;
        }

        double dot = 0;
        double leftMagnitude = 0;
        double rightMagnitude = 0;

        for (var i = 0; i < left.Length; i++)
        {
            dot += left[i] * right[i];
            leftMagnitude += left[i] * left[i];
            rightMagnitude += right[i] * right[i];
        }

        if (leftMagnitude == 0 || rightMagnitude == 0)
        {
            return 0;
        }

        return dot / (Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude));
    }

    private sealed record StoredVector(DocumentChunk Chunk, float[] Embedding);
}
