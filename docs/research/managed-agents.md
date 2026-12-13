# Claude Managed Agents: billing, terms, API shape and limits

Research for planning milestone 6b. All sources were read on 2026-12-10. The platform.claude.com and code.claude.com pages carry no publication date; they were current on that day. Managed Agents is Anthropic's server-hosted agent harness on the Claude Platform (`/v1/agents`, `/v1/environments`, `/v1/sessions`). It is a different product from Claude Code on the web, whose cloud sessions and routines are covered in `claude-code-on-the-web.md`.

## Summary

- **API key only, billed to a Claude Console organization.** The prerequisites are "A Claude API key from the Claude Console" and the beta header. The only other sign-in is the `ant` CLI's browser sign-in, which gives a Console workspace access token, not a claude.ai login. No Managed Agents source mentions a claude.ai subscription or OAuth path. [overview] [auth]
- **A subscription can only pay for it indirectly.** Max ($100 a month), Ultra ($200) and Team ($20 or $100 per seat, pooled up to $500) plans get monthly API credits. They are claimed into one linked Console organization and "cover ... Claude Managed Agents". Pro and Enterprise don't get them. Usage is "never charged to your Claude plan". [credits]
- **Terms**: OAuth is "intended exclusively for purchasers of Claude ... subscription plans" and for "native Anthropic applications". Developers building products, the Agent SDK included, "should use API key authentication". Third parties may not "route requests through Free, Pro, Max, or Ultra plan credentials on behalf of their users". The Consumer Terms forbid automated access "Except when you are accessing our Services via an Anthropic API Key". [legal] [consumer-terms]
- **Billing**: tokens at the standard model rates, plus **$0.08 per session-hour**. The hour charge is metered to the millisecond, and only while the session's status is `running`; time that is `idle`, `rescheduling` or `terminated` is free. Web search costs $10 per 1,000 searches. There is no separate container-hour charge, and no Batch discount. [pricing] [claude-pricing]
- **API shape**: the `anthropic-beta: managed-agents-2026-04-01` header goes on every call.
  - An **Agent** is versioned: model, system prompt, tools, MCP servers, skills.
  - An **Environment** is either `cloud` (with `limited` or `unrestricted` networking and `packages`) or `self_hosted`.
  - A **Session** is created from an agent and an environment, with `resources` (`github_repository` with an `authorization_token`, `file`, `memory_store`), `vault_ids`, an optional `budget` and optional `initial_events`.
  - You send `user.*` events by POST and read the event stream over SSE. The session statuses are `idle`, `running`, `rescheduling` and `terminated`, and `stop_reason` is `end_turn`, `requires_action` or `budget_reached`. A `session.usage` event and a `usage` object report tokens, `active_seconds` and `list_cost`.
  - Webhooks report status changes. [overview] [reference] [sessions] [events] [observability] [webhooks]
- **Secrets**:
  - MCP credentials sit in **vaults** and are injected when Anthropic's side connects to the MCP server.
  - Environment-variable credentials sit in the sandbox only as placeholders, and are swapped for the real secret at egress.
  - The GitHub repository token is usable by code in the sandbox "for the whole session". [vaults] [secure] [choose-env]
- **Limits**:
  - Organization rate limits are 300 creates and 1,200 reads per minute, on top of the usage-tier limits.
  - A cloud sandbox has up to 8 GB of memory and 10 GB of disk.
  - Sandbox state is kept for 30 days from creation.
  - Transcripts persist until deleted; Managed Agents is not eligible for ZDR or HIPAA.
  - It is a beta that is on by default for every API account. No limit on concurrent sessions and no maximum session duration is documented. [reference] [rate-limits] [sandbox-ref] [events] [overview]

## A. Subscription or API key

### A1. How Managed Agents is accessed

