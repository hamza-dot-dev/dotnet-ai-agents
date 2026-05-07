namespace NetAgents.Infrastructure.AI.Providers;

internal interface IAgentProvider
{
    AgentRuntime CreateClients(AIOptions options);
}
