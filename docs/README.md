# Documentation

## Guides — operational how-to

| # | Guide | What it covers |
|---|-------|---------------|
| 1 | [Run locally](guides/01-run-locally.md) | Docker and SDK workflow, troubleshooting |
| 2 | [Ingest your docs](guides/02-ingest-your-docs.md) | Chunk, embed, and store documents |
| 3 | [Add a tool](guides/03-add-a-tool.md) | Connect your own API or data source |
| 4 | [Swap providers](guides/04-swap-providers.md) | Ollama → OpenAI → Azure OpenAI via config |
| 5 | [Add memory](guides/05-add-memory.md) | Custom session store or vector database |
| 6 | [Multi-agent patterns](guides/06-multi-agent.md) | How the unified endpoint handles complexity |

## Concepts — how it works

| # | Concept | What it explains |
|---|---------|-----------------|
| 1 | [What is an agent?](concepts/01-what-is-an-agent.md) | Agent model, tool loop, decision process |
| 2 | [RAG explained](concepts/02-rag-explained.md) | Retrieval-augmented generation flow |
| 3 | [Memory types](concepts/03-memory-types.md) | Conversation history vs. vector memory |
| 4 | [Tools and plugins](concepts/04-tools-and-plugins.md) | Plugin model, tool registry, descriptions |
| 5 | [Tool calling and loops](concepts/05-tool-loops.md) | How the tool loop works, iteration limits |
| 6 | [Multi-agent patterns](concepts/06-multi-agent.md) | Patterns for routing and chaining |

## Demo

| File | Purpose |
|------|---------|
| [shipping-policy.md](demo/shipping-policy.md) | Sample document used by the business process demo — ingest this before running the multi-step scenario |

→ [Back to repo root](../README.md)