- Prerequisites: "1. A Claude API key from the Claude Console. 2. The `managed-agents-2026-04-01` beta header on all requests. 3. Access to Claude Managed Agents (enabled by default for all API accounts)." [overview]
- The quickstart offers two ways to authenticate: an API key, or "Sign in" with the `ant` CLI, where "Your browser opens. The first time you sign in, select an organization if you belong to more than one, and then a workspace." [quickstart] This is a Claude Console sign-in: "The methods on this page are for accounts and organizations in the Claude Console (`platform.claude.com`)". The CLI "stores an access token on your computer for the workspace you selected". Workload Identity Federation is the option for CI or servers. [auth]
- Also offered on Amazon Bedrock (billed by AWS), Claude Platform on AWS, and Claude Models on Google Cloud (Anthropic managed). [overview] [pricing]
- No Managed Agents page mentions a claude.ai login, a Pro, Max, Team or Enterprise subscription, or subscription OAuth as a way to call `/v1/sessions`. A path that runs Managed Agents on subscription usage limits is UNCONFIRMED; none was found.

### A2. Subscription credits that can pay for Managed Agents

- "Max, Ultra, and Team plans include monthly credits for the Claude Platform." Free, Pro and Enterprise "aren't eligible". [credits]
- Amounts [credits]:
  - Max: $100 a month;
  - Ultra: $200 a month;
  - Team: $20 per Standard seat and $100 per Premium seat, "pooled into one monthly balance, capped at $500".
- To claim, the subscriber (or a Team Owner) uses "Link organization" in claude.ai billing. They "can link only one Console organization", and "Everyone with an API key in the linked organization draws from the same balance." [credits]
- Coverage [credits]:
  - covered: "The Claude API (Messages API and Message Batches API) ... Claude Managed Agents ... The Claude Agent SDK";
  - not covered: "Interactive Claude Code in the terminal, IDE, desktop, or web".
- When the credits run out: "If the organization has no other credits, API requests stop until your next monthly credits arrive. Usage is never charged to your Claude plan." Unused credits don't roll over. [credits]
- The Agent SDK article (dated October 30, 2026) adds: "when you're signed in with your Claude plan, the Claude Agent SDK and `claude -p` still draw from your subscription limits". The June 15, 2026 update says "Claude Agent SDK, `claude -p`, and third-party app usage still draw from your subscription limits." [sdk-plan] This is about the Agent SDK, not Managed Agents.
- "A paid Claude subscription enhances your chat experience, and the Claude API is billed separately." [billed-separately]

### A3. Terms on subscription OAuth tokens

- The Claude Code legal page ("Authentication and credential use") [legal]:
  - "**OAuth authentication** is intended exclusively for purchasers of Claude Free, Pro, Max, Ultra, Team, and Enterprise subscription plans and is designed to support ordinary use of Claude Code and other native Anthropic applications."
  - "**Developers** building products or services that interact with Claude's capabilities, including those using the Agent SDK, should use API key authentication through Claude Console or a supported cloud provider."
  - "Anthropic does not permit third-party developers to offer Claude.ai login into their own applications, or to route requests through Free, Pro, Max, or Ultra plan credentials on behalf of their users."
  - "developers may not collect, store, or intermediate Claude.ai credentials or session tokens — sign-in to a Claude account must complete through Anthropic's own flow."
  - "This does not restrict how customers provision and manage their own API keys ... provided the resulting usage is billed to the key owner ... and is not resold or intermediated".
  - "Advertised usage limits for Pro, Max, and Ultra plans assume ordinary, individual usage of Claude Code and the Agent SDK."
- The same page, on hosting Claude Code in products ("hosted sandboxes or other agent infrastructure"): this "requires agreeing to our Commercial Terms" and "Customers may not pay for, resell, or intermediate Claude usage on their end users' behalf. Each end user must authenticate with their own Anthropic API key, Claude subscription plan credentials, or 3P inference provider credential". [legal]
- Consumer Terms (effective 2025-10-08; the version served names Anthropic Ireland, Limited) [consumer-terms]:
  - users may not, "Except when you are accessing our Services via an Anthropic API Key or where we otherwise explicitly permit it, ... access the Services through automated or non-human means, whether through a bot, script, or otherwise";
  - "You may not share your Account login information, Anthropic API key, or Account credentials with anyone else".
