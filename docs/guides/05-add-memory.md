# Add Memory

## Conversation Memory

The default `SessionMemoryStore` holds messages in a `ConcurrentDictionary` — it is fast but loses all history on restart. Replace it with any durable store by implementing `ISessionMemoryStore`.

### The interface

```csharp
public interface ISessionMemoryStore
{
    ValueTask AppendAsync(string sessionId, ChatMessage message, CancellationToken cancellationToken);
    ValueTask<IReadOnlyList<ChatMessage>> GetRecentAsync(string sessionId, int limit, CancellationToken cancellationToken);
}
```

`AppendAsync` is called once per message (user and assistant). `GetRecentAsync` returns the last `limit` messages in chronological order. The `limit` value comes from `AgentRuntimeOptions.MaxContextMessages`.

### Minimal Redis example

```csharp
using Microsoft.Extensions.AI;
using NetAgents.Core.Interfaces;
using StackExchange.Redis;
using System.Text.Json;

public sealed class RedisSessionMemoryStore(IConnectionMultiplexer redis) : ISessionMemoryStore
{
    public async ValueTask AppendAsync(string sessionId, ChatMessage message, CancellationToken cancellationToken)
    {
        var db = redis.GetDatabase();
        await db.ListRightPushAsync(sessionId, JsonSerializer.Serialize(message));
    }

    public async ValueTask<IReadOnlyList<ChatMessage>> GetRecentAsync(string sessionId, int limit, CancellationToken cancellationToken)
    {
        var db = redis.GetDatabase();
        var entries = await db.ListRangeAsync(sessionId, -limit, -1);
        return entries.Select(e => JsonSerializer.Deserialize<ChatMessage>((string)e)!).ToList();
    }
}
```

Register it in `src/NetAgents.Infrastructure/Extensions/ServiceCollectionExtensions.cs`, replacing the existing registration:

```csharp
services.AddSingleton<ISessionMemoryStore, RedisSessionMemoryStore>();
```

---

→ Reference: [`ISessionMemoryStore.cs`](../../src/NetAgents.Core/Interfaces/ISessionMemoryStore.cs)
→ Reference: [`SessionMemoryStore.cs`](../../src/NetAgents.Infrastructure/AI/Memory/SessionMemoryStore.cs)
→ Reference: [`ServiceCollectionExtensions.cs`](../../src/NetAgents.Infrastructure/Extensions/ServiceCollectionExtensions.cs)

## Vector Memory

Replace `IVectorStore` when you want a vector database other than Qdrant. The interface requires three operations: `UpsertAsync`, `SearchAsync`, and `DeleteByDocumentIdAsync`. Keep `InMemoryVectorStore` for tests that should not require Docker.

### Register a different store

Replace the Qdrant registration in `ServiceCollectionExtensions.cs`:

```csharp
// swap this:
services.AddSingleton<IVectorStore, QdrantVectorStore>();

// for your own implementation:
services.AddSingleton<IVectorStore, MyCustomVectorStore>();
```

---

→ Reference: [`IVectorStore.cs`](../../src/NetAgents.Core/Interfaces/IVectorStore.cs)
→ Reference: [`QdrantVectorStore.cs`](../../src/NetAgents.Infrastructure/VectorStore/QdrantVectorStore.cs)
→ Reference: [`InMemoryVectorStore.cs`](../../src/NetAgents.Infrastructure/VectorStore/InMemoryVectorStore.cs)
