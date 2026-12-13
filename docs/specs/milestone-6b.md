# Milestone 6b: Managed Agents

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 6a. Research: `docs/research/managed-agents.md`.

## Goal

Every Run runs on a Worker Sofa hosts on the box, so a Workspace's Runs are bounded by one machine, and Local-only, settled by ADR 0057 for the first Runner off the box, has nothing to guard against.

This milestone adds Anthropic's Managed Agents as a place where an Anthropic API key Runner runs its Runs: Execution pushes each Run to Anthropic as a session through its sessions API (ADR 0007), with the Brief as its first message, Sofa's tools as custom tools Execution answers, and the Repositories mounted with a token scoped to the Sandbox. Its events become the Transcript and its end, a restart of Sofa no longer loses it, and its tokens and runtime are counted in Usage. A User orders their Runners, and a Run that has no Runner it may spend says so in the Inbox and on the issue. Local-only marks a Phase or a Request whose Runs must stay on the Workspace's own machines.

Managed Agents needs a Claude Console API key: no Pro, Max, Team or Enterprise sign-in reaches it, and Anthropic's terms keep subscriptions out of products built on its agents (research, A). Max, Ultra and Team plans' monthly API credits can pay a linked Console organization's key, which is still an API key. A subscription's Runs leave the box on a User's own machine, milestone 6d.

## Decisions

| ADR | Decision |
|---|---|
| 0103 | An Anthropic API key Runner, personal or team, runs its Runs on a Worker or on Managed Agents; Execution keeps an agent per Runner and Sandbox and an environment per network shape, creates a session per Run with the model and system prompt as overrides, the Repositories as resources and the Brief as its first message, and deletes it once the Run's Transcript and usage are kept |
| 0104 | Sofa's tools reach a session as custom tools: Execution reads each `agent.custom_tool_use`, calls the Agent Gateway with the Run token and answers with `user.custom_tool_result`; the Agent Gateway stays private and the Run token on the box |
| 0105 | On Managed Agents the Sandbox rests on the session: `limited` networking to GitHub (and package registries in Implement and Integrate), `write` and `edit` off where nothing is pushed, web tools off, Code's scoped token rotated before its hour ends and Code's undo; Showcase stays on Workers |
| 0106 | A session's events are its Run's Transcript and end: `finish` ends it, an idle session without `finish` or an error fails it, Stop interrupts it, a restart lists its events and goes on, and it is lost only when gone or silent for 30 minutes |
| 0107 | A Managed Agents Run keeps the session's tokens, its runtime as duration and its model requests as turns, and costs `list_cost` plus runtime at $0.08 an hour, unless the first slice finds `list_cost` holds the runtime; no session cap |
| 0108 | A User orders their personal Runners of a vendor and Admins a Team's; a Run takes the first it may spend and waits for it when full; a Run with no Runner it may spend waits, saying why on its Work Item, in the delegating User's Inbox and in a comment on the issue |
| 0109 | Local-only is a switch on a Phase of a Flow, and on a Request (its page or the `sofa:local-only` label), inherited by its Work Items and set only by a User; its Runs skip Runners off the box, and Execution refuses one handed to Managed Agents anyway |

## The demo

Run end to end by the agent, acting as the User: it files the issues, sets the Runners, their order and the Local-only marks, and gives the approvals and Accepts itself, after agreeing the plan with the User. On the test installation (volume `sofa-postgres-data-couchworks`, the GitHub App "Sofa Couchworks", served at `https://sofa.tnrd.net`), on `Couchworks/sofa-trial-web` (WEB) and `Couchworks/sofa-trial-dotnet` (DOTNET), with the User's subscription Runner of the earlier milestones and the User's own Anthropic API key from a Console organization they already have, added as a **personal** Runner on Managed Agents. About twelve Runs go off the box, which at Managed Agents' prices should cost about $3 to $8 on that key.

1. **The Runner.** The agent adds the API key on Runners as a personal Anthropic Runner *on Managed Agents* and puts it first in the User's order, above the subscription. Runners shows both, in that order.
2. **Off the box.** A Small Request on DOTNET goes through Triage, Plan, Implement and Review on Managed Agents. Each Run's page names the Runner, *on Managed Agents*, and its model; its Transcript reads as a Worker's does, `read_work_item` and `finish` among its tool calls. The Builder pushes `sofa/DOTNET-<n>` from its session and the pull request opens. While the Builder runs, the agent stops and starts Sofa's app host; the Builder's Run goes on and finishes, its Transcript whole. DOTNET names no Preview, so there is no Showcase. The Request is Accepted and merged.
3. **A Local-only Phase.** On WEB, Implement is marked Local-only on its Phase page. A Small Request is triaged, planned and reviewed on Managed Agents, implemented on the subscription on a Worker, and shown in Showcase on a Worker, each Run's page saying where it ran. It is Accepted and merged.
4. **A Local-only Request, waiting.** The agent moves the subscription Runner out of the User's order and labels a WEB Request `sofa` and `sofa:local-only`. Its Triage waits: its page says *Waiting for a Runner* with the reason, the User's Inbox has *WEB-<n> waits for a Runner*, and the issue has Sofa's comment naming the User. Putting the subscription back in the order starts it; the Inbox item clears and the comment says it started. Every Run of the Request runs on a Worker.
5. **Usage.** Each Managed Agents Run's page shows its tokens, runtime, turns and "≈ $X"; the Usage page's rows for the Runner and the day are the sums of those Runs, and the Console's figures for the key over the demo roughly agree.
6. **Nothing left at Anthropic.** The Console lists no session of the demo, only the agents and environments Execution keeps for the Runner.

