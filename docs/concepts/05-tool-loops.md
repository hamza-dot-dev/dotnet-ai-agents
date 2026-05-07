# Tool Calling And Loops

Agent loops let the model decide when to call tools and when to answer. Production systems need explicit limits so that a useful abstraction does not become an unbounded runtime.

## How A Tool Loop Works

The model receives the user message and a list of available tools. If it decides a tool call is needed, the framework invokes the function, appends the result, and calls the model again. This repeats until the model produces a plain text response or `MaxIterations` is reached.

## Sequence Flow

![Tool calling sequence flow](./images/planning-sequence.svg)


## Infinite Loop Prevention

The agent enforces a maximum iteration count from configuration. This protects the service from repeated tool calls that never reach a final answer.


→ Implementation: [`AgentRuntimeOptions.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentRuntimeOptions.cs)
→ Implementation: [`AgentTeamFactory.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs)

## Automatic Tool Calling

`FunctionInvokingChatClient` wraps the raw `IChatClient` returned by the provider. When the model returns a tool call the decorator invokes the matching `AIFunction`, appends the result as a `Tool` role message, and calls the model again, repeating until the model responds with no tool calls or `MaxIterations` is reached. This loop is invisible to callers: they call `GetResponseAsync` once and receive the final text.

`MaximumIterationsPerRequest` is set from `AgentRuntimeOptions.MaxIterations` at construction time.


→ Implementation: [`AgentTeamFactory.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs)

