using NetAgents.Core.Models;

namespace NetAgents.Core.Interfaces;

/// <summary>
/// Creates provider-specific runtime objects from provider-neutral agent configuration.
/// The generic result keeps Core free of agent framework and cloud SDK dependencies while still allowing Infrastructure to return its native runtime type.
/// </summary>
/// <typeparam name="TProvider">Provider runtime type owned by the infrastructure layer.</typeparam>
public interface IAgentRuntimeFactory<TRuntime>
{
    /// <summary>
    /// Creates a runtime for the supplied agent configuration.
    /// Swapping providers must be driven by configuration values, not by changing calling code.
    /// </summary>
    /// <remarks>
    /// See: /docs/guides/04-swap-providers.md#configuration-only-switching
    /// </remarks>
    ValueTask<TRuntime> CreateAsync(
        AgentConfig config,
        CancellationToken cancellationToken = default);
}
