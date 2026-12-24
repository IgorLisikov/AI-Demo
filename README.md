# Contents

- **OpenAI**: Basic LLM calls using `ChatClient` (Chat Completions API) and `ResponsesClient` (Responses API).
- **Microsoft.AI**: Simple LLM calls using `IChatClient`; tool calling; manual conversation history management using a list of `ChatMessage` objects.
- **Semantic-Kernel**: Non-agent LLM calls using `Kernel`; prompt functions; plugins; conversation history using `ChatHistory`.
- **Semantic-Kernel-Agents**: Simple agent calls; tools (plugins); session-like behavior using `AgentThread`.
- **MAF**: Simple agent calls using `AIAgent`; tools; session management using `AgentSession`; workflows with executors; Agent Harness.

# Setup

The examples use **OpenRouter**, which offers free models (e.g., `meta/muse-ember-1.1:free`).

1. Populate the API key and model in `.env.example`.
2. Rename `.env.example` to `.env`.

**Note:** `.env` is excluded from version control via `.gitignore`.
