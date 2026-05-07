using Microsoft.Extensions.Configuration;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;

namespace NetAgents.Infrastructure.AI.Providers;

/// <summary>
/// Creates Microsoft Agent Framework compatible clients from configuration.
/// </summary>
public sealed class AgentRuntimeFactory : IAgentRuntimeFactory<AgentRuntime>
{
    private readonly AIOptions _options;

    /// <summary>
    /// Creates the factory from the application's configuration root.
    /// </summary>
    public AgentRuntimeFactory(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        _options = ReadOptions(configuration);
    }

    /// <inheritdoc />
    public ValueTask<AgentRuntime> CreateAsync(
        AgentConfig config,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var options = Merge(config);
        var provider = CreateProvider(options.Provider);

        // Provider selection happens here so swapping Ollama, OpenAI, or Azure OpenAI
        // stays a configuration concern instead of leaking conditionals into callers.
        return ValueTask.FromResult<AgentRuntime>(provider.CreateClients(options));
    }

    /// <summary>
    /// Creates chat and embedding clients from the configured AI section.
    /// </summary>
    public AgentRuntime Create()
    {
        var provider = CreateProvider(_options.Provider);

        // Fresh provider clients keep per-agent tool and session state out of shared
        // singletons while still letting the provider setup remain configuration-only.
        // See: /docs/concepts/03-memory-types.md#session-isolation
        return provider.CreateClients(_options);
    }

    private static AIOptions ReadOptions(IConfiguration configuration)
    {
        var section = configuration.GetSection("AI");

        return new AIOptions
        {
            Provider = ValueOrDefault(section["Provider"], "Ollama"),
            ChatModel = ValueOrDefault(section["ChatModel"], "llama3.2"),
            EmbeddingModel = ValueOrDefault(section["EmbeddingModel"], "nomic-embed-text"),
            Endpoint = ValueOrDefault(section["Endpoint"], "http://localhost:11434"),
            ApiKey = section["ApiKey"] ?? string.Empty
        };
    }

    private AIOptions Merge(AgentConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        return new AIOptions
        {
            Provider = ValueOrDefault(config.Provider, _options.Provider),
            ChatModel = ValueOrDefault(config.ChatModel, _options.ChatModel),
            EmbeddingModel = ValueOrDefault(config.EmbeddingModel, _options.EmbeddingModel),
            Endpoint = ValueOrDefault(config.Endpoint, _options.Endpoint),
            ApiKey = _options.ApiKey
        };
    }

    private static IAgentProvider CreateProvider(string provider) =>
        provider.Trim().ToUpperInvariant() switch
        {
            "OLLAMA" => new OllamaProvider(),
            "OPENAI" => new OpenAIProvider(),
            "AZUREOPENAI" or "AZURE_OPENAI" or "AZURE OPENAI" => new AzureOpenAIProvider(),
            _ => throw new InvalidOperationException(
                $"AI provider '{provider}' is not supported. Use Ollama, OpenAI, or AzureOpenAI.")
        };

    private static string ValueOrDefault(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
