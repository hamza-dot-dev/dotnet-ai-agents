# RAG Explained

Retrieval-augmented generation (RAG) is how the agent answers questions about your documents without hallucinating. Instead of relying on what the model was trained on, the agent fetches relevant passages from your ingested content and uses those as the factual basis for its answer.

## Why not just put the whole document in the prompt?

Language models have a context limit. A large policy document, a product catalogue, or a knowledge base with hundreds of pages cannot fit in a single request. Even when it does fit, stuffing everything into the prompt is slow and expensive. RAG solves this by storing documents outside the model and retrieving only the relevant parts at query time.

## What an embedding is

An embedding is a list of numbers that represents the meaning of a piece of text. Two sentences that express the same idea in different words will produce similar numbers. Two sentences about unrelated topics will produce numbers that are far apart.

For example:
- "Refunds are accepted within 30 days" and "You can return items for up to a month" produce similar embeddings.
- "Refunds are accepted within 30 days" and "The server uses port 8080" produce very different embeddings.

The embedding model (Ollama's `nomic-embed-text`, or OpenAI's `text-embedding-3-small`) converts text into these number arrays. The size of the array is fixed per model: `nomic-embed-text` produces 768 numbers per chunk, `text-embedding-3-small` produces 1536.

## What Qdrant does

Qdrant is a vector database. A regular database stores rows and finds matches by comparing exact values or text patterns. Qdrant stores embedding vectors and finds matches by comparing the direction of those vectors, a technique called cosine similarity. This is what makes semantic search possible: finding text that means the same thing, not just text that shares the same words.

Qdrant stores each document chunk as a "point" containing:
- The embedding vector (the numbers)
- A payload with the chunk text, source file name, document ID, chunk index, and any metadata you supplied

When the agent calls `document-search`, the plugin generates an embedding for the query, sends it to Qdrant, and receives the closest matching chunks ranked by similarity score.

## The ingestion pipeline

```
Your document (plain text)
        |
  [Chunking]
  Splits into overlapping passages (~500 chars each, configurable)
        |
  [Embedding]
  Each chunk is sent to the embedding model, which returns a vector
        |
  [Upsert]
  Each chunk + vector is stored in Qdrant under a stable chunk ID
```

Chunk IDs are deterministic: the same source file at the same position always produces the same ID. Re-ingesting a document overwrites existing chunks rather than duplicating them.

→ Reference: [`KnowledgeIngester.cs`](../../src/NetAgents.Infrastructure/AI/Memory/KnowledgeIngester.cs)

## The retrieval pipeline

```
Agent receives user message
        |
  [Embedding]
  The user's query is converted to a vector using the same embedding model
        |
  [Search]
  Qdrant returns the N closest chunks by cosine similarity
        |
  [Context injection]
  The agent receives the ranked chunks as tool output and uses them to answer
```

The model does not search Qdrant directly. It calls the `document-search` tool, which handles the embedding and retrieval. The model sees only the returned text passages.

→ Reference: [`DocumentSearchPlugin.cs`](../../src/NetAgents.Infrastructure/AI/Plugins/DocumentSearchPlugin.cs)

## Inspecting what is stored

Qdrant exposes a web dashboard at `http://localhost:6333/dashboard` when running locally. You can browse the `documents` collection, inspect individual points, and verify exactly what the agent has access to before testing.

## The IVectorStore contract

The codebase never calls Qdrant directly from Application or Core. Everything goes through `IVectorStore`, which defines three operations:

- `UpsertAsync`: store or overwrite a chunk with its embedding
- `SearchAsync`: find the closest chunks to a query vector
- `DeleteByDocumentIdAsync`: remove all chunks belonging to a document

This means Qdrant can be replaced with any other vector database (Pinecone, Weaviate, pgvector, Azure AI Search) by implementing those three methods. The agent, the ingestion pipeline, and the search plugin do not change.

→ Reference: [`IVectorStore.cs`](../../src/NetAgents.Core/Interfaces/IVectorStore.cs)
→ Reference: [`QdrantVectorStore.cs`](../../src/NetAgents.Infrastructure/VectorStore/QdrantVectorStore.cs)
→ Reference: [`InMemoryVectorStore.cs`](../../src/NetAgents.Infrastructure/VectorStore/InMemoryVectorStore.cs)

## Embedding model consistency

The embedding model must be the same at ingest time and at search time. If you ingest documents with `nomic-embed-text` and then switch to `text-embedding-3-small`, the stored vectors will not match the query vectors and search will return poor or meaningless results. If you change the embedding model, re-ingest all documents.
