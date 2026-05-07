# Multi-Agent Patterns

A single `/api/chat` endpoint backed by one capable agent with all tools. The model decides how to handle each request based on its system prompt rules and the tools available — simple questions get a direct answer, complex multi-step tasks trigger tool chains.

## Multi-Agent Concept

![Multi-agent concept](./images/multi-agent-concept.svg)


## Multi-Agent Sequence Flow

![Multi-agent sequence flow](./images/multi-agent-sequence.svg)


## Unified Agent Contract

`IUnifiedAgent` is the single entry point for all agent execution. It accepts a session ID and user message, loads bounded history, runs the tool loop, and returns the final assistant message.


→ Implementation: [`IUnifiedAgent.cs`](../../src/NetAgents.Core/Interfaces/IUnifiedAgent.cs)
→ Implementation: [`UnifiedAgent.cs`](../../src/NetAgents.Infrastructure/AI/Agents/UnifiedAgent.cs)
→ Implementation: [`Chat.cs`](../../src/NetAgents.Application/UseCases/Chat/Chat.cs)

## Tool Responsibilities

The agent has access to all five tools. The model selects which to call based on what the request needs:

| Tool | Name | Responsibility |
|------|------|----------------|
| `DocumentSearchPlugin` | `document-search` | Search ingested policies and guides for factual context |
| `HttpApiPlugin` | `http-api` | Call external HTTP endpoints to read state or execute operations |
| `DateTimePlugin` | `date-time` | Get current UTC time |
| `MemoryPlugin` (recall) | `memory-recall` | Retrieve facts stored across sessions |
| `MemoryPlugin` (remember) | `memory-remember` | Store facts for future recall |

### How Tools Are Resolved

1. `AgentTeamFactory.CreateSingleClientAsync()` requests all five tool names.
2. `ToolRegistry.Get(name)` resolves each name to a concrete `AITool`.
3. Tools are added to `ChatOptions` with `ToolMode.Auto`, so the model can invoke any of them.
4. When the model returns a tool call, `FunctionInvokingChatClient` executes it automatically and re-prompts until no more tool calls or `MaxIterations` is reached.


→ Implementation: [`AgentTeamFactory.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs)
→ Implementation: [`ToolRegistry.cs`](../../src/NetAgents.Infrastructure/AI/Plugins/ToolRegistry.cs)

## How Complexity Is Handled

The model's system prompt contains explicit rules that guide tool selection:

- **Documentation questions**: call `document-search` first; answer from what the tool returns, not general knowledge.
- **API operations**: use `http-api`; always read state before writing; check `"success"` in every response; stop and report if `success: false`.
- **Multi-step tasks**: chain tool calls in order; each result informs the next.
- **Hallucination guard**: never report an operation as done without `"success": true` in the response.

This means a question like "What is the return policy?" triggers one `document-search` call and a grounded answer. A request like "Check if order 1001 qualifies for expedited shipping and upgrade it if it does" triggers `document-search` (policy) → `http-api GET` (order) → `http-api PUT` (upgrade), all automatically.

## Agent Setup And Configuration

The agent is created at request time by `AgentTeamFactory` using configuration and the shared plugin registry. Provider, model, and endpoint come from `appsettings.json`. `MaxIterations` bounds the tool loop.

To change tool assignments or the system prompt, edit `AgentTeamFactory`.


→ Implementation: [`AgentTeamFactory.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs)
→ Implementation: [`AgentRuntimeOptions.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentRuntimeOptions.cs)
