# Use Case: Business Process Execution

Your .NET application already has the APIs, the data, and the business rules. What it doesn't have is a way for users to drive multi-step operations through plain language. That's what this repo adds.

## The pattern

1. The user describes what they want, in a message rather than a form.
2. The agent searches your ingested policy and rules documents to understand what's allowed and how.
3. The agent calls your existing .NET endpoints via the http-api tool to read state and execute operations.
4. The user gets a result: action taken, not just an answer.

## Examples

**"Process all overdue invoices from last month and notify the customers."**
The agent retrieves the billing policy, calls your invoicing API to get the list, calls your email API to send the reminders, and returns a summary of what was actioned.

**"Check if order #4821 qualifies for expedited shipping and upgrade it if so."**
The agent checks the shipping policy, calls your order API to read the order, and calls the update endpoint to apply the upgrade, or explains why it doesn't qualify.

**"A customer is requesting a refund outside the 30-day window. Should we approve?"**
The agent reviews the refund policy, the customer's order history, and the exception handling guidelines, then returns a recommendation with reasoning.

## What you provide

- **Documents:** your existing policies, rules, and process guides ingested via `POST /api/knowledge/ingest` or `POST /api/knowledge/ingest/file`.
- **APIs:** your existing .NET endpoints, called by the agent via the http-api tool.

## What the repo provides

- A single `/api/chat` endpoint — send any request and the agent decides whether to answer directly, search documents, call APIs, or chain multiple operations.
- Provider-agnostic: swap between Ollama (on-prem), OpenAI, or Azure OpenAI via configuration with no code changes.
- Hallucination guards: the agent must check `"success"` in every API response, must read state before writing, and must not report an operation as done without explicit confirmation from the API.

## Where this fits in your codebase

The agent endpoint lives alongside your existing controllers. Your policies are your own documents. Your operations are your own APIs. The repo is the orchestration layer between the two.

→ [Run locally](guides/01-run-locally.md) · [Ingest documents](guides/02-ingest-your-docs.md) · [Add a tool](guides/03-add-a-tool.md) · [Multi-agent patterns](guides/06-multi-agent.md)
