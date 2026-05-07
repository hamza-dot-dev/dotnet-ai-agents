using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;
using NetAgents.Infrastructure.AI.Providers;

namespace NetAgents.Infrastructure.AI.Plugins;

/// <summary>
/// Agent Framework tools for writing observations to and reading from long-term vector memory.
/// Closes the loop between short-term conversation history and the durable vector store so
/// agents can accumulate knowledge across sessions.
/// </summary>
/// <remarks>
/// Creates the memory plugin from the document ingester, vector store, and provider factory.
/// </remarks>
public sealed class MemoryPlugin(
    IKnowledgeIngester ingester,
    IVectorStore vectorStore,
    AgentRuntimeFactory providerFactory,
    ILogger<MemoryPlugin> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IKnowledgeIngester _ingester = ingester;
    private readonly IVectorStore _vectorStore = vectorStore;
    private readonly AgentRuntimeFactory _providerFactory = providerFactory;
    private readonly ILogger<MemoryPlugin> _logger = logger;

    /// <summary>
    /// Stores an observation in long-term memory.
    /// </summary>
    [Description("Stores an observation or fact in long-term memory so it can be recalled in future sessions. Use this when the user shares information that should be remembered beyond this conversation.")]
    public async Task<string> RememberAsync(
        [Description("The fact or observation to store in long-term memory.")]
        string observation,
        [Description("A short tag or topic label to associate with this memory (e.g. 'project-alpha', 'user-preferences').")]
        string tag,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(observation);
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);

        _logger.LogInformation("[Tool:memory-remember] Storing tag: {Tag}", tag);

        // Deterministic ID prevents duplicate memories for the same observation and tag.
        var id = ToSha256($"{tag}:{observation}");

        var document = new Document(
            id,
            Source: $"memory:{tag}",
            Content: observation,
            Metadata: new Dictionary<string, string> { ["tag"] = tag });

        await _ingester.IngestAsync(document, cancellationToken);
        return "Stored.";
    }

    /// <summary>
    /// Recalls relevant memories from long-term storage.
    /// </summary>
    [Description("Searches long-term memory for facts or observations relevant to the query. Use this at the start of a session or when the user references something that may have been stored previously.")]
    public async Task<string> RecallAsync(
        [Description("The question or topic to search long-term memory for.")]
        string query,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        _logger.LogInformation("[Tool:memory-recall] Query: {Query}", query);

        var embeddingGenerator = _providerFactory.Create().EmbeddingGenerator;
        var embedding = await embeddingGenerator.GenerateVectorAsync(query, cancellationToken: cancellationToken);
        var results = await _vectorStore.SearchAsync(embedding, limit: 5, cancellationToken);

        // Filter to memory-sourced chunks so document search results do not bleed in.
        var memories = results
            .Where(r => r.Chunk.Source.StartsWith("memory:", StringComparison.OrdinalIgnoreCase))
            .Select(r => r.Chunk.Content)
            .ToArray();

        return memories.Length == 0
            ? "No relevant memories found."
            : JsonSerializer.Serialize(memories, JsonOptions);
    }

    private static string ToSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
