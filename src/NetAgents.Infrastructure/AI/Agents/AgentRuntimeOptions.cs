namespace NetAgents.Infrastructure.AI.Agents;

/// <summary>
/// Infrastructure-owned copy of the appsettings Agents and Memory sections used by runtime services.
/// </summary>
public sealed class AgentRuntimeOptions
{
    /// <summary>
    /// Maximum number of turns an agent loop may take before stopping.
    /// </summary>
    public int MaxIterations { get; init; } = 10;

    /// <summary>
    /// Maximum number of stored messages sent back to the model as context.
    /// </summary>
    public int MaxHistoryMessages { get; init; } = 20;
}
