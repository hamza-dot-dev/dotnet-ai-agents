using Microsoft.Extensions.DependencyInjection;
using NetAgents.Core.Interfaces;
using NetAgents.Infrastructure.AI.Agents;
using NetAgents.Infrastructure.AI.Memory;
using NetAgents.Infrastructure.AI.Plugins;
using NetAgents.Infrastructure.AI.Providers;
using NetAgents.Infrastructure.VectorStore;

namespace NetAgents.Infrastructure.Extensions;

/// <summary>
/// Registers infrastructure services without making the API project know concrete provider types.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds provider selection and Microsoft Agent Framework services.
    /// </summary>
    public static IServiceCollection AddNetAgentsInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The API layer depends on this single registration point so provider swaps stay
        // inside Infrastructure and do not violate the dependency direction.
        services.AddSingleton<AgentRuntimeFactory>();
        services.AddSingleton<IAgentRuntimeFactory<AgentRuntime>>(provider => provider.GetRequiredService<AgentRuntimeFactory>());
        services.AddSingleton<ISessionMemoryStore, SessionMemoryStore>();
        services.AddSingleton<IKnowledgeIngester, KnowledgeIngester>();
        services.AddSingleton<DocumentChunkingOptions>();
        services.AddSingleton<DocumentSearchPlugin>();
        services.AddSingleton<DateTimePlugin>();
        services.AddHttpClient<HttpApiPlugin>();
        services.AddSingleton<MemoryPlugin>();
        services.AddSingleton<DemoOrderStore>();
        services.AddSingleton<DemoOrdersPlugin>();
        services.AddSingleton<IToolRegistry<Microsoft.Extensions.AI.AITool>, ToolRegistry>();
        services.AddSingleton<AgentTeamFactory>();
        services.AddSingleton<IUnifiedAgent, UnifiedAgent>();
        services.AddSingleton<ISchemaExtractor, SchemaExtractor>();
        services.AddSingleton(provider =>
        {
            var configuration = provider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
            var agents = configuration.GetSection("Agents");
            var memory = configuration.GetSection("Memory");

            return new AgentRuntimeOptions
            {
                MaxIterations = PositiveOrDefault(agents["MaxIterations"], 10),
                MaxHistoryMessages = PositiveOrDefault(memory["MaxHistoryMessages"], 20)
            };
        });
        services.AddSingleton(provider =>
        {
            var configuration = provider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>();
            var section = configuration.GetSection("VectorStore");

            return new VectorStoreOptions
            {
                Provider = ValueOrDefault(section["Provider"], "Qdrant"),
                Endpoint = ValueOrDefault(section["Endpoint"], "http://localhost:6333"),
                CollectionName = ValueOrDefault(section["CollectionName"], "documents")
            };
        });
        services.AddSingleton<IVectorStore>(provider =>
        {
            var options = provider.GetRequiredService<VectorStoreOptions>();

            return options.Provider.Trim().ToUpperInvariant() switch
            {
                "QDRANT" => new QdrantVectorStore(options),
                "INMEMORY" or "IN_MEMORY" or "IN MEMORY" => new InMemoryVectorStore(),
                _ => throw new InvalidOperationException(
                    $"Vector store provider '{options.Provider}' is not supported. Use Qdrant or InMemory.")
            };
        });

        return services;
    }

    private static string ValueOrDefault(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static int PositiveOrDefault(string? value, int fallback) =>
        int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
}
