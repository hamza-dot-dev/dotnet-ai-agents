using Microsoft.Extensions.AI;

namespace NetAgents.Infrastructure.AI.Providers;

/// <summary>
/// Chat and embedding clients created from one provider configuration.
/// </summary>
public sealed record AgentRuntime(
    IChatClient ChatClient,
    IEmbeddingGenerator<string, Embedding<float>> EmbeddingGenerator);
