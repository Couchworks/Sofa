# A session's events are its Run's Transcript and its end, and outlive a restart

On a Worker, Execution reads a Run's Transcript and end from its container's output (ADR 0037), and a Run whose container Execution no longer sees after a restart ends as *lost*. A Managed Agents session keeps its events at Anthropic and goes on whether Sofa watches or not (`docs/research/managed-agents.md`, C7).

So Execution opens each session's event stream (`/events/stream`, server-sent events) when it creates it, and reads from it:

- **The Transcript**: `agent.message`, `agent.tool_use` and `agent.tool_result`, the custom tool calls and their answers (ADR 0104) and the status events go to Records, which converts them into the same entries as Claude Code's and Codex's, scrubbed on the way (ADR 0043); thinking is left out.
- **The end**: `finish` ends the Run as on a Worker, and Execution then interrupts the session if it still runs. A session that goes `idle` with `end_turn` without having called `finish` ends its Run *failed*, *it stopped without finishing*, retried like any failed Run; `session.error` or `session.status_terminated` ends it *failed* with the error's text.
- **Stop**: a User's Stop sends `user.interrupt` and ends the Run *stopped*.
- **A restart**: when Execution starts, it lists the events of each running Run's session after the last one it kept, then opens its stream again, so the Run goes on. A Run is *lost* only when its session is gone, or no event has come for 30 minutes.

Once a Run has ended and its Transcript and usage are kept, Execution deletes its session (ADR 0103).

## Considered Options

- **Webhooks**: no stream held per Run, but they carry only a type and an id, so the events are read anyway, and they need a public endpoint.
- **Polling the events list**: no long connection, but every Run's Transcript late by the polling interval, against a limit of 1,200 reads a minute.
- **A restart losing the Run**, as on a Worker: the same rule everywhere, but a session that would have finished paid for and thrown away.

## Consequences

- Execution holds one stream per running session; a dropped stream is reopened by the same list-then-stream as a restart, with events already kept dropped by id.
- `requires_action` never comes, as every tool is `always_allow` (ADR 0105) and custom tools are answered as they come.
- A Run its session finished during a restart is ended from the listed events, with its figures.
