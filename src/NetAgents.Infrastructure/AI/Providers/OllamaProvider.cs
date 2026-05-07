using OllamaSharp;

namespace NetAgents.Infrastructure.AI.Providers;

/// <summary>
/// Builds Agent Framework clients backed by a local Ollama endpoint.
/// </summary>
public sealed class OllamaProvider : IAgentProvider
{
    /// <inheritdoc />
    public AgentRuntime CreateClients(AIOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // OllamaSharp implements both IChatClient and IEmbeddingGenerator, so local
        // development stays on the same Microsoft.Extensions.AI abstraction as hosted providers.
        // Timeout.InfiniteTimeSpan disables the 100 s HttpClient default; local model
        // inference can easily exceed that. Per-request cancellation via CancellationToken
        // still terminates the call if the caller cancels or the request pipeline times out.
        var uri = new Uri(options.Endpoint);

        return new AgentRuntime(
            new OllamaApiClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan, BaseAddress = uri }, options.ChatModel),
            new OllamaApiClient(new HttpClient { Timeout = Timeout.InfiniteTimeSpan, BaseAddress = uri }, options.EmbeddingModel));
    }
}
