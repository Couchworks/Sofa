# Managed Agents is where an Anthropic API key Runner runs, and Execution pushes each Run as a session

Every Run so far runs on a Worker Sofa hosts on the box. Anthropic's Managed Agents runs Anthropic's own agent in a sandbox of Anthropic's, started through its sessions API (`docs/research/managed-agents.md`). It needs a Claude Console API key: no subscription or claude.ai sign-in reaches it, and Claude Code's terms ask products built on Anthropic's agents to use API keys (ADR 0009), so the first Runs off the box are on an API key.

So an Anthropic API key Runner, personal or team, says where its Runs run: **on a Worker**, as before, or **on Managed Agents**. It is not another vendor: it runs Claude models through Anthropic's Level mapping (ADR 0097), keeps its own limit on Runs at once and its own budget, and its key stays sealed in Connections, opened by Execution only to call Anthropic's API. Execution pushes to it through an adapter, as ADR 0007 kept for outside agent services:

- **An agent per Runner and Sandbox.** Execution creates a Managed Agents agent the first time a Runner needs one for a Sandbox, holding that Sandbox's toolset and Sofa's tools (ADRs 0104, 0105), and keeps its id; one deleted in the Console is created again when the API says it is gone.
- **An environment per Runner and network shape**: GitHub alone, or GitHub and the package registries (ADR 0105), created and kept the same way.
- **A session per Run.** Each session names its agent with `agent_with_overrides`, setting the model from the mapping and the system prompt, the Agent's instructions and Sofa's Sandbox rules, so no agent version is made per Run. Its Repositories are mounted as `github_repository` resources at the Run's branch or base, and the Brief is its `initial_events` message, so it starts running at once.
- **The session deleted when the Run ends**, once its Transcript is in Records and its usage read (ADRs 0106, 0107), which removes its events and sandbox from Anthropic. Records stays the Working Record.

Every call sends the beta header `anthropic-beta: managed-agents-2026-04-01`, kept in Execution's configuration.

## Considered Options

- **A vendor of its own**, beside Anthropic and OpenAI: its own row in the mapping and place in a Project's vendor order, but it runs the same models on the same kind of key; what differs is where a Run runs, not whose agent it is.
- **A fresh agent and environment per Run**: nothing kept that can go stale, but three create calls per Run against a limit of 300 a minute, and an agent version per Run in the Console.
- **Archiving sessions** instead of deleting them: a second copy of every Transcript at Anthropic, a session per Run piling up in the Console, and sandboxes kept for 30 days.
- **Self-hosted sandboxes**, Managed Agents' agent with its tools run on a worker of Sofa's: no Runs leave the box, which is the point, and they take no `github_repository` resource.
- **Claude Code on the web** for a subscription off the box: still parked (ADR 0057); a subscription's Runs leave the box on a User's own machine (milestone 6d).

## Consequences

- Managed Agents is a beta: its header, events and fields may change, and the adapter is where they are followed.
- A Runner on Managed Agents needs no Worker, image, relay or volume; Execution reaches `api.anthropic.com` from the box itself.
- Anthropic documents no limit on sessions at once and no longest session; a Runner's own limit on Runs at once is what keeps them in hand.
- ADR 0008 holds: Managed Agents is Anthropic's own agent, though not the Claude Code binary, so its Transcript, tools and figures are read in its own shapes.
