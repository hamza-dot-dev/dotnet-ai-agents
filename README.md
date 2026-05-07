# dotnet-ai-agents

Most AI samples for .NET show a chatbot. What teams actually need is an agent layer that connects to their existing systems: reads their policies, calls their APIs, and acts on their data.

`dotnet-ai-agents` gives you a single `/api/chat` endpoint backed by an agent with tools for document search, memory, and HTTP API calls. Send any message and the model decides how to handle it, whether that means a direct answer, a document lookup, or a chain of tool calls across multiple systems. The agent logic deploys alongside your existing controllers without replacing anything.

Provider-agnostic. Swap between Ollama (on-prem), OpenAI, and Azure OpenAI by changing configuration.

→ [What your users can do with this](docs/use-cases.md)

## Quick start

```bash
docker compose up -d
```

On first run, Ollama pulls `llama3.1:8b` and `nomic-embed-text`. Allow a few minutes for the download to complete before sending requests.

```bash
curl -X POST http://localhost:8080/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"qs-1","message":"What time is it in UTC?"}'
```

SDK workflow (`dotnet run`): use port `5000` instead of `8080`.

Swagger UI: `http://localhost:8080/swagger` (Docker) or `http://localhost:5000/swagger` (SDK)

→ [Full run guide](docs/guides/01-run-locally.md)

## Providers and performance

The default configuration uses **Ollama** running locally. This works without any API key and keeps data on your machine, but inference speed depends entirely on your hardware. On a standard laptop without a GPU, responses from `llama3.1:8b` can take 30 seconds or more per request.

If you need faster responses or are evaluating the agent behaviour rather than the infrastructure, switch to **OpenAI** or **Azure OpenAI** by creating an `appsettings.Local.json` file (already in `.gitignore`):

```json
{
  "AI": {
    "Provider": "OpenAI",
    "ChatModel": "gpt-4.1-mini",
    "EmbeddingModel": "text-embedding-3-small",
    "Endpoint": "",
    "ApiKey": "YOUR-KEY"
  }
}
```

For Azure OpenAI, set `"Provider": "AzureOpenAI"` and set `Endpoint` to your Azure endpoint URL.

Cloud providers respond in 1-3 seconds and handle multi-step tool calling more reliably on complex tasks. The code is identical regardless of provider.

→ [Swap providers guide](docs/guides/04-swap-providers.md)

## API surface

| Method | Endpoint | Purpose |
|---|---|---|
| POST | `/api/chat` | Send a message to the agent (RAG, tool calls, or both) |
| POST | `/api/extraction/structured` | Extract structured JSON from unstructured input |
| POST | `/api/knowledge/ingest` | Chunk, embed, and store a document |
| POST | `/api/knowledge/ingest/file` | Ingest a file by path, the API reads the content |
| POST | `/api/knowledge/search` | Semantic search against the vector store |

The examples below use port `5000` (SDK workflow). Replace with `8080` for Docker.

## Endpoints

### POST /api/chat

Sends a message to the agent. The model decides whether to answer directly, search ingested documents, call external APIs, or chain multiple tool calls.

```bash
curl -X POST http://localhost:5000/api/chat \
  -H "Content-Type: application/json" \
  -d '{
    "sessionId": "session-1",
    "message": "What is the threshold for expedited shipping upgrades?"
  }'
```

Multi-step example, agent reads policy, reads order, applies upgrade if eligible:

```bash
curl -X POST http://localhost:5000/api/chat \
  -H "Content-Type: application/json" \
  -d '{
    "sessionId": "session-1",
    "message": "Check if order 1001 qualifies for expedited shipping and upgrade it if it does."
  }'
```

`sessionId` identifies the conversation. Use the same value across calls to maintain context. Use a new value to start a fresh session.

### POST /api/extraction/structured

Forces the agent to respond with valid JSON matching the schema you supply. Works across all providers.

```bash
curl -X POST http://localhost:5000/api/extraction/structured \
  -H "Content-Type: application/json" \
  -d '{
    "sessionId": "session-1",
    "message": "John Doe, born 1990-04-12, lives in Amsterdam.",
    "jsonSchema": "{\"type\":\"object\",\"properties\":{\"name\":{\"type\":\"string\"},\"birthDate\":{\"type\":\"string\"},\"city\":{\"type\":\"string\"}},\"required\":[\"name\",\"birthDate\",\"city\"]}"
  }'
```

### POST /api/knowledge/ingest/file

Point at a plain text file and the API reads the content itself. Path resolves relative to the application working directory. Supported formats: `.txt`, `.md`, `.json`, `.csv`, `.html`. Binary formats are not supported.

```bash
curl -X POST http://localhost:5000/api/knowledge/ingest/file \
  -H "Content-Type: application/json" \
  -d '{
    "filePath": "docs/demo/shipping-policy.md"
  }'
```

`documentId` defaults to the filename without extension.

### POST /api/knowledge/ingest

Chunks, embeds, and stores a document in the vector store. Use this when the content comes from a source other than the filesystem, such as a database record or API response.

```bash
curl -X POST http://localhost:5000/api/knowledge/ingest \
  -H "Content-Type: application/json" \
  -d '{
    "documentId": "refund-policy",
    "source": "refund-policy.md",
    "content": "Refunds are accepted within 30 days of purchase. Exceptions require manager approval.",
    "metadata": {
      "department": "finance",
      "version": "2024-01"
    }
  }'
```

