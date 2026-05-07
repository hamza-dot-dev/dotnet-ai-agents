using System.Reflection;
using Microsoft.Extensions.AI;
using NetAgents.Core.Interfaces;

namespace NetAgents.Infrastructure.AI.Plugins;

/// <summary>
/// Resolves Agent Framework tools by stable configuration names.
/// </summary>
public sealed class ToolRegistry : IToolRegistry<AITool>
{
    private readonly IReadOnlyDictionary<string, Func<AITool>> _factories;

    /// <summary>
    /// Creates the registry from plugin instances owned by dependency injection.
    /// </summary>
    public ToolRegistry(
        DocumentSearchPlugin documentSearchPlugin,
        DateTimePlugin dateTimePlugin,
        HttpApiPlugin httpApiPlugin,
        MemoryPlugin memoryPlugin,
        DemoOrdersPlugin demoOrdersPlugin)
    {
        _factories = new Dictionary<string, Func<AITool>>(StringComparer.OrdinalIgnoreCase)
        {
            ["document-search"] = () => CreateTool(documentSearchPlugin, nameof(DocumentSearchPlugin.SearchDocumentsAsync), "search_documents"),
            ["date-time"] = () => CreateTool(dateTimePlugin, nameof(DateTimePlugin.GetCurrentTime), "get_current_time"),
            ["http-api"] = () => CreateTool(httpApiPlugin, nameof(HttpApiPlugin.CallHttpApiAsync), "call_http_api"),
            ["memory-recall"] = () => CreateTool(memoryPlugin, nameof(MemoryPlugin.RecallAsync), "memory_recall"),
            ["memory-remember"] = () => CreateTool(memoryPlugin, nameof(MemoryPlugin.RememberAsync), "memory_remember"),
            ["order-get"] = () => CreateTool(demoOrdersPlugin, nameof(DemoOrdersPlugin.GetOrderAsync), "order_get"),
            ["order-update-shipping"] = () => CreateTool(demoOrdersPlugin, nameof(DemoOrdersPlugin.UpdateShippingTierAsync), "order_update_shipping")
        };
    }

    /// <inheritdoc />
    public IReadOnlyCollection<string> Names => _factories.Keys.ToArray();

    /// <inheritdoc />
    public AITool Get(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // Missing plugin names fail fast because silently skipping tools changes the
        // model's available actions and makes agent behavior difficult to diagnose.
        // See: /docs/concepts/04-tools-and-plugins.md#plugin-selection
        if (!_factories.TryGetValue(name, out var factory))
        {
            throw new InvalidOperationException(
                $"Plugin '{name}' is not registered. Available tools: {string.Join(", ", Names)}.");
        }

        return factory();
    }

    private static AITool CreateTool(object target, string methodName, string toolName)
    {
        var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public)
            ?? throw new InvalidOperationException($"Tool method '{methodName}' was not found.");

        return AIFunctionFactory.Create(
            method,
            target,
            name: toolName,
            description: null,
            serializerOptions: null);
    }
}
