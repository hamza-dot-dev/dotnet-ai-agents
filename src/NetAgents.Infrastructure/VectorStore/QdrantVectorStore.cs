using System.Security.Cryptography;
using System.Text;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using static Qdrant.Client.Grpc.Conditions;

namespace NetAgents.Infrastructure.VectorStore;

/// <summary>
/// Qdrant-backed vector store for production retrieval.
/// </summary>
/// <remarks>
/// Creates a Qdrant vector store with an explicit client for integration tests.
/// </remarks>
public sealed class QdrantVectorStore(QdrantClient client, string collectionName) : IVectorStore
{
    private const string ChunkIdPayloadKey = "chunkId";
    private const string DocumentIdPayloadKey = "documentId";
    private const string SourcePayloadKey = "source";
    private const string IndexPayloadKey = "index";
    private const string ContentPayloadKey = "content";
    private const string MetadataPrefix = "metadata_";

    private readonly QdrantClient _client = client;
    private readonly string _collectionName = string.IsNullOrWhiteSpace(collectionName) ? "documents" : collectionName;
    private readonly SemaphoreSlim _collectionLock = new(1, 1);
    private int? _vectorSize;

    /// <summary>
    /// Creates a Qdrant vector store from configuration.
    /// </summary>
    public QdrantVectorStore(VectorStoreOptions options)
        : this(CreateClient(options), options.CollectionName)
    {
    }

    /// <inheritdoc />
    public async ValueTask UpsertAsync(
        DocumentChunk chunk,
        ReadOnlyMemory<float> embedding,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(chunk);

        await EnsureCollectionAsync(embedding.Length, cancellationToken);

        var point = new PointStruct
        {
            Id = ToPointId(chunk.Id),
            Vectors = embedding.ToArray()
        };

        foreach (var item in ToPayload(chunk))
        {
            point.Payload[item.Key] = item.Value;
        }

        await _client.UpsertAsync(
            _collectionName,
            [point],
            wait: true,
            cancellationToken: cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<SearchResult>> SearchAsync(
        ReadOnlyMemory<float> queryEmbedding,
        int limit,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        // Return empty results rather than throwing when nothing has been ingested yet.
        if (!await _client.CollectionExistsAsync(_collectionName, cancellationToken))
            return [];

        var points = await _client.SearchAsync(
            _collectionName,
            queryEmbedding,
            limit: (ulong)limit,
            payloadSelector: true,
            cancellationToken: cancellationToken);

        return [.. points.Select((point, index) => new SearchResult(ToDocumentChunk(point), point.Score, index + 1))];
    }

    /// <inheritdoc />
    public async ValueTask DeleteDocumentAsync(
        string documentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(documentId);

        await _client.DeleteAsync(
            _collectionName,
            MatchKeyword(DocumentIdPayloadKey, documentId),
            wait: true,
            cancellationToken: cancellationToken);
    }

    private async ValueTask EnsureCollectionAsync(int vectorSize, CancellationToken cancellationToken)
    {
        if (_vectorSize == vectorSize)
        {
            return;
        }

        await _collectionLock.WaitAsync(cancellationToken);
        try
        {
            if (_vectorSize == vectorSize)
            {
                return;
            }

            // The collection is created lazily because embedding dimensions belong to
            // the selected model and must not be duplicated in appsettings.
            // See: /docs/concepts/02-rag-explained.md#embedding-dimensions
            if (!await _client.CollectionExistsAsync(_collectionName, cancellationToken))
            {
                await _client.CreateCollectionAsync(
                    _collectionName,
                    new VectorParams
                    {
                        Size = (ulong)vectorSize,
                        Distance = Distance.Cosine
                    },
                    cancellationToken: cancellationToken);
            }

            _vectorSize = vectorSize;
        }
        finally
        {
            _collectionLock.Release();
        }
    }

    private static QdrantClient CreateClient(VectorStoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var endpoint = new Uri(options.Endpoint);
        var port = endpoint.Port == 6333 ? 6334 : endpoint.Port;

        // appsettings exposes the HTTP endpoint because it is what operators test with curl,
        // while the .NET client speaks gRPC and therefore uses Qdrant's paired gRPC port.
        return new QdrantClient(endpoint.Host, port, https: endpoint.Scheme == Uri.UriSchemeHttps);
    }

    private static Dictionary<string, Value> ToPayload(DocumentChunk chunk)
    {
        var payload = new Dictionary<string, Value>
        {
            [ChunkIdPayloadKey] = chunk.Id,
            [DocumentIdPayloadKey] = chunk.DocumentId,
            [SourcePayloadKey] = chunk.Source,
            [IndexPayloadKey] = chunk.Index,
            [ContentPayloadKey] = chunk.Content
        };

        if (chunk.Metadata is null)
        {
            return payload;
        }

        foreach (var item in chunk.Metadata)
        {
            payload[$"{MetadataPrefix}{item.Key}"] = item.Value;
        }

        return payload;
    }

    private static DocumentChunk ToDocumentChunk(ScoredPoint point)
    {
        var metadata = point.Payload
            .Where(item => item.Key.StartsWith(MetadataPrefix, StringComparison.Ordinal))
            .ToDictionary(
                item => item.Key[MetadataPrefix.Length..],
                item => item.Value.StringValue);

        return new DocumentChunk(
            GetString(point.Payload, ChunkIdPayloadKey),
            GetString(point.Payload, DocumentIdPayloadKey),
            GetString(point.Payload, SourcePayloadKey),
            (int)GetInteger(point.Payload, IndexPayloadKey),
            GetString(point.Payload, ContentPayloadKey),
            metadata);
    }

    private static string GetString(IDictionary<string, Value> payload, string key) =>
        payload.TryGetValue(key, out var value) ? value.StringValue : string.Empty;

    private static long GetInteger(IDictionary<string, Value> payload, string key) =>
        payload.TryGetValue(key, out var value) ? value.IntegerValue : 0;

    private static PointId ToPointId(string chunkId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(chunkId));
        var bytes = hash[..16];

        return new PointId { Uuid = new Guid(bytes).ToString("D") };
    }
}