- Branding for partners building on Managed Agents: "Claude Agent" or "{YourAgentName} Powered by Claude" are allowed. "Claude Code" or "Claude Code Agent" are not. [reference]

### A4. Claude Code on the web, and self-hosted sandboxes

- Claude Code on the web runs on a subscription: "Cloud sessions are available on Pro, Max, Ultra, and Team plans, and for Enterprise users with premium seats or Chat + Claude Code seats." [web]
- An API key won't start one: "`claude --cloud` and `claude --teleport` require sign-in with a claude.ai account". The error for a Console login is "Cloud sessions aren't available with this Console sign-in. They need a claude.ai sign-in." [web]
- Usage: "cloud sessions share rate limits with all other Claude and Claude Code usage within your account." [web] The API credits don't cover it. [credits]
- Claude Code on the web has its own "self-hosted environment", which is a different feature from the Managed Agents self-hosted sandbox. [web]
- Managed Agents **self-hosted sandboxes** exist: "Self-hosted sandboxes move the agent's tool execution from Anthropic-managed cloud sandboxes into infrastructure you control, while Anthropic keeps running the agent." [self-hosted]
  - A `self_hosted` environment "acts as a work queue". The worker, either `ant beta:worker` or an SDK helper, polls with an environment key that is generated only in the Console. [self-hosted]
  - These sandboxes accept only `memory_store` resources: a `file` or `github_repository` resource "the API rejects ... with a 400 error". [self-hosted]
  - Environment-variable vault credentials are not supported there. [vaults] [choose-env]
- Billing of self-hosted sandboxes: the pricing page has no separate rate. The session-runtime SKU is metered on "`running` status duration" with no exception stated for self-hosted sandboxes. [pricing] Whether a self-hosted sandbox session pays the $0.08 per hour is UNCONFIRMED. Self-hosted **Claude Managed Agents**, where the whole service runs on your own infrastructure, is priced by "contact your Anthropic account team". [pricing]

## B. Billing

- "Claude Managed Agents is billed on two dimensions: tokens and session runtime." [pricing]
- Tokens [pricing]:
  - "All tokens consumed by a Claude Managed Agents session are billed at the rates shown in Model pricing";
  - prompt caching multipliers "apply identically";
  - fast mode pricing applies with `model.speed: "fast"`;
  - `inference_geo: "us"` multiplies the token rates by 1.1.
- Session runtime: "Session runtime | $0.08 USD per session-hour | `running` status duration". [pricing] claude.com/pricing says the same: "Standard token rates apply. Cost $0.08 per session-hour for active runtime". [claude-pricing]
- Which states count: "Runtime is measured to the millisecond and accrues only while the session's status is `running`. Time spent `idle` (waiting for your next message or a tool confirmation), `rescheduling`, or `terminated` does not count toward runtime." A session with async tools stays `running` while a tool call waits. [pricing]
- Containers: "Session runtime replaces the code execution container-hour billing model ... You are not separately billed for container hours on top of session runtime." [pricing]
- Web search: "Web search triggered inside a session incurs the standard $10 USD per 1,000 searches." Web fetch "carry no per-request charge and aren't metered". [pricing] [observability]
- Permission checks under the `auto` policy: "On Anthropic-hosted Claude Managed Agents, its checks aren't billed." [permissions]
- Not applicable: the Batch API discount ("Sessions are stateful and interactive. There is no batch mode."). [pricing]
- Worked example in the docs: a 1-hour Opus 5.5 session with 50k input and 15k output tokens costs $0.20 + $0.30 + $0.08 = $0.58. [pricing]
- Spend caps [sessions] [budgets]:
  - a per-session `budget` (`{"type": "limit", "max_list_cost": ...}`) is "a hard ceiling on the session's list cost";
  - it is enforced before each model request;
  - the session idles with `stop_reason` `budget_reached`.
