using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;
using NetAgents.Infrastructure.AI.Providers;

namespace NetAgents.Infrastructure.AI.Plugins;

/// <summary>
/// Agent Framework tool that exposes document retrieval to agents.
/// </summary>
/// <remarks>
/// Creates the document search plugin.
/// </remarks>
public sealed class DocumentSearchPlugin(
    IVectorStore vectorStore,
    AgentRuntimeFactory providerFactory,
    ILogger<DocumentSearchPlugin> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IVectorStore _vectorStore = vectorStore;
    private readonly AgentRuntimeFactory _providerFactory = providerFactory;
    private readonly ILogger<DocumentSearchPlugin> _logger = logger;

    /// <summary>
    /// Searches indexed document chunks.
    /// </summary>
    [Description("Searches the uploaded document knowledge base and returns the top matching passages. Use this when the user asks a question that requires factual information from uploaded documents.")]
    public async Task<string> SearchDocumentsAsync(
        [Description("The natural language question or phrase to search for in uploaded documents.")]
        string query,
        [Description("The maximum number of matching passages to return.")]
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        _logger.LogInformation("[Tool:document-search] Query: \"{Query}\" | limit={Limit}", query, limit);

        var embeddingGenerator = _providerFactory.Create().EmbeddingGenerator;
        var embedding = await embeddingGenerator.GenerateVectorAsync(query, cancellationToken: cancellationToken);
        var results = (await _vectorStore.SearchAsync(embedding, limit, cancellationToken)).ToList();

        if (results.Count == 0)
        {
            _logger.LogInformation("[Tool:document-search] No results found");
        }
        else
        {
            var top = results[0];
            _logger.LogInformation(
                "[Tool:document-search] Found {Count} result(s) | top: \"{Source}\" score={Score:F2}",
                results.Count, top.Chunk.Source, top.Score);
        }

        // The tool returns compact JSON so the model receives ranked evidence and
        // citations without having to infer structure from prose.
        // See: /docs/concepts/04-tools-and-plugins.md#tool-output-shape
        return JsonSerializer.Serialize(results.Select(ToToolResult), JsonOptions);
    }

    private static DocumentSearchToolResult ToToolResult(SearchResult result) =>
        new(
            result.Rank,
            result.Score,
            result.Chunk.DocumentId,
            result.Chunk.Source,
            result.Chunk.Index,
            result.Chunk.Content,
            result.Chunk.Metadata ?? new Dictionary<string, string>());

    private sealed record DocumentSearchToolResult(
        int Rank,
        double Score,
        string DocumentId,
        string Source,
        int ChunkIndex,
        string Passage,
        IReadOnlyDictionary<string, string> Metadata);
}