The integration suite covers, against a stub of the sessions API: a session that goes idle without `finish`; a `session.error`; Stop; a session lost after 30 minutes without events; a restart picking a session up again from its listed events; a Repository token rotated on a long Run; a push outside the Run's own branch from a session caught and undone; a Local-only Run handed to a Runner on Managed Agents refused by Execution; a Showcase Run skipping a Runner on Managed Agents; a full first Runner keeping its Run waiting rather than moving it down the order; and a pinned Run with no Runner of its vendor waiting with its Inbox item and issue comment.

## What it builds

### 1. Runs on Managed Agents

- An Anthropic API key Runner, personal or team, says where its Runs run: on a Worker or on Managed Agents, chosen when it is added (ADR 0103). Runners shows it on each Runner and each Run's page.
- Execution's Managed Agents adapter calls Anthropic's API from the box with the Runner's key from Connections and the beta header from configuration. It creates an agent per Runner and Sandbox and an environment per network shape the first time they are needed, keeps their ids, and makes them again when the API says one is gone.
- Starting a Run creates a session: the agent with the mapped model and the system prompt as `agent_with_overrides`, the Repositories as `github_repository` resources with Code's token, and the Brief as its `initial_events` message.
- Sofa's tools are the agent's custom tools, listed from the Agent Gateway; Execution answers each `agent.custom_tool_use` by calling the Agent Gateway with the Run token and sends back `user.custom_tool_result` (ADR 0104).
- Execution reads the session's event stream: Records converts its events into the same Transcript entries, scrubbed (ADR 0043). `finish` ends the Run and Execution interrupts the session; an idle session without `finish` fails it, *it stopped without finishing*; `session.error` and `terminated` fail it with their text; Stop sends `user.interrupt`. On start, Execution lists each running session's events after the last it kept and opens its stream again; a session gone, or silent for 30 minutes, is lost (ADR 0106).
- A Run's session is deleted once it has ended and its Transcript is kept.
- This slice runs the Phases that push nothing: the agent of a read-only Sandbox has `write`, `edit`, `web_fetch` and `web_search` off, and its environment allows only GitHub.

**Shown when:** with the stub sessions API a Run of each ending (finished, idle without `finish`, error, stopped, lost) ends as ADR 0106 says, and a restart picks a session up again; and on the test installation a Request's Triage, Spec and Plan run on Managed Agents with their Transcripts read in Sofa.

### 2. Writing off the box

- The agents of Implement's and Integrate's Sandboxes keep `write` and `edit`; their environment adds `allow_package_managers` (ADR 0105). Their Repository token pushes to the Run's own branch, and Code catches and undoes a push elsewhere as for any Run (ADR 0044).
- Execution asks Code for a fresh Repository token for a running session before its hour ends and puts it on the session's resources.
- Showcase Runs skip Runners on Managed Agents.
- The README lists what Managed Agents keeps of each Sandbox beside each vendor's agent.

**Shown when:** step 2 of the demo, and with the stub a token is rotated on a long Run, a push outside the Run's own branch is undone, and a Showcase Run skips a Runner on Managed Agents.

### 3. The Runners' order and a waiting Run

- Runners lets a User order their personal Runners of a vendor, and a Team's Admins the Team's; existing Runners keep the order they were added in (ADR 0108).
- A Run takes the first Runner in the delegating User's order, then the Team's, that it may spend, and waits for it when it is full.
- A Run with no Runner it may spend waits with its reason on its Work Item's page and in Runs; the delegating User gets an Inbox item, live, which clears itself when the Run starts; Intake posts a comment on the issue naming the User, with an @-mention when their GitHub account is linked, and edits it when the Run starts.
- The order, the waiting Run and its Inbox item are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** step 1 of the demo, and with the stub a full first Runner keeps its Run waiting, and a pinned Run with no Runner of its vendor waits with its Inbox item and its comment on the issue.

### 4. Local-only

- A Phase's page gains a *Local-only* switch, off by default; a Request's page gains one, and the `sofa:local-only` label sets it, inherited by its Work Items; only a User sets or clears either (ADR 0109).
- Choosing a Runner, a Local-only Run skips Runners off the box and waits as slice 3 has it when none is left.
- Before creating a session, Execution checks the mark as it stands and refuses a Local-only Run, *Local-only: it can't run on Managed Agents*, which waits for a User.
- `CONTEXT.md`'s Local-only names a Phase as well as a Request.
- The switches are screenshotted in light, dark and at 390 px from the fake API.

**Shown when:** steps 3 and 4 of the demo, and with the stub a Local-only Run handed to a Runner on Managed Agents is refused.

### 5. Usage of Managed Agents

- Before deleting a session, Execution reads its `usage`: the tokens of each kind, `active_seconds` as the duration, the model requests as turns, and the cost as `list_cost` plus runtime at the configured $0.08 an hour (ADR 0107). The slice first checks on a real session whether `list_cost` already holds the runtime, and takes it alone if so, recording what it found in the research note.
- A Run's page shows its runtime beside its tokens; Usage counts its cost toward the Runner's budget, and its Runs by Runner and by vendor as before.

**Shown when:** step 5 of the demo, and with the stub a session deleted before its usage is read keeps no figures.

## Out of scope

A subscription's Runs off the box, on Managed Agents, Claude Code on the web (ADR 0057) or a User's own machine (6d); self-hosted sandboxes; the Agent Gateway as a public MCP server, and vaults; webhooks; a spending cap per session; skills, memory stores and file resources on a session; a browser in the sandbox, and Showcase off the box; Managed Agents on Bedrock or Google Cloud; OpenAI's hosted agents; a Run moving to another Runner once started; Jira and Confluence (6c).

**Shown when:** the demo runs on `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet` on real GitHub, on a Claude subscription Runner on a Worker and an Anthropic API key Runner on Managed Agents, with the integration suite passing three times in a row on `main`.
