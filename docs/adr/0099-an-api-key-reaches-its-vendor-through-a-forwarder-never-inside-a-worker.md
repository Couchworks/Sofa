# An API key reaches its vendor through a forwarder, never inside a Worker

Execution opens a Runner's API key through Connections when it starts a Run and puts it in the container's environment (ADR 0037), where Claude Code's rules keep the agent's tools from reading it (ADR 0046). A Codex Run keeps no such rules (ADR 0098): any command it runs can read `/proc`, and so the key.

So for an OpenAI API key Runner, the key never enters the Worker. Execution starts a **forwarder** for the Run beside it, a container of the relay's image (nginx) on the Worker network and an ordinary one, holding the Runner's key and a secret of the Run's own. Codex talks to it as a custom provider (`[model_providers.sofa]`, `base_url` the forwarder, `env_key` naming the variable that holds the Run's secret, `wire_api = "responses"`), which sends that secret as `Authorization: Bearer` (`docs/research/other-vendors-agents.md`, 1.11). The forwarder refuses any other bearer, puts `Bearer <key>` in its place and passes the request on to `api.openai.com` over TLS; it does nothing else. It is removed with the Run's container. The relay doesn't allow `api.openai.com` to a Worker at all.

The custom provider costs Codex its WebSocket transport: it speaks plain HTTP, and the forwarder passes `/responses`, `/responses/compact` (with `capabilities.remote_compaction = "v2"`) and `/models`.

A ChatGPT sign-in can't be forwarded this way: Codex refreshes it itself inside the container, against `auth.openai.com`, and writes it back to its volume. A subscription Run keeps it in its container, readable, as an accepted risk of its User's own Runner (ADR 0098).

## Considered Options

- **The key in the container's environment**, as for Claude Code: nothing to build, but Codex's commands would read it, and with it spend the Runner's key from anywhere until it is revoked.
- **The Agent Gateway forwarding to the vendor**: no container per Run, but a gateway that holds credentials and decides which key goes with which Run, against ADR 0072, and every Run's model traffic through one service.
- **A forwarder per Runner**, shared by its Runs: fewer containers, but the key held for as long as Sofa runs, and the forwarder needing every Run's secret to tell them apart.

## Consequences

- An API key Run starts two containers and holds a secret of its own beside its Run token; Execution's lost and stopped Runs remove both.
- Claude Code may move onto a forwarder later through `ANTHROPIC_BASE_URL`, closing for API keys the Known gap that Implement's scripts can read its credentials.
- Transcripts are still scrubbed of OpenAI's key patterns (ADR 0043), for a key a Run meets some other way.
