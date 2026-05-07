namespace NetAgents.Core.Interfaces;

/// <summary>
/// Resolves named tools without coupling agents to concrete plugin classes.
/// Implementations decide how plugin instances are created, but names must remain stable because agents reference them by configuration.
/// </summary>
/// <typeparam name="TPlugin">Runtime plugin type used by the infrastructure layer.</typeparam>
/// <remarks>
/// See: /docs/concepts/04-tools-and-plugins.md#plugin-registry
/// </remarks>
public interface IToolRegistry<out TTool>
{
    /// <summary>
    /// Lists registered plugin names for diagnostics and agent configuration validation.
    /// Names should be treated as public configuration keys once documented.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/04-tools-and-plugins.md#tool-names
    /// </remarks>
    IReadOnlyCollection<string> Names { get; }

    /// <summary>
    /// Returns a plugin by stable name.
    /// Implementations should fail clearly when a requested plugin is missing because silent omission changes agent behavior.
    /// </summary>
    /// <remarks>
    /// See: /docs/concepts/04-tools-and-plugins.md#plugin-selection
    /// </remarks>
    TTool Get(string name);
}
