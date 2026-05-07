# Multi-Agent

## The Unified Endpoint

All agent requests go through a single endpoint. The model decides how to handle each one:

```bash
# Docker
curl -X POST http://localhost:8080/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"my-session","message":"Your question or task here"}'

# SDK workflow (dotnet run)
curl -X POST http://localhost:5000/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"my-session","message":"Your question or task here"}'
```

Simple questions are answered directly. Requests that need documents trigger a `document-search` call. Multi-step operations chain tool calls automatically until the task is complete or `MaxIterations` is reached.

## Business Process Demo

The repo ships two pre-seeded demo orders and a shipping policy document. The agent accesses orders via direct in-process tools (`order-get`, `order-update-shipping`) — no HTTP loopback, no port configuration needed.

| Order | Total | Qualifies? |
|-------|-------|------------|
| 1001 | $250 | Yes — above $200 threshold |
| 1002 | $45 | No — below threshold |

**Step 1 — Ingest the shipping policy:**
```bash
curl -X POST http://localhost:8080/api/knowledge/ingest/file \
  -H "Content-Type: application/json" \
  -d '{"filePath":"docs/demo/shipping-policy.md","documentId":"shipping-policy"}'
```

**Step 2 — Qualifying order:**
```bash
curl -X POST http://localhost:8080/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"demo-1","message":"Check if order 1001 qualifies for expedited shipping and upgrade it if it does."}'
```
Expected: agent calls `document-search` → `order-get` → `order-update-shipping`. Response confirms the upgrade was applied.

**Step 3 — Non-qualifying order:**
```bash
curl -X POST http://localhost:8080/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"demo-2","message":"Check if order 1002 qualifies for expedited shipping and upgrade it if it does."}'
```
Expected: agent reads the policy and the order, concludes $45 is below the $200 threshold, and returns an explanation. `order-update-shipping` is never called.

**Step 4 — Missing order (error handling):**
```bash
curl -X POST http://localhost:8080/api/chat \
  -H "Content-Type: application/json" \
  -d '{"sessionId":"demo-3","message":"Check if order 9999 qualifies for expedited shipping."}'
```
Expected: agent calls `order-get`, receives `"success": false`, stops, and returns a user-friendly error — does not hallucinate order details.

## Tune Iteration Limits

The tool loop respects `Agents.MaxIterations`. Increase it for tasks that need more tool calls; decrease it to cap latency.

```json
{
  "Agents": {
    "MaxIterations": 10
  }
}
```

→ Implementation: [`AgentRuntimeOptions.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentRuntimeOptions.cs)

## Change Tools Or System Prompt

Edit `AgentTeamFactory` to change the tool list, system prompt rules, or add new constraints.

→ Implementation: [`AgentTeamFactory.cs`](../../src/NetAgents.Infrastructure/AI/Agents/AgentTeamFactory.cs)