`documentId` is your stable identifier. Re-ingesting with the same ID overwrites the previous chunks.

### POST /api/knowledge/search

Searches the vector store with a pre-computed embedding vector. In practice, agents use this internally through the `document-search` tool.

```bash
curl -X POST http://localhost:5000/api/knowledge/search \
  -H "Content-Type: application/json" \
  -d '{
    "queryEmbedding": [0.01, -0.02, 0.04],
    "limit": 5
  }'
```

## Business process demo

The repo ships two pre-seeded demo orders and a shipping policy document. The agent accesses orders via direct in-process tools (`order-get`, `order-update-shipping`) with no HTTP loopback or port configuration needed.

**Step 1: Ingest the policy**
```bash
curl -X POST http://localhost:5000/api/knowledge/ingest/file \
  -H "Content-Type: application/json" \
  -d '{"filePath":"docs/demo/shipping-policy.md","documentId":"shipping-policy"}'
```

**Step 2: Qualifying order ($250, above the $200 threshold)**
```bash
curl -X POST http://localhost:5000/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"demo-1","message":"Check if order 1001 qualifies for expedited shipping and upgrade it if it does."}'
```

**Step 3: Non-qualifying order ($45, below the threshold)**
```bash
curl -X POST http://localhost:5000/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"demo-2","message":"Check if order 1002 qualifies for expedited shipping and upgrade it if it does."}'
```

Expected: the agent calls `document-search` then `order-get` then `order-update-shipping` for order 1001, and stops after `order-get` for order 1002 with an explanation of why it does not qualify. Logs show exactly which tools were called and in what order.

## Vector database (Qdrant)

The repo runs a [Qdrant](https://qdrant.tech) container alongside the API. Qdrant is an open source vector database, the storage layer that makes document search work.

When you ingest a document, each chunk is converted into a list of numbers called an embedding. Those numbers represent the meaning of the text, not the words themselves. Two sentences that say the same thing in different words will produce similar numbers. Qdrant stores these embeddings and, when the agent needs to search, finds the chunks whose numbers are closest to the query embedding. This is how the agent retrieves relevant passages without needing exact keyword matches.

A regular database cannot do this efficiently. Similarity search across thousands of high-dimensional vectors requires specialised indexing that Qdrant is built for.

**What is stored:** each chunk of text, its source file name, its position in the document, any metadata you supplied, and its embedding vector. All stored in the `qdrant-data` Docker volume, which persists across container restarts.

**What happens to the collection:** on first ingest, Qdrant creates a collection named `documents` (configurable in `appsettings.json` under `VectorStore.CollectionName`). Each subsequent ingest either adds new chunks or overwrites existing ones for the same `documentId`.

**Inspect it directly:** Qdrant exposes a REST API on port `6333` and a web dashboard at `http://localhost:6333/dashboard`. You can browse collections, inspect stored points, and verify what the agent has access to.

**Replacing Qdrant:** the entire vector store is behind `IVectorStore`. Swap in any other database by implementing three methods: `UpsertAsync`, `SearchAsync`, and `DeleteByDocumentIdAsync`. The rest of the codebase does not change.

→ [Add memory guide](docs/guides/05-add-memory.md)

## Architecture

```text
                    HTTP
                     |
                  NetAgents.Api
            controllers + composition root
                     |
             NetAgents.Application
              use case handlers
                     |
                  NetAgents.Core
           interfaces + domain models
                     ^
                     |
           NetAgents.Infrastructure
 providers + plugins + memory + vector store + agents
```

Swapping a provider, adding a tool, or replacing the vector store stays inside Infrastructure. Application and API depend only on Core contracts.

## Project structure

```text
dotnet-ai-agents/
  src/
    NetAgents.Core/             Contracts and domain models, zero dependencies
    NetAgents.Application/      Use case handlers, orchestrate Core interfaces
    NetAgents.Infrastructure/   Providers, agents, tools, memory, vector store
    NetAgents.Api/              Controllers and DI composition root
  tests/
    NetAgents.UnitTests/        Fast tests for Core and Application behaviour
  docs/
    concepts/                   Agent, RAG, memory, tools, tool loops, multi-agent
    guides/                     Operational how-to guides
    demo/                       Demo documents for end-to-end scenario verification
```

→ [Full documentation index](docs/README.md)

## Learning path

1. [Run locally](docs/guides/01-run-locally.md), Docker or SDK workflow, with troubleshooting
2. [Ingest documents](docs/guides/02-ingest-your-docs.md), chunk, embed, store
3. [Add a tool](docs/guides/03-add-a-tool.md), connect your own API or data source
4. [Swap providers](docs/guides/04-swap-providers.md), Ollama to OpenAI in a config change
5. [Add memory](docs/guides/05-add-memory.md), custom session or vector store
6. [Multi-agent patterns](docs/guides/06-multi-agent.md), how the unified agent handles complexity

## Contributing

Keep the dependency direction strict. Provider decisions stay in Infrastructure. Application and Core must not reference provider packages. Before changing an architectural boundary, update the relevant docs and code cross-references together.

Every concrete class in this repo is `sealed`. This is intentional: the contract lives in the interface, and the implementation is one specific thing. If you need different behaviour, implement the interface again rather than inheriting and overriding. Sealing makes that boundary explicit and prevents the class from being used as an unintended base.

## License

[MIT](LICENSE)
