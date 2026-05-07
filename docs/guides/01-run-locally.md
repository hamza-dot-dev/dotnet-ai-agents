# Run Locally

## Prerequisites

- Docker Desktop or a Docker-compatible runtime

No .NET SDK required.

## Start

```bash
docker compose up -d
```

This starts three containers:

| Container | What it does | Port |
|---|---|---|
| `net-agents-ollama` | Local LLM inference | `11434` |
| `net-agents-qdrant` | Vector store | `6333` / `6334` |
| `net-agents-api` | The REST API | `8080` |

On first run, Ollama pulls `llama3.1:8b` and `nomic-embed-text`, allow a few minutes. Model weights persist in the `ollama-data` volume across restarts. The API waits for both dependencies to be healthy before starting.

## Send a Request

Docker:
```bash
curl -X POST http://localhost:8080/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"local-1","message":"What time is it in UTC?"}'
```

SDK workflow (`dotnet run`): use port `5000` instead of `8080`.

Swagger UI: `http://localhost:8080/swagger` (Docker) or `http://localhost:5000/swagger` (SDK)

Expected response shape:

```json
{
  "reply": "The current time in UTC is 14:32:07.",
  "sessionId": "local-1"
}
```

`sessionId` identifies the conversation. Use the same value across calls to maintain context; use a new value to start a fresh session. Pick any string — a UUID, a user ID, or a readable label like `"demo-1"`.

## All Endpoints

| Method | Route | Body fields |
|---|---|---|
| POST | `/api/chat` | `sessionId`, `message` |
| POST | `/api/extraction/structured` | `sessionId`, `message`, `jsonSchema` |
| POST | `/api/knowledge/ingest` | `documentId`, `source`, `content`, `metadata` |
| POST | `/api/knowledge/ingest/file` | `filePath`, `documentId` (optional) |
| POST | `/api/knowledge/search` | `queryEmbedding`, `limit` |

→ [`ChatController.cs`](../../src/NetAgents.Api/Controllers/ChatController.cs)

## Developing Locally (SDK workflow)

If you have the .NET SDK installed and want faster iteration without rebuilding the Docker image on every change:

```bash
docker compose up -d ollama qdrant
dotnet run --project src/NetAgents.Api/NetAgents.Api.csproj
```

`appsettings.Development.json` overrides the service endpoints to `localhost` automatically when running with `dotnet run`, no config changes needed. The API is available at `http://localhost:5000`.

→ [`appsettings.Development.json`](../../src/NetAgents.Api/appsettings.Development.json)

## Troubleshooting

**The first request times out or returns an error about the model.**
Ollama is still pulling `llama3.1:8b` or `nomic-embed-text`. Check progress with `docker logs net-agents-ollama`. Both models must finish downloading before the API can respond. Allow 2–10 minutes depending on your connection.

**Port 8080 (or 5000) is already in use.**
Another process is bound to the port. Find it with `lsof -i :8080` on macOS/Linux or `netstat -ano | findstr 8080` on Windows, then stop it or change the port in `docker-compose.yml` / `Properties/launchSettings.json`.

**`/api/knowledge/ingest/file` returns 404 "File not found".**
The path resolves relative to the application working directory. When running in Docker, the file must exist inside the container — mount it as a volume:
```yaml
volumes:
  - ./docs:/app/docs
```
Then pass `"filePath": "docs/demo/shipping-policy.md"`.

**Agent replies with "I don't have access to that information" even after ingestion.**
The embedding model generates the vectors that power search. Confirm it is running: `docker logs net-agents-ollama`. Re-ingest the document after the model is ready.
