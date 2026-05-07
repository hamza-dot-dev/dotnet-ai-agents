# Swap Providers

Provider switching is configuration-only. The provider factory reads `AI:Provider` and builds the right Infrastructure provider.

## Configuration Only Switching


→ Implementation: [`IAgentRuntimeFactory.cs#L22`](../../src/NetAgents.Core/Interfaces/IAgentRuntimeFactory.cs#L22)
→ Implementation: [`AgentRuntimeFactory.cs#L81`](../../src/NetAgents.Infrastructure/AI/Providers/AgentRuntimeFactory.cs#L81)

## Ollama

```json
{
  "AI": {
    "Provider": "Ollama",
    "ChatModel": "llama3.1:8b",
    "EmbeddingModel": "nomic-embed-text",
    "Endpoint": "http://localhost:11434",
    "ApiKey": ""
  },
  "VectorStore": {
    "Provider": "Qdrant",
    "Endpoint": "http://localhost:6333",
    "CollectionName": "documents"
  },
  "Memory": {
    "MaxHistoryMessages": 20
  },
  "Agents": {
    "MaxIterations": 10
  },
  "Observability": {
    "Enabled": true,
    "ServiceName": "net-agents"
  }
}
```


→ Implementation: [`OllamaProvider.cs#L12`](../../src/NetAgents.Infrastructure/AI/Providers/OllamaProvider.cs#L12)

## Azure OpenAI

```json
{
  "AI": {
    "Provider": "AzureOpenAI",
    "ChatModel": "gpt-4.1-mini",
    "EmbeddingModel": "text-embedding-3-small",
    "Endpoint": "https://YOUR-RESOURCE.openai.azure.com/",
    "ApiKey": "YOUR-AZURE-OPENAI-KEY"
  },
  "VectorStore": {
    "Provider": "Qdrant",
    "Endpoint": "http://localhost:6333",
    "CollectionName": "documents"
  },
  "Memory": {
    "MaxHistoryMessages": 20
  },
  "Agents": {
    "MaxIterations": 10
  },
  "Observability": {
    "Enabled": true,
    "ServiceName": "net-agents"
  }
}
```


→ Implementation: [`AzureOpenAIProvider.cs#L12`](../../src/NetAgents.Infrastructure/AI/Providers/AzureOpenAIProvider.cs#L12)

## OpenAI

```json
{
  "AI": {
    "Provider": "OpenAI",
    "ChatModel": "gpt-4.1-mini",
    "EmbeddingModel": "text-embedding-3-small",
    "Endpoint": "",
    "ApiKey": "YOUR-OPENAI-API-KEY"
  },
  "VectorStore": {
    "Provider": "Qdrant",
    "Endpoint": "http://localhost:6333",
    "CollectionName": "documents"
  },
  "Memory": {
    "MaxHistoryMessages": 20
  },
  "Agents": {
    "MaxIterations": 10
  },
  "Observability": {
    "Enabled": true,
    "ServiceName": "net-agents"
  }
}
```


→ Implementation: [`OpenAIProvider.cs#L12`](../../src/NetAgents.Infrastructure/AI/Providers/OpenAIProvider.cs#L12)
