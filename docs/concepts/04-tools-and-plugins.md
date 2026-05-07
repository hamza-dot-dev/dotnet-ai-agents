# Tools And Plugins

Tools are functions the model can call. This repo exposes tools through Agent Framework compatible `AITool` registrations in Infrastructure while Core only knows about a named plugin registry.

## Tools Concept

![Tools concept](./images/tools-concept.svg)


## Tools Sequence Flow

![Tools sequence flow](./images/tools-sequence.svg)


## Plugin Registry

The registry maps stable configuration names to runtime plugin instances. Agent configs reference names, not classes.


→ Implementation: [`IToolRegistry.cs#L11`](../../src/NetAgents.Core/Interfaces/IToolRegistry.cs#L11)
→ Implementation: [`ToolRegistry.cs#L9`](../../src/NetAgents.Infrastructure/AI/Plugins/ToolRegistry.cs#L9)

## Tool Names

Names such as `document-search`, `date-time`, and `http-api` are public configuration keys. Changing them is a breaking change for agent configs.


→ Implementation: [`IToolRegistry.cs#L15`](../../src/NetAgents.Core/Interfaces/IToolRegistry.cs#L15)
→ Implementation: [`ToolRegistry.cs#L23`](../../src/NetAgents.Infrastructure/AI/Plugins/ToolRegistry.cs#L23)

## Plugin Selection

Missing plugin names fail fast. Silent omission would change agent behavior without any visible error.


→ Implementation: [`IToolRegistry.cs#L24`](../../src/NetAgents.Core/Interfaces/IToolRegistry.cs#L24)
→ Implementation: [`ToolRegistry.cs#L33`](../../src/NetAgents.Infrastructure/AI/Plugins/ToolRegistry.cs#L33)

## Automatic Tool Calling

Agents enable auto function calling at the runtime boundary, so Application and API never need to know which tools are available.


→ Implementation: [`AgentTeamFactory.cs#L112`](../../src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs#L112)

## Tool Output Shape

Tool methods return compact JSON strings because the model consumes them as context. Outputs include enough structure for ranking, dates, and HTTP status without forcing a shared transport DTO into Core.


→ Implementation: [`DocumentSearchPlugin.cs#L35`](../../src/NetAgents.Infrastructure/AI/Plugins/DocumentSearchPlugin.cs#L35)
→ Implementation: [`DateTimePlugin.cs#L17`](../../src/NetAgents.Infrastructure/AI/Plugins/DateTimePlugin.cs#L17)
→ Implementation: [`HttpApiPlugin.cs#L29`](../../src/NetAgents.Infrastructure/AI/Plugins/HttpApiPlugin.cs#L29)

## Bounded Tool Output

HTTP responses are bounded before returning to the model. Unbounded tool output can waste context and hide the useful part of the answer.


→ Implementation: [`HttpApiPlugin.cs#L58`](../../src/NetAgents.Infrastructure/AI/Plugins/HttpApiPlugin.cs#L58)

## Defining a Plugin

Plugins are public classes with methods decorated with `[Description]` attributes. Each method parameter also has `[Description]` so the model understands what inputs the tool accepts.

```csharp
public sealed class DocumentSearchPlugin
{
    [Description("Searches the uploaded document knowledge base...")]
    public async Task<string> SearchDocumentsAsync(
        [Description("The natural language question to search for.")] string query,
        [Description("The maximum number of results to return.")] int limit = 5,
        CancellationToken cancellationToken = default)
    {
        // Implementation calls IVectorStore to retrieve documents
    }
}
```

Five production tools ship with this repo:
- `document-search` — queries the vector store for document chunks
- `date-time` — returns the current UTC time
- `http-api` — makes bounded HTTP calls to external endpoints
- `memory-recall` — retrieves facts stored across sessions
- `memory-remember` — stores facts for future recall

Two demo tools are also registered for the shipping policy scenario (`order-get`, `order-update-shipping`). Replace these with your own domain plugins when building on this starter.

→ Implementation: [`DocumentSearchPlugin.cs#L13`](../../src/NetAgents.Infrastructure/AI/Plugins/DocumentSearchPlugin.cs#L13)
→ Implementation: [`DateTimePlugin.cs#L9`](../../src/NetAgents.Infrastructure/AI/Plugins/DateTimePlugin.cs#L9)
→ Implementation: [`HttpApiPlugin.cs#L11`](../../src/NetAgents.Infrastructure/AI/Plugins/HttpApiPlugin.cs#L11)

## Registering a Plugin

`ToolRegistry` maps configuration names to plugin methods. When a plugin is created (via DI), the registry resolves its public tool methods and assigns them names.

Registry lookup happens when an agent is built:
```csharp
var registry = new ToolRegistry(documentSearch, dateTime, httpApi);
var tool = registry.Get("document-search"); // Returns DocumentSearchPlugin.SearchDocumentsAsync as AITool
```

Missing tool names fail fast and prevent silent agent misconfiguration.

→ Implementation: [`ToolRegistry.cs#L9`](../../src/NetAgents.Infrastructure/AI/Plugins/ToolRegistry.cs#L9)
