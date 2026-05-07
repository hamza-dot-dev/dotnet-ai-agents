using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using NetAgents.Core.Interfaces;
using NetAgents.Core.Models;
using NetAgents.Infrastructure.AI.Providers;

namespace NetAgents.Infrastructure.AI.Agents;

/// <summary>
/// Builds agent clients from Core configuration models and named tool registrations.
/// </summary>
public sealed class AgentTeamFactory
{
    private static readonly string[] DefaultPlugins =
    [
        "document-search", "date-time", "http-api", "memory-recall", "memory-remember",
        "order-get", "order-update-shipping" // demo tools, replace with your own domain plugins
    ];

    private const string SystemPrompt =
        "You are a production assistant with access to a document knowledge base, external HTTP APIs, date-time, and memory tools.\n\n" +
        "Rules you must follow without exception:\n\n" +
        "1. For questions about documentation, policies, or how-to instructions: call document-search first. Base your answer on what the tool returns. If it returns no results, say so explicitly. Do not answer from general knowledge.\n\n" +
        "2. For actions on external systems: use http-api. Always read the current state before making any changes. Check the \"success\" field in every http-api response. If success is false, stop and report the error with the status code and message. Do not proceed with further operations.\n\n" +
        "3. For multi-step tasks: chain tool calls in order. The result of one call informs the next. Never skip a step.\n\n" +
        "4. Never assume an operation succeeded. Only report something as done if you received a response with \"success\": true.\n\n" +
        "5. Answer simple questions concisely. For multi-step operations, report each step taken and its outcome.";

    private readonly AgentRuntimeFactory _providerFactory;
    private readonly IToolRegistry<AITool> _pluginRegistry;
    private readonly AgentRuntimeOptions _runtimeOptions;
    private readonly string _provider;
    private readonly string _chatModel;
    private readonly string _embeddingModel;
    private readonly string _endpoint;

    /// <summary>
    /// Creates a factory from provider configuration and the shared plugin registry.
    /// </summary>
    public AgentTeamFactory(
        AgentRuntimeFactory providerFactory,
        IToolRegistry<AITool> pluginRegistry,
        AgentRuntimeOptions runtimeOptions,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        _providerFactory = providerFactory;
        _pluginRegistry = pluginRegistry;
        _runtimeOptions = runtimeOptions;

        var ai = configuration.GetSection("AI");
        _provider = ValueOrDefault(ai["Provider"], "Ollama");
        _chatModel = ValueOrDefault(ai["ChatModel"], "llama3.1:8b");
        _embeddingModel = ValueOrDefault(ai["EmbeddingModel"], "nomic-embed-text");
        _endpoint = ValueOrDefault(ai["Endpoint"], "http://localhost:11434");
    }

    /// <summary>
    /// Creates the agent used by the unified chat endpoint.
    /// Returns an <see cref="IChatClient"/> with automatic function invocation already
    /// wired in so callers call <see cref="IChatClient.GetResponseAsync"/> once and receive
    /// the final text after all tool calls have been dispatched.
    /// </summary>
    public ValueTask<(IChatClient Client, ChatOptions Options)> CreateSingleClientAsync(
        CancellationToken cancellationToken = default)
    {
        var config = NewConfig("primary-agent", SystemPrompt, DefaultPlugins);
        return CreateFunctionInvokingClientAsync(config, cancellationToken);
    }

    // Wraps the raw provider client with FunctionInvokingChatClient so callers get
    // automatic tool dispatch without managing the loop themselves.
    private async ValueTask<(IChatClient Client, ChatOptions Options)> CreateFunctionInvokingClientAsync(
        AgentConfig config,
        CancellationToken cancellationToken)
    {
        var clients = await _providerFactory.CreateAsync(config, cancellationToken);

        var chatClient = clients.ChatClient
            .AsBuilder()
            .UseFunctionInvocation(configure: c => c.MaximumIterationsPerRequest = config.MaxIterations)
            .Build();

        return (chatClient, CreateChatOptions(config));
    }

    private ChatOptions CreateChatOptions(AgentConfig config)
    {
        // Agent Framework uses Microsoft.Extensions.AI tools, which keeps tool calling
        // provider-neutral.
        return new ChatOptions
        {
            Instructions = config.SystemPrompt,
            ToolMode = ChatToolMode.Auto,
            Tools = config.PluginNames.Select(_pluginRegistry.Get).ToList()
        };
    }

    private AgentConfig NewConfig(
        string name,
        string systemPrompt,
        IReadOnlyList<string> pluginNames) =>
        new(
            name,
            _provider,
            _chatModel,
            _embeddingModel,
            _endpoint,
            systemPrompt,
            pluginNames,
            _runtimeOptions.MaxIterations);

    private static string ValueOrDefault(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
}
