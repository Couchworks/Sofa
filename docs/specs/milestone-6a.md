# Milestone 6a: Other vendors

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 5b. Research: `docs/research/other-vendors-agents.md`.

## Goal

Every Run is Claude Code. An Agent names a Claude model, Sofa's default casts name Opus, Sonnet and Haiku, and a Panel meant to have several models propose, criticise and review together (ADR 0004) has only one vendor's. A User who holds another vendor's subscription or key can't spend it, and Sofa's words assume one vendor throughout.

This milestone makes Agents vendor-neutral and adds OpenAI's Codex as the second vendor, behind the same Runner and Worker seam (ADR 0008). An Agent names a Level, Easy, Medium or Hard, and pins a vendor only where a User wants one; each Workspace maps a Level to a model per vendor. Codex runs on an OpenAI API key, whose key never enters a Worker, or on a User's own ChatGPT plan, signed in on the box. Its Runs keep their Sandbox in the container rather than in the agent, are read into the same Transcript, and are counted in Usage with a cost from Sofa's own price table. Milestone 6b, Managed Agents, follows.

## Decisions

| ADR | Decision |
|---|---|
| 0097 | An Agent names a Level (Easy, Medium or Hard) and may pin a vendor; an unpinned Run takes the first vendor in its Project's order the delegating User may spend a Runner of; Execution keeps each Workspace's mapping from a Level to a model and reasoning effort per vendor, and the Run keeps the model it got; Sofa's own words name no vendor's models |
| 0098 | For an agent that can't keep Sofa's tool rules, such as Codex in a container, the Sandbox rests on the fresh container, the clone mounted read-only where nothing is pushed, the scoped repository token and Code's undo, and the relay |
| 0099 | An OpenAI API key reaches the vendor through a forwarder Execution starts beside the Run, which swaps the Run's own secret for the key; the key never enters the Worker. A ChatGPT sign-in stays in its container, an accepted risk of its User's own Runner |
| 0100 | Execution fills in the duration, turns, model and cost a vendor's agent doesn't report, the cost from a price table per model in its configuration |
| 0101 | A Codex Run's container starts as root, clones, leaves the clone root's where nothing is pushed and hands it to `worker` where it is, and runs Codex as `worker` with no new privileges |
| 0102 | A ChatGPT sign-in is checked by `codex login status` and the `last_refresh` of its `auth.json`, ending 30 days after it by Sofa's reckoning; its Runner runs one Run at once, fixed; the relay lets its Runs alone through to `chatgpt.com` and `auth.openai.com` |

## The demo

Run end to end by the agent, acting as the User: it files the issues, sets the casts, the mapping and the Runners, and gives the approvals and Accepts itself, after agreeing the plan with the User. On `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet`, with the subscription Runner of the earlier milestones, a Couchworks OpenAI API key as a team Runner, and the User's ChatGPT plan as a personal subscription Runner:

1. **Levels.** After the first slice runs, WEB's and DOTNET's Agents show a Level and no vendor, the Triager Easy and the Lead Hard, and Runners shows the Workspace's mapping with Sofa's defaults for Anthropic and OpenAI. A Request on DOTNET, before any OpenAI Runner exists, runs on the subscription Runner as before, each Run's page naming the model it got.
2. **The Runners.** The agent adds the OpenAI API key as a team Runner, and signs the User's ChatGPT plan in with `sofa runner login --vendor openai`, which shows a device code the User enters at OpenAI; Runners shows it signed in, running one Run at once.
3. **A Panel of two vendors.** On WEB the agent adds a Planner pinned to OpenAI to Plan's Panel and a Reviewer pinned to OpenAI to Review, and labels a Full Request. The Panel's plans come from Claude Code and Codex alike, the OpenAI Planner's Transcript reading as the others do, with its `read_work_item` and `finish` through the Agent Gateway; the Discussion and Review go on with both. The OpenAI Runs spend the team Runner through its forwarder, and the relay's log shows no Worker reaching `api.openai.com`. The Request is Accepted and merged.
4. **Codex writes the code.** On DOTNET the agent pins the Builder to OpenAI and labels a Small Request, delegated by the User, whose personal ChatGPT Runner its Builder spends. Codex implements it in the writable clone, pushes to its own branch, and the Reviewers, on Claude Code, review it; it is Accepted and merged.
5. **The mapping.** The agent raises OpenAI's Hard to a newer model on Runners; the next Hard Run on OpenAI names it on its page, and the Runs before it keep the model they ran on.
6. **Usage.** The Usage page breaks the month down by vendor and by model; the OpenAI Runs show tokens, turns, duration and "≈ $X" or "≈ $X at API prices" from the price table, and the team Runner's spend counts toward its budget.

The integration suite covers, with the stub Runner: an unpinned Run taking the Project's second vendor when the delegating User has no Runner of the first; a pinned Run waiting for its vendor; a Run of a model missing from the price table keeping its tokens and no cost; a forwarder refusing a bearer that isn't its Run's; a Codex Run in a Sandbox that pushes nothing finding its clone read-only; a subscription Runner on OpenAI never running two Runs at once; and a Codex Transcript converted into the same entries as Claude Code's.