- Usage reporting: the Console Usage and Cost pages and the Usage and Cost Analytics API can group by `agent_id` or `session_id`. [observability]

## C. API shape

### C1. Headers and endpoints

- Headers [overview] [github]:
  - `anthropic-beta: managed-agents-2026-04-01`: "All Managed Agents endpoints require" it, and the SDK sets it;
  - `anthropic-version: 2026-10-21` in the curl examples;
  - `x-api-key`.
- Endpoints seen in the docs [sessions] [ops] [events] [github] [files] [vaults]:
  - `POST /v1/agents`, `POST /v1/environments`, `POST /v1/sessions`;
  - `GET /v1/sessions/{id}` to retrieve, `POST /v1/sessions/{id}` to update, `GET /v1/sessions` (paginated) to list;
  - `POST /v1/sessions/{id}/archive`, `DELETE /v1/sessions/{id}`;
  - `POST /v1/sessions/{id}/events` to send, `GET /v1/sessions/{id}/events` to list, with a `types[]` filter;
  - `GET /v1/sessions/{id}/events/stream`, over SSE;
  - `GET /v1/sessions/{id}/resources` and `/resources/{resource_id}` to list, update and delete resources;
  - `POST /v1/vaults/...`.

### C2. Agent

- "An agent is a reusable, versioned configuration". Its fields [agent]:
  - `name`, required;
  - `model`, required: an id or an object `{"id", "speed", "effort", "inference_geo"}`;
  - `system`, `tools`, `mcp_servers`, `skills`, `multiagent`, `description`, `metadata`.
- `version` starts at 1 and goes up on every change. A session can pin a version or pass `agent_with_overrides` to override `model`, `system`, `tools`, `mcp_servers` and `skills` for one session. [agent] [sessions]
- Skills: up to 500 per session. [skills]

### C3. Built-in tools, custom tools and permissions

- The toolset `agent_toolset_20260401` holds `bash`, `read`, `write`, `edit`, `glob`, `grep`, `web_fetch` and `web_search`. "All are enabled by default when you include the toolset". [tools]
- Disable a tool with `{"name": "...", "enabled": false}` in `configs`. For an allowlist, set `default_config.enabled` to `false` and enable tools one by one. A read-only agent is therefore possible by enabling only `read`, `glob` and `grep`. [tools]
- Output over 100,000 characters is written to a file in the sandbox. [tools]
- Permission policies [permissions]:
  - each tool's `permission_policy` is `always_allow`, `always_ask` or `auto` (the server decides to allow, deny or ask);
  - "the agent toolset and custom tools default to `always_allow`, and MCP toolsets default to `always_ask`";
  - a call that needs approval is answered with `user.tool_confirmation`;
  - "`auto` is not a human checkpoint."
- Custom tools: "Claude does not run a custom tool itself. It emits a structured request, your code runs the operation, and you return the result to the session." The agent emits `agent.custom_tool_use` and you answer with `user.custom_tool_result`. Names may not start with `mcp__` or `ant__`. [tools] [reference]

### C4. MCP servers and vaults

- MCP servers [mcp] [reference]:
  - declared on the agent as `{"type": "url", "name", "url"}`, each with a matching `mcp_toolset`;
  - up to 20 servers per agent;
  - "You don't provide authentication tokens at this stage";
  - remote servers only, Streamable HTTP with an SSE fallback; private servers need MCP tunnels, which are a research preview.
- Credentials come from vaults passed as `vault_ids` at session creation: "This separation keeps secrets out of reusable agent definitions". [mcp]
- Vault credential types [vaults]:
  - `mcp_oauth`, which Anthropic refreshes;
  - `static_bearer`;
  - `wag` (workload authorization grants);
  - `environment_variable`.

  MCP credentials are keyed by `mcp_server_url` and "the token is injected automatically". There are at most 20 credentials per vault, and secret fields are write-only.
