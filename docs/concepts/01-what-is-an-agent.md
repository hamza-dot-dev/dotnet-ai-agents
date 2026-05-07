# What Is An Agent

An agent is a model-backed service that receives user messages, may call tools, and returns assistant messages through a stable contract. In this repo the API and Application layers never depend on Microsoft Agent Framework directly. They depend on Core interfaces so the runtime can be replaced without changing callers.

## Conceptual Agent

![Agent concept](./images/agent-concept.svg)


## Agent Contract

`IUnifiedAgent` is the primary boundary for this repo. It accepts a session ID and user message, then runs a tool-equipped agent and returns the final assistant message. The agent has access to document search, HTTP API calls, date-time, and memory — the model decides which tools to call based on the request.


→ Implementation: [`IUnifiedAgent.cs`](../../src/NetAgents.Core/Interfaces/IUnifiedAgent.cs)
→ Implementation: [`UnifiedAgent.cs`](../../src/NetAgents.Infrastructure/AI/Agents/UnifiedAgent.cs)
→ Implementation: [`Chat.cs`](../../src/NetAgents.Application/UseCases/Chat/Chat.cs)

## Agent Request Flow

![Agent Request Flow](./images/agent-request-flow.svg)


## Messages And Roles

Roles are intentionally small: system, user, assistant, and tool. Keeping that vocabulary in Core avoids provider-specific role types leaking into Application or API.


→ Implementation: [`AgentMessage.cs#L1`](../../src/NetAgents.Core/Models/AgentMessage.cs#L1)
→ Implementation: [`AgentMessage.cs#L29`](../../src/NetAgents.Core/Models/AgentMessage.cs#L29)
→ Implementation: [`AgentResponse.cs#L12`](../../src/NetAgents.Application/Common/AgentResponse.cs#L12)

## HTTP Boundary

Controllers only translate HTTP bodies into Application commands. No controller decides provider, memory, plugin, or agent behavior.


→ Implementation: [`ChatController.cs`](../../src/NetAgents.Api/Controllers/ChatController.cs)

## Request Flow: From HTTP To Agent Execution

1. **API**: `POST /api/chat` sends `{"sessionId":"...", "message":"..."}`
2. **Controller**: `ChatController` creates `ChatCommand` and dispatches to handler
3. **Application**: `ChatHandler` calls `IUnifiedAgent.RunAsync()`
4. **Infrastructure**: `UnifiedAgent` calls `AgentTeamFactory.CreateSingleClientAsync()`
5. **Factory**: Creates a `FunctionInvokingChatClient` with all five tools attached
6. **Registry**: `ToolRegistry` resolves tool names to concrete plugin methods
7. **Execution**: The model receives conversation history and the new message
8. **Tools**: When the model returns a tool call, Agent Framework executes it automatically and re-prompts until no more tool calls or `MaxIterations` is reached
9. **Response**: Final assistant answer is appended to history and returned to the caller

This separation means:
- API never knows about agents, tools, or providers
- Application only knows `IUnifiedAgent`, not `UnifiedAgent`
- Infrastructure can swap providers or agent strategies without changing callers
