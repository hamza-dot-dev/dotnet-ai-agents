# Memory Types

The starter uses two memory shapes: conversation history and vector memory. Conversation history preserves chat context by session. Vector memory stores embedded document chunks for retrieval.

## Memory Concept

![Memory concept](./images/memory-concept.svg)


## Memory Sequence Flow

![Memory sequence flow](./images/memory-sequence.svg)


## Conversation History

`AgentMessage` is the durable message model. `ISessionMemoryStore` stores and retrieves ordered messages by session ID.


→ Implementation: [`AgentMessage.cs#L1`](../../src/NetAgents.Core/Models/AgentMessage.cs#L1)
→ Implementation: [`ISessionMemoryStore.cs#L12`](../../src/NetAgents.Core/Interfaces/ISessionMemoryStore.cs#L12)
→ Implementation: [`SessionMemoryStore.cs#L10`](../../src/NetAgents.Infrastructure/AI/Memory/SessionMemoryStore.cs#L10)

## Session Isolation

Every agent call carries a session ID. Infrastructure creates fresh provider clients per request so plugin state and conversation context do not leak between sessions.


→ Implementation: [`Chat.cs`](../../src/NetAgents.Application/UseCases/Chat/Chat.cs)
→ Implementation: [`AgentRuntimeFactory.cs#L43`](../../src/NetAgents.Infrastructure/AI/Providers/AgentRuntimeFactory.cs#L43)
→ Implementation: [`UnifiedAgent.cs`](../../src/NetAgents.Infrastructure/AI/Agents/UnifiedAgent.cs)

## Idempotent History

Message IDs are idempotency keys. Retried appends do not duplicate context and change the next model prompt.


→ Implementation: [`ISessionMemoryStore.cs#L21`](../../src/NetAgents.Core/Interfaces/ISessionMemoryStore.cs#L21)
→ Implementation: [`SessionMemoryStore.cs#L15`](../../src/NetAgents.Infrastructure/AI/Memory/SessionMemoryStore.cs#L15)

## Bounded History

History reads are bounded to keep old context from silently exhausting model token limits.


→ Implementation: [`ISessionMemoryStore.cs#L32`](../../src/NetAgents.Core/Interfaces/ISessionMemoryStore.cs#L32)
→ Implementation: [`SessionMemoryStore.cs#L42`](../../src/NetAgents.Infrastructure/AI/Memory/SessionMemoryStore.cs#L42)

## Forgetting History

Deleting a session is in the Core contract because privacy and test isolation are not infrastructure details.


→ Implementation: [`ISessionMemoryStore.cs#L45`](../../src/NetAgents.Core/Interfaces/ISessionMemoryStore.cs#L45)

## Time And Ordering

UTC timestamps are used across messages and time tools so ordering remains deterministic across hosts.


→ Implementation: [`AgentMessage.cs#L1`](../../src/NetAgents.Core/Models/AgentMessage.cs#L1)
→ Implementation: [`DateTimePlugin.cs#L17`](../../src/NetAgents.Infrastructure/AI/Plugins/DateTimePlugin.cs#L17)
