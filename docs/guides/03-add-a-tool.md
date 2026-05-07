# Add A Tool

Tools live in Infrastructure because they are runtime integrations. Core only sees stable names through `IToolRegistry`.

## Steps

### 1. Create the plugin class

Add a file in `src/NetAgents.Infrastructure/AI/Plugins`:

```csharp
using System.ComponentModel;

public sealed class OrderStatusPlugin
{
    [Description("Gets the current status of an order. Use this when the user asks where an order is or whether it has shipped.")]
    public string GetStatus(
        [Description("The order identifier from the user's request.")] string orderId)
    {
        // replace with your real data source
        return """{"status":"processing"}""";
    }
}
```

`sealed` because plugin classes are standalone implementations, not base classes. If you need a variation, write a new class. `[Description]` is what the model sees when deciding which tool to call. Write it for the model, not for a human reader.

### 2. Register the plugin in Infrastructure DI

In `src/NetAgents.Infrastructure/Extensions/ServiceCollectionExtensions.cs`, add a singleton registration alongside the existing plugins:

```csharp
services.AddSingleton<OrderStatusPlugin>();
```

### 3. Wire the plugin into ToolRegistry

In `src/NetAgents.Infrastructure/AI/Plugins/ToolRegistry.cs`, add a constructor parameter and a dictionary entry:

```csharp
public ToolRegistry(
    // ... existing parameters ...
    OrderStatusPlugin orderStatusPlugin)
{
    _factories = new Dictionary<string, Func<AITool>>(StringComparer.OrdinalIgnoreCase)
    {
        // ... existing entries ...
        ["order-status"] = () => CreateTool(orderStatusPlugin, nameof(OrderStatusPlugin.GetStatus), "get_order_status"),
    };
}
```

The first string (`"order-status"`) is the configuration name. The third string (`"get_order_status"`) is the function name the model sees. Use underscores, not hyphens.

### 4. Add the tool name to the agent

In `src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs`, add the name to `DefaultPlugins`:

```csharp
private static readonly string[] DefaultPlugins =
[
    "document-search", "date-time", "http-api", "memory-recall", "memory-remember",
    "order-status"
];
```

Any name not in this list is never given to the model, even if it is registered in `ToolRegistry`.

---

→ Reference: [`DocumentSearchPlugin.cs`](../../src/NetAgents.Infrastructure/AI/Plugins/DocumentSearchPlugin.cs)
→ Reference: [`ToolRegistry.cs`](../../src/NetAgents.Infrastructure/AI/Plugins/ToolRegistry.cs)
→ Reference: [`AgentTeamFactory.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs)
→ Reference: [`ServiceCollectionExtensions.cs`](../../src/NetAgents.Infrastructure/Extensions/ServiceCollectionExtensions.cs)