## What it builds

### 1. Levels

- An Agent names a **Level** (Easy, Medium or Hard) and an optional pinned vendor in place of its model; Flow migrates existing Agents (Haiku to Easy, Sonnet to Medium, Opus to Hard, a full model to its family's Level) and unpins them. The default casts name Levels.
- A Project's settings gain its **vendor order**, by default Anthropic and then OpenAI. Queuing a Run sends its Level, its pinned vendor and the vendor order.
- Execution keeps the Workspace's **mapping** from each Level to a model and reasoning effort per vendor, filled with Sofa's defaults (ADR 0097), which Admins change on Runners. Choosing a Runner, an unpinned Run takes the first vendor in the order the delegating User may spend a Runner of; a pinned one waits for its vendor, saying which. The Run keeps the vendor and model it started with, shown on its page and in Runs.
- `CONTEXT.md`, the web client, the default instructions and the Brief name Levels, not vendors' models; a Conventions check fails on a vendor's or model family's name in `web/src` outside the Runner, mapping and Run components.
- The Agents table and sheet, the Project's vendor order and the mapping are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** step 1 of the demo, and with the stub Runner an unpinned Run takes the second vendor and a pinned one waits.

### 2. Codex on an API key

- `Vendor` gains **OpenAI**; Runners can add an OpenAI API key, personal or team, saved in Connections as Anthropic's are (ADR 0032).
- A Worker image per vendor, built from a shared base: the existing one with Claude Code, and one with Codex at a pinned version.
- Execution starts a Codex Run with `codex exec --json`, the Brief as its prompt and Sofa's Sandbox rules in `developer_instructions`; its configuration in a per-Run `CODEX_HOME` gives the Agent Gateway as an HTTP MCP server with the Run token by `bearer_token_env_var`, `approval_policy = never`, `danger-full-access`, no `--trust`, the environment scrubbed of keys and tokens for its commands, rules forbidding `git config` and reading its home, and analytics off (ADR 0098).
- In a Sandbox that pushes nothing, the clone is read-only, root's while Codex runs as `worker` (ADR 0101); Implement and Integrate keep it writable. Showcase's browser tools reach Codex as a stdio MCP server, as they reach Claude Code.
- For an API key, Execution starts the Run's **forwarder** beside it, holding the key and a secret of the Run's, and points Codex at it as the `sofa` provider; the relay allows a Codex Worker the forwarder, GitHub and the Agent Gateway, and not `api.openai.com`. Both containers end together (ADR 0099).
- Records converts Codex's JSONL items (messages, reasoning, commands, file changes, MCP tool calls and their results) into the same Transcript entries as Claude Code's, scrubbing OpenAI's key and token patterns (ADR 0043).
- The README lists, per vendor, what its agent keeps of the Sandbox on top of the container.

**Shown when:** step 3 of the demo, and with the stub Runner a forwarder refuses another Run's bearer and a read-only Sandbox's clone refuses a write.

### 3. Codex on a ChatGPT plan

- `sofa runner login --vendor openai` runs `codex login --device-auth` in a throwaway container on the Runner's volume, outside the Worker network, as for Claude Code (ADR 0033); `sofa runner status` reads `codex login status`. Device auth must be on in the ChatGPT account's security settings, which the command says when it is refused.
- A subscription Run mounts the volume as `CODEX_HOME`; the container first prints the sign-in's state and waits for Execution's go-ahead, as Claude Code's does (ADR 0037). The relay allows it `chatgpt.com` and `auth.openai.com`.
- An OpenAI subscription Runner runs one Run at once, fixed, since its sign-in's refresh token rotates and two Runs at once could sign it out.
- The sign-in warning before it ends (milestone 1) covers an OpenAI sign-in too, from its `last_refresh`.

**Shown when:** steps 2 and 4 of the demo, and with the stub Runner a second Run on the Runner waits for the first.

### 4. Usage of other vendors

- Execution fills in what Codex doesn't report: the duration it timed, the turns it counted, the model it started, and the cost from a **price table** per vendor's model and kind of token in its configuration (ADR 0100), filled from OpenAI's price list for the mapped models. A model missing from it keeps its tokens and no cost, and the Run says so.
- Usage gains breakdowns by **vendor** and by **model**, in the address like the others (ADR 0080). A Run's page names its vendor and model beside its figures.
- The breakdowns are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** steps 5 and 6 of the demo, and with the stub Runner a model missing from the price table counts no cost.

## Out of scope

Gemini CLI, Mistral Vibe and every vendor after OpenAI; Claude Code on a forwarder for its API keys (milestone 7); an explicit model on an Agent beside its Level; a Run moving to another vendor once queued, or as Runners fill up; a price table edited in the web client; vendors' billing APIs; Codex's own sandbox in the Worker; Managed Agents (6b), Jira and Confluence (6c), and a User's own machine (6d).

**Shown when:** the demo runs on `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet` on real GitHub, on a Claude subscription Runner, an OpenAI API key team Runner and an OpenAI subscription Runner, with the integration suite passing three times in a row on `main`.
