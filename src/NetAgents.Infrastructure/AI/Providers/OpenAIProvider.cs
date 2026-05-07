using Microsoft.Extensions.AI;
using OpenAI.Chat;
using OpenAI.Embeddings;

namespace NetAgents.Infrastructure.AI.Providers;

/// <summary>
/// Builds Agent Framework clients backed by OpenAI-compatible hosted APIs.
/// </summary>
public sealed class OpenAIProvider : IAgentProvider
{
    /// <inheritdoc />
    public AgentRuntime CreateClients(AIOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        RequireApiKey(options);

        // OpenAI is wired through Microsoft.Extensions.AI so Agent Framework receives
        // the same provider-neutral client shape as Ollama and Azure OpenAI.
        // See: /docs/guides/04-swap-providers.md#openai
        return new AgentRuntime(
            new ChatClient(options.ChatModel, options.ApiKey).AsIChatClient(),
            new EmbeddingClient(options.EmbeddingModel, options.ApiKey).AsIEmbeddingGenerator());
    }

    private static void RequireApiKey(AIOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("OpenAI requires AI:ApiKey to be configured.");
        }
    }
}