- Anthropic's side connects to MCP servers, not the sandbox: "Anthropic, not your worker, connects to the agent's MCP servers." [choose-env] Whether an MCP token can ever be read from inside a cloud sandbox is not stated outright. The design keeps it out of the agent definition and the sandbox.
- Environment-variable credentials are "stored in the sandbox as an opaque placeholder ... substituted with the real secret at egress. The agent never sees the secret value". They can be scoped by `allowed_hosts` and `injection_location` (header or body). "Substitution is outbound only", so a token an exchange returns arrives unredacted. [vaults]
- Vaults are workspace-scoped: "any API key with workspace access can reference them". [vaults]
- The docs warn against giving the agent a Claude API key: "Even when one is in a vault, code in the sandbox can use it to call the Claude API directly." [secure]

### C5. Environment

- `config.type` is `cloud` or `self_hosted`. Each session gets "its own isolated sandbox (a fresh Linux container)". Environments are not versioned. [env]
- Networking [env]:
  - `limited` with `allowed_hosts` (bare hostnames or `*.` wildcards), `allow_package_managers` and `allow_mcp_servers`;
  - or `unrestricted`, which is everything "except for a general safety blocklist";
  - "a create request that omits it gets `unrestricted`";
  - a blocked host returns a 403;
  - `allowed_hosts` also filters `web_search` and `web_fetch`.
- `allow_package_managers` opens `github.com`, `api.github.com`, the npm, PyPI, crates, Go, Maven, RubyGems, Packagist, apt and Docker registries, and others. [env]
- Packages: `packages` with `apt`, `cargo`, `gem`, `go`, `npm` and `pip`, installed before the agent starts. Under `limited`, this needs `allow_package_managers: true`. [env]
- Repositories and files: "The environment grants network access by host, not by operation", so an allowed host can receive a `git push`. "Files, memory stores, and GitHub repositories that you attach to the session stay available" whatever the network setting. [env]

### C6. Session, resources and GitHub

- Create with `agent` (an id string, a pinned version or overrides) and `environment_id`. Optional fields: `resources`, `vault_ids`, `budget`, `initial_events` (only `user.message` and `user.define_outcome`) and `async_tools`. A session without `initial_events` starts `idle`, though its sandbox starts provisioning at once. [sessions] [ops]
- `github_repository` resource [github]:
  - `url` takes the form `https://github.com/<owner>/<repo>`;
  - `authorization_token`: "The GitHub token used to clone the repository and to push to it. ... It is not echoed in API responses";
  - `mount_path` defaults to `/workspace/<repo>`;
  - `checkout` takes a branch or a commit.
  - Without a token a public repository clones, "but `git push` fails".
  - Several repositories can be mounted, and repositories are cached.
  - The token can be rotated on a running session with `POST /v1/sessions/{id}/resources/{resource_id}`.
  - Mounting loads skills from the repository's `.claude/skills`.
- Pushing: the agent pushes with git in the sandbox using that token. "Code in the sandbox can fetch from and push to the mounted repository with it for the whole session. Grant write access only if the agent must push." [secure] The docs pair this with the GitHub MCP server (`https://api.githubcopilot.com/mcp/`) for pull requests. [github]
- Recommended token: "fine-grained personal access tokens with minimum required permissions"; `repo` scope to clone private repositories and create PRs. [github]
- `file` resources are mounted from the Files API under `/mnt/session/uploads/`, up to 500 files per session. Files the agent writes to `/mnt/session/outputs/` can be listed and downloaded through the Files API. [files]

### C7. Events and status

- Events you send [reference]:
  - `user.message`;
  - `user.interrupt`;
  - `user.custom_tool_result`;
  - `user.tool_confirmation`;
  - `user.define_outcome`;
  - `user.tool_result` (self-hosted only);
  - `system.message`.
