using Azure;
using Azure.AI.OpenAI;
using Microsoft.Extensions.AI;

namespace NetAgents.Infrastructure.AI.Providers;

/// <summary>
/// Builds Agent Framework clients backed by Azure OpenAI deployments.
/// </summary>
public sealed class AzureOpenAIProvider : IAgentProvider
{
    /// <inheritdoc />
    public AgentRuntime CreateClients(AIOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        RequireAzureSettings(options);

        var client = new AzureOpenAIClient(new Uri(options.Endpoint), new AzureKeyCredential(options.ApiKey));

        // Azure OpenAI uses deployment names where OpenAI uses model names, but both
        // flow through ChatModel and EmbeddingModel so callers never branch on provider.
        // See: /docs/guides/04-swap-providers.md#azure-openai
        return new AgentRuntime(
            client.GetChatClient(options.ChatModel).AsIChatClient(),
            client.GetEmbeddingClient(options.EmbeddingModel).AsIEmbeddingGenerator());
    }

    private static void RequireAzureSettings(AIOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Endpoint))
        {
            throw new InvalidOperationException("Azure OpenAI requires AI:Endpoint to be configured.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException("Azure OpenAI requires AI:ApiKey to be configured.");
        }
    }
}
