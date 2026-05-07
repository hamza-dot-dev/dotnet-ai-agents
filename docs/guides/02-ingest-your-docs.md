# Ingest Your Docs

> **Supported formats:** plain text only — `.txt`, `.md`, `.json`, `.csv`, `.html`, or any other file the OS can read as UTF-8 text. Binary formats (`.pdf`, `.docx`, `.xlsx`) are not supported and will produce garbage or an error. Extract text from those formats before ingesting.

Examples use port `8080` (Docker). For SDK workflow (`dotnet run`), use port `5000`.

## Ingest From a File Path

Point the API at a plain text file and it reads the content itself:

```bash
curl -X POST http://localhost:8080/api/knowledge/ingest/file \
  -H "Content-Type: application/json" \
  -d '{
    "filePath": "docs/guides/01-run-locally.md"
  }'
```

`documentId` defaults to the filename without extension. Supply it explicitly to override:

```bash
curl -X POST http://localhost:8080/api/knowledge/ingest/file \
  -H "Content-Type: application/json" \
  -d '{
    "filePath": "docs/guides/01-run-locally.md",
    "documentId": "run-locally",
    "metadata": { "version": "1.0" }
  }'
```

The path resolves relative to the application working directory. When running with `dotnet run` that is the project root. When running in Docker the file must be mounted into the container.

## Ingest Plain Text

Use this when your content comes from a source other than the filesystem, such as a database record, API response, or user-supplied text:

```bash
curl -X POST http://localhost:8080/api/knowledge/ingest \
  -H "Content-Type: application/json" \
  -d '{
    "documentId": "refund-policy",
    "source": "refund-policy.md",
    "content": "Refunds are accepted within 30 days of purchase. Exceptions require manager approval."
  }'
```

The controller dispatches to Application, Application calls `IKnowledgeIngester`, and Infrastructure chunks, embeds, and stores the chunks.


→ Implementation: [`KnowledgeController.cs#L29`](../../src/NetAgents.Api/Controllers/KnowledgeController.cs#L29)
→ Implementation: [`IngestDocument.cs#L34`](../../src/NetAgents.Application/UseCases/Knowledge/IngestDocument.cs#L34)
→ Implementation: [`KnowledgeIngester.cs#L88`](../../src/NetAgents.Infrastructure/AI/Memory/KnowledgeIngester.cs#L88)

## Search

The search endpoint currently accepts an embedding vector. Text-to-embedding generation stays in Infrastructure plugins and ingestion to keep Application provider-neutral.


→ Implementation: [`SearchDocuments.cs#L38`](../../src/NetAgents.Application/UseCases/Knowledge/SearchDocuments.cs#L38)
→ Implementation: [`DocumentSearchPlugin.cs#L47`](../../src/NetAgents.Infrastructure/AI/Plugins/DocumentSearchPlugin.cs#L47)