- Events you receive [reference]:
  - agent events: `agent.message`, `agent.thinking`, `agent.tool_use` and `agent.tool_result`, `agent.mcp_tool_use` and `agent.mcp_tool_result`, `agent.custom_tool_use`, `agent.thread_context_compacted`;
  - session events: `session.status_running`, `session.status_idle` (with `stop_reason`), `session.status_rescheduled`, `session.status_terminated`, `session.deleted`, `session.updated`, `session.error`, `session.usage`;
  - span events: `span.model_request_start` and `span.model_request_end` (with `model_usage`).
- Text: `agent.message` events are buffered. Event deltas are opt-in for streaming text. [events]
- The stream sends only events emitted after it opens. To reconnect, open a stream, list the history and drop duplicates. [events]
- Session statuses are `idle`, `running`, `rescheduling` and `terminated`. "A session that completes its work goes `idle`, not `terminated`." [ops]
- `stop_reason.type` [events]:
  - `end_turn`, which also follows an interrupt;
  - `requires_action`, with `event_ids` listing the calls waiting on you;
  - `budget_reached`.
- Interrupting: send `user.interrupt`. "A model response in progress stops immediately, but the interrupt can take longer to apply while tool calls are running", and the turn ends with `session.status_idle`. [events]
- Archive and delete [ops]:
  - "A `running` session cannot be archived" or deleted, so interrupt it first;
  - archiving keeps the history and blocks new events;
  - deleting "deletes the session's record, events, and associated sandbox".
- Resuming: a later `user.message` resumes an idle session, whose sandbox is checkpointed when it goes idle. [events]
- Webhooks: `session.status_run_started`, `session.status_idled`, `session.status_terminated`, `session.budget_reached`, `session.deleted`, vault events and more. Each carries only a type and an id, and is signed with a `whsec_` secret (`webhook-signature` header). [webhooks]
- Usage: the session's `usage` holds `input_tokens`, `output_tokens`, `cache_read_input_tokens`, `cache_creation`, `list_cost` (cents as a string), `active_seconds` ("The session's runtime cost is priced on this duration") and `server_tool_use`. A `session.usage` event is emitted "immediately before it goes idle". [observability]

## D. Limits and availability

- Status: beta. "All Managed Agents endpoints require the `managed-agents-2026-04-01` beta header", and access is "enabled by default for all API accounts". MCP tunnels and dreaming are a more limited research preview that needs an access request. [overview]
- Rate limits, per organization: "Create endpoints (such as agents, sessions, and environments) | 300 requests per minute"; "Read endpoints (such as retrieve, list, and stream) | 1,200 requests per minute". "Organization-level spend limits and usage-tier rate limits also apply." [reference] [rate-limits]
- Cloud sandbox [sandbox-ref]:
  - Ubuntu 24.04 LTS on x86_64, with "Up to 8 GB" of memory and "Up to 10 GB" of disk;
  - Python, Node, Go, Rust, Java, Ruby, PHP and C/C++ are preinstalled;
  - PostgreSQL 16 and Redis 7 are installed but not running;
  - `docker` has "limited availability";
  - API-created environments default to `unrestricted` networking.
- Other caps: 20 MCP servers per agent, 20 credentials per vault, 500 files and 500 skills per session, and a 32 MB create request. [mcp] [vaults] [files] [skills] [sessions]
- Retention [events] [overview] [retention]:
  - "Sandbox state is preserved for only 30 days after the sandbox is created, and activity does not extend this window";
  - "session transcripts persist until you delete them";
  - Managed Agents is "Not eligible" for ZDR or HIPAA, except self-hosted Managed Agents under Legacy ZDR.
- Regions: `model.inference_geo` takes `"us"` (1.1x price) or `"global"`. [agent] [pricing] No region choice for where the sandbox runs is documented.
- Platforms: the Claude API, Amazon Bedrock, Claude Platform on AWS, and Claude Models on Google Cloud (Anthropic managed), all in beta. [overview]

## Could not confirm

- Any way to use or bill Managed Agents through a claude.ai subscription or OAuth sign-in, other than Max, Ultra and Team API credits claimed into a linked Console organization. None is documented.
- Whether self-hosted sandbox sessions pay the $0.08 per session-hour runtime charge. The pricing page gives no exception, and gives no price of its own.
- A limit on concurrent sessions per organization.
- A maximum session duration or wall-clock limit for a session or a turn.
- Whether the `github_repository` `authorization_token` is readable inside the sandbox, as a git credential helper or remote URL, or is injected by a proxy. The docs say only that sandbox code can fetch and push with it for the whole session.
- Whether an MCP server can take arbitrary static request headers other than a bearer token. Only `static_bearer`, `mcp_oauth` and `wag` vault credentials are documented.
- The region or data-residency location of cloud sandboxes.
- The Commercial Terms and the Usage Policy (AUP) were not read for this note. The US-region Consumer Terms were not read either; the version fetched names Anthropic Ireland.

## Sources

- [overview]: https://platform.claude.com/docs/en/managed-agents/overview
- [quickstart]: https://platform.claude.com/docs/en/managed-agents/quickstart
- [auth]: https://platform.claude.com/docs/en/manage-claude/authentication
- [agent]: https://platform.claude.com/docs/en/managed-agents/agent-setup
- [tools]: https://platform.claude.com/docs/en/managed-agents/tools
- [permissions]: https://platform.claude.com/docs/en/managed-agents/permission-policies
- [mcp]: https://platform.claude.com/docs/en/managed-agents/mcp-connector
- [vaults]: https://platform.claude.com/docs/en/managed-agents/vaults
- [env]: https://platform.claude.com/docs/en/managed-agents/environments
- [choose-env]: https://platform.claude.com/docs/en/managed-agents/choosing-an-environment
- [sandbox-ref]: https://platform.claude.com/docs/en/managed-agents/cloud-sandboxes-reference
- [self-hosted]: https://platform.claude.com/docs/en/managed-agents/self-hosted-sandboxes
- [sessions]: https://platform.claude.com/docs/en/managed-agents/sessions
- [ops]: https://platform.claude.com/docs/en/managed-agents/session-operations
- [events]: https://platform.claude.com/docs/en/managed-agents/events-and-streaming
- [github]: https://platform.claude.com/docs/en/managed-agents/github
- [files]: https://platform.claude.com/docs/en/managed-agents/files
- [skills]: https://platform.claude.com/docs/en/managed-agents/skills
- [budgets]: https://platform.claude.com/docs/en/managed-agents/budgets
- [observability]: https://platform.claude.com/docs/en/managed-agents/session-observability
- [webhooks]: https://platform.claude.com/docs/en/managed-agents/webhooks
- [secure]: https://platform.claude.com/docs/en/managed-agents/secure-deployment
- [reference]: https://platform.claude.com/docs/en/managed-agents/reference
- [rate-limits]: https://platform.claude.com/docs/en/api/rate-limits (section "Managed Agents")
- [retention]: https://platform.claude.com/docs/en/manage-claude/api-and-data-retention
- [pricing]: https://platform.claude.com/docs/en/about-claude/pricing (section "Claude Managed Agents pricing")
- [claude-pricing]: https://claude.com/pricing (anthropic.com/pricing redirects there)
- [credits]: https://support.claude.com/en/articles/17154008-monthly-api-credits-for-max-ultra-and-team-plans
- [sdk-plan]: https://support.claude.com/en/articles/15036540-use-the-claude-agent-sdk-with-your-claude-plan (dated October 30, 2026)
- [billed-separately]: https://support.claude.com/en/articles/9876003-why-is-claude-api-usage-billed-separately-from-my-paid-claude-plan
- [legal]: https://code.claude.com/docs/en/legal-and-compliance
- [consumer-terms]: https://www.anthropic.com/legal/consumer-terms (effective 2025-10-08)
- [web]: https://code.claude.com/docs/en/claude-code-on-the-web
