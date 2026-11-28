# Claude Code on the web: routines and claude.ai custom connectors

Research for planning milestone 2, which it led to park (ADR 0057). All sources were read on 2026-11-28. The code.claude.com, claude.com/docs and platform.claude.com pages carry no publication date; they were current on that day. Anthropic names "scheduled tasks" the feature formerly called "routines"; the API, URLs and some UI labels still say routine. Both names mean the same thing here.

## Summary

- **A routine is a saved cloud configuration**: prompt, one or more GitHub repositories, a cloud environment, a model, and connectors. Triggers are schedule, API and GitHub event. It belongs to one claude.ai account, runs against that account's subscription usage, and acts as that user on GitHub and in connectors. Available on Pro, Max, Ultra, Team and Enterprise. It is a research preview. [routines]
- **The API trigger can be created only in the web UI**, along with its token. The CLI `/schedule` creates routines but cannot add an API trigger or manage its token. There is no public API for creating routines or managing their tokens. [routines] [fire-api]
- **Fire endpoint**: `POST https://api.anthropic.com/v1/claude_code/routines/{trig_...}/fire` with `Authorization: Bearer sk-ant-oat01-...` (one token per routine, which can only fire that routine) and an `anthropic-version` header. The optional body `{"text": "..."}` takes up to 65,536 characters. The response returns `claude_code_session_id` and `claude_code_session_url`. There is no idempotency key. Limits: 30 fires per hour per routine (shared with Run now) and 100 API fires per hour per account. [fire-api]
- **The fired text is untrusted data.** It arrives wrapped in a `<routine-fire-payload>` block that labels it untrusted. Claude acts on it only if the routine's saved prompt says to. Nothing else can be passed per fire: there is no model, branch or repository override, and unknown body fields are ignored. [routines] [fire-api]
- **The cloud VM** runs Ubuntu 24.04 with about 4 vCPU, 16 GB of RAM and 30 GB of disk. Network access is set to None, Limited (an allowlist, optionally including the default package-manager list) or Full (any domain). An arbitrary public HTTPS host is reachable under Full, or under Limited once it is listed. Network secrets let the proxy attach an API key for named hosts without the VM seeing it. [cloud-env]
- **Repository hooks run**: the repository's `.claude/settings.json` hooks (Stop, PostToolUse and the rest), permission rules and `.mcp.json` apply in a session with exactly one repository. They don't apply in sessions with several repositories or in Project threads. [cloud-env] [settings]
- **Git**: all GitHub traffic goes through Anthropic's GitHub proxy. Claude pushes to `claude/`-prefixed branches by default, but the proxy does not restrict which branch is pushed. It rejects branch deletions, tag pushes and every GraphQL call (so `gh pr` and `gh issue` fail, while `gh api` over REST works). It only serves the repositories attached to the session. [routines] [cloud-env]
- **No documented API to observe a session.** There is no status endpoint, no session-end webhook and no transcript API for Claude Code cloud sessions. The Enterprise Compliance API explicitly excludes them. Ways to observe one: a Stop or other hook in the repository that POSTs out (command or HTTP hook, subject to the network allowlist), a commit or PR trailer that carries the session URL, the routine's History in the UI, and `claude -p "..." --cloud <session-id>` to send follow-ups. [compliance] [hooks] [cloud-env] [web]
- **Connectors** in a routine are the user's own claude.ai connectors, all included by default. They must already be connected and authorized in claude.ai. A cloud session does not run an OAuth sign-in, and connector traffic goes through Anthropic's servers, outside the VM's allowlist. [routines] [mcp]
- **claude.ai custom connectors** use Streamable HTTP, or legacy HTTP+SSE, which is being deprecated. The server must be on the public internet. Anthropic connects from `160.79.104.0/21` and `153.61.208.0/20`. Authentication can be OAuth 2.0, with client registration by CIMD ("Claude's published identity", recommended), DCR, or a client id and optional secret the user enters. It can also be none (authless), or static request headers (beta, a limited set of organizations). The callback is `https://claude.ai/api/mcp/auth_callback`. Claude always sends S256 PKCE and refreshes tokens on a 401 and up to 5 minutes before expiry. [conn-auth] [conn-add] [conn-build] [ips]
- **MCP spec**: the current revision is **2026-07-28**. CIMD is a SHOULD, DCR is deprecated (MAY), and both PRM (RFC 9728) and the RFC 8707 `resource` parameter are MUST. Claude's connector docs claim support for the 2025-03-26, 2025-06-18 and 2025-11-25 authorization revisions. [mcp-auth] [mcp-reg] [conn-build]
- **Terms**: Pro, Max and Ultra fall under the Consumer Terms, which forbid "automated or non-human means" of access "except when you are accessing our Services via an Anthropic API Key or where we otherwise explicitly permit it". Anthropic documents the fire endpoint for alerting systems, CI and internal tools. Third-party developers may not route requests through Free, Pro, Max or Ultra credentials on behalf of their users, or collect or intermediate claude.ai credentials or session tokens. No source addresses a third-party service holding a user's routine token. [consumer-terms] [legal] [fire-api]

## A. Routines

### A1. What a routine is, how it is made, plans, limits

- A cloud scheduled task (formerly routine) is "a saved Claude Code configuration: a prompt, one or more repositories, and a set of connectors, packaged once and run automatically" on Anthropic-managed cloud infrastructure, or on an organization's self-hosted environment. [routines]
- It is in research preview: "Behavior, limits, and the API surface may change." [routines] The launch post is dated 2026-04-14. [blog]
- Plans: Pro, Max, Ultra, Team and Enterprise. [routines] The fire endpoint additionally needs Claude Code on the web to be enabled. [fire-api] Team and Enterprise Owners can turn routines off for the organization. Enterprise custom roles need the scheduled tasks permission. [routines]
- A routine can be created from:
  - the web at `claude.ai/code/routines`;
  - the Desktop app;
  - the CLI with `/schedule` (alias `/routines`), conversationally.

  All three write to the same cloud account. [routines]
- The CLI `/schedule` creates a schedule trigger and can add a GitHub trigger (Claude Code v2.1.225 or later). It cannot add an API trigger or manage its token: "You can't add an API trigger or manage its token from the CLI." [routines]
- `/schedule` needs a claude.ai subscription login. It is unavailable with a Console API key, a cloud provider, or inside a cloud session. [routines]
- No public API exists for creating routines or managing their tokens: "There is no public API for token management." [fire-api]
- A routine belongs to one claude.ai account and is not shared with teammates. Its runs count against that account's usage. Commits, PRs and connector actions appear as that user. [routines]
- Hourly limits, separate from subscription usage, with no overage on any of them [routines]:
  - scheduled runs, one-off runs included: 100 per hour per account (a run over the limit waits);
  - Run now, API fires and re-arming a one-off task: 30 per hour per routine, one shared count;
  - Run now and re-arming: 100 per hour per account;
  - API fires: 100 per hour per account, counted separately from Run now;
  - GitHub events: capped per routine and per account each hour, with excess events dropped; no numbers are given.
- A cron expression that runs more often than once an hour is rejected. [routines]
- Runs draw down subscription usage like interactive sessions. With usage credits turned on they can continue on metered overage; without them, further runs are rejected until the usage window resets. [routines]
- The launch post listed daily run caps: Pro 5, Max 15, Team and Enterprise 25 routines per day. [blog] The current routines page no longer mentions a daily cap, only the hourly limits above. Whether the daily cap still applies is unconfirmed.
- Concurrency: the History warnings include "You were at the limit for tasks Claude can work on at the same time" and an organization-level equivalent, so a concurrency limit exists. Its size is not documented. [routines] Cloud sessions share rate limits with all other Claude usage on the account. [web]
- No limit on the number of routines per account is documented.

### A2. Triggers and the API trigger

- The three triggers are Schedule (recurring or one-off), API (an HTTP POST with a bearer token) and GitHub (pull request, release and issue events, with filters). They can be combined. [routines]
- The Claude GitHub App must be installed on the repository for GitHub triggers. `/web-setup` doesn't install it. [routines]
- Setup: on the web, edit the routine, add an **API** trigger, copy the **Fire URL**, then **Generate token**. The token is shown once. It takes effect immediately. **Regenerate** rotates it; **Delete token** removes the API trigger. [routines]
- Endpoint: `POST https://api.anthropic.com/v1/claude_code/routines/{routine_id}/fire`. Despite the parameter's name, `routine_id` is prefixed `trig_`. [fire-api]
- Headers [fire-api]:
  - `Authorization: Bearer <token>`, where the token is per routine and prefixed `sk-ant-oat01-`;
  - `anthropic-version`, required, with "every version from `2023-06-01` on" accepted;
  - `Content-Type: application/json` when a body is sent.

  The `anthropic-beta: experimental-cc-routine-2026-04-01` header is accepted with or without. The routines page still shows the beta header in its example, and warns that breaking changes ship behind new dated beta headers, with the two most recent previous versions kept working. [routines] [fire-api]
- Token scope: "scoped to a single routine. A compromised token can only trigger that routine; it grants no read access, no access to other routines, and no access to account data." [fire-api]
- Body: optional. `text` is a string of at most 65,536 characters, freeform and not parsed (JSON arrives as a literal string). Unknown fields are ignored. [fire-api]
- The `text` is wrapped in a `<routine-fire-payload>` block that labels it untrusted data and tells Claude not to follow instructions inside it "unless the routine's own prompt says to". The saved prompt must reference the payload explicitly. [routines]
- The saved prompt itself is treated as the session's assignment. It "can't act as approval or consent for actions during the run". [routines]
- Response: `200` with `{"type":"routine_fire","claude_code_session_id":"session_...","claude_code_session_url":"https://claude.ai/code/session_..."}`. The call returns once the session is created; it does not stream or wait for completion. [fire-api]
- Errors [fire-api]:
  - 400 for a bad version header, text over the limit, or a paused routine;
  - 401 for a missing or wrong token;
  - 403 when the account has no access;
  - 404 for an unknown routine;
  - 429 with `Retry-After`;
  - 500;
  - 503, where the Claude Platform would return 529.
- There is no idempotency key: "If a webhook caller retries, the endpoint creates multiple sessions." [fire-api]
- The endpoint is "available to claude.ai users only and is not part of the Claude Platform API surface". It has no SDK support. Usage is billed to the Claude Code subscription. [routines] [fire-api]

### A3. What a routine fixes

- Name and prompt. [routines]
- Repositories: one or more GitHub repositories, cloned fresh on every run. The run starts from the default branch "unless your prompt specifies otherwise". A GitHub PR trigger on the first repository starts from the PR's head commit. [routines]
- Cloud environment: network access, environment variables and setup script. [routines]
- Model and effort level, picked in the prompt box's model selector "for Claude to use on every run". [routines]
- Connectors: all connected connectors are included by default and can be removed. [routines]
- Triggers. [routines]
- Permission mode is not chosen. A run on Anthropic's cloud starts in auto mode, where a classifier approves or blocks actions, unless auto mode is unavailable; then the run keeps the mode it launched in. A run still stops for an answer on actions that prompt even in auto mode (such as ask rules) and after repeated blocks. The prompt is answered by opening the run's session. [routines]
- Per-fire overrides: none documented. The body has only `text` and unknown fields are ignored, so the model, repository and branch can't be changed per fire. Only the prompt can ask for another branch. [fire-api] [routines]
- A paused GitHub connection skips runs for up to 72 hours, after which the routine turns off. [routines]

### A4. The cloud environment

- VM: a fresh Ubuntu 24.04 x86_64 VM per session, with about 4 vCPU, 16 GB of RAM and 30 GB of disk. It has no shell access for the user. Docker, PostgreSQL and Redis are available. [cloud-env]
- Network levels [cloud-env]:
  - **None**: no outbound access through the session network;
  - **Limited**: the default allowlist while "Allow package managers" is checked, plus the domains listed (with `*.` wildcards);
  - **Full**: any domain.

  The older "Trusted" and "Custom" settings map onto Limited. The default environment is Limited with package managers allowed. Changes apply to running sessions within about a minute. [cloud-env]
- An arbitrary public HTTPS host, such as a Sofa server, is reachable under Full, or under Limited once its domain is listed. A blocked host fails with an error such as a 403 or `ENOTFOUND`. [cloud-env] [routines] No organization-level allowlist exists; each environment has its own, and an organization can share an environment. [cloud-env]
- Always reachable whatever the level [cloud-env]:
  - GitHub, through its own proxy;
  - enabled MCP connectors, through Anthropic's servers;
  - the hosts named on network secrets;
  - the Anthropic API, for Claude Code itself.
- All outbound traffic passes a security proxy, and some package managers (Bun, for example) don't work behind it. [cloud-env]
- Environment variables use `.env` format and are readable by anyone who uses the environment. `OTEL_*` variables are not passed to commands. The setup script runs before the variables are set. [cloud-env]
- Network secrets (Pro, Max, Ultra, Team and Enterprise) [cloud-env]:
  - a key stored on the environment that the agent proxy attaches as a header to requests for the listed hosts, so the key never enters the VM;
  - never attached to GitHub, `api.anthropic.com`, the public package registries, setup-script requests or telemetry.
- Setup script [cloud-env]:
  - runs as root before Claude Code launches;
  - must exit 0;
  - its result is cached as a filesystem snapshot if it finishes in about 5 minutes;
  - the cache is rebuilt when the script or allowed hosts change, or after about 7 days;
  - files up to 64 KB can be loaded.
- Repository configuration in a session with one repository [cloud-env] [settings]:
  - **applies**: `CLAUDE.md`, `.claude/settings.json` hooks and permission rules, `.mcp.json`, `.claude/rules`, skills, agents and commands;
  - **does not apply** in a session with several repositories (only `enabledPlugins` and `extraKnownMarketplaces` are read) or in Project threads;
  - **does not apply** from user-level `~/.claude` either.
- Hooks: Claude Code "fires the same hook events wherever it runs", cloud sessions included, so a repository Stop or PostToolUse hook runs in a single-repository routine session. [hooks] [cloud-env]
- Hook mechanics [hooks]:
  - Stop hooks receive `last_assistant_message`;
  - HTTP hooks (`type: "http"`) POST the event JSON to a URL;
  - the `CLAUDE_CODE_REMOTE=true` variable distinguishes cloud from local;
  - `CLAUDE_CODE_REMOTE_SESSION_ID` holds the session id, in `cse_` form. [cloud-env]
- Time limits [cloud-env] [web]:
  - foreground commands get 2 minutes by default and up to 10, then move to the background for up to 30 more;
  - SessionStart hooks get 600 seconds by default;
  - an idle VM pauses after a few minutes and can later be reclaimed, and reopening the session provisions a new VM with the conversation restored.

  No maximum session duration is documented.
- Git and GitHub [routines] [cloud-env]:
  - Claude pushes to a `claude/`-prefixed branch "unless your prompt directs it to push to another branch";
  - the proxy "doesn't limit which branches a push can update", so branches are guarded with GitHub branch protection or rulesets, which apply to the connected GitHub identity;
  - the proxy rejects branch deletions and non-branch pushes such as tags;
  - it serves only repositories attached to the session (others get a 403);
  - it rejects every GraphQL request, so `gh pr` and `gh issue` fail while `gh api repos/...` over REST works;
  - `GH_TOKEN` and `GITHUB_TOKEN` read `proxy-injected` unless set by the user.
- GitHub access comes through the Claude GitHub App (public repositories, plus private ones it is installed on) or `/web-setup` (the user's `gh` token). [web]
- Commits carry a `Claude-Session: <url>` trailer and PR bodies carry the session URL, unless `attribution.sessionUrl` is false. [cloud-env]

### A5. Observing and controlling a session

- The fire response gives the session id and URL, nothing more. [fire-api]
- Routine History shows each run as Succeeded, Failed or Cancelled. These describe how the session ended, not whether the work was done. [routines]
- `/schedule` in the CLI can list runs and read a run's log (v2.1.227 or later). This is conversational, not an API. [routines]
- No documented status API, session-end webhook or transcript API exists for Claude Code cloud sessions. The Enterprise-only Compliance API excludes them: "Claude Code cloud sessions (including Claude Code cloud scheduled tasks) ... are not remote sessions ... the remote session endpoints return Cowork and Claude Tag sessions only." [compliance] The Managed Agents `/v1/sessions` API is a different product (Claude Platform). No source says it covers claude.ai/code sessions.
- Follow-ups: `claude -p "msg" --cloud <session-id> --output-format json` queues a message into a running cloud session and returns `{ok, session_id, url}`. It authenticates with a claude.ai OAuth login, not an API key. [web] [selfhosted-test]
- The scope `user:sessions:claude_code` that controls cloud sessions is capped at 30 days, and no long-lived CI token covers it. [selfhosted-test]
- Anthropic's own CI recipe reads replies back through a Stop hook that POSTs `last_assistant_message` to an endpoint the caller controls. The recipe is written for self-hosted runners, where the hook is seeded from the runner host. [selfhosted-test] In an Anthropic-hosted single-repository session the same hook would have to come from the repository's `.claude/settings.json`, with the endpoint's host allowed by the environment's network level. [cloud-env]
- Stopping: archiving or deleting a session is documented only in the UI. An archived session can't take new messages, and archiving a run makes it Cancelled. [web] [routines] No API to stop or archive a session is documented.
- Cross-session messaging can reach the user's cloud sessions from a local session connected to Remote Control. A cloud session can't reply through `SendMessage`; its answer is read in its transcript. [xsession]

### A6. Connectors in routines

- "Connectors are the claude.ai integrations on your account." Locally added `claude mcp add` servers don't appear. A single-repository routine can instead declare a server in a committed `.mcp.json`. [routines]
- In cloud sessions, the cloud host passes the connectors in. "Claude Code doesn't run a sign-in flow, because the session's proxy authenticates to the connector with the authorization you granted in claude.ai. When a connector there needs authorizing again, reconnect it at claude.ai/customize/connectors." [mcp]
- So each connector must first be added and authorized interactively by the user in claude.ai. On Team and Enterprise, an Owner adds the connector and each member then clicks **Connect** with their own account. [conn-add] [mcp]
- Connector traffic does not need allowlist entries. [routines] [cloud-env]
- A session waiting for a connector tool approval or an MCP sign-in counts as idle and can expire. [web]

## B. claude.ai custom (remote) MCP connectors

### B1. Transport and network

- Transports: Streamable HTTP is recommended. The legacy HTTP+SSE transport is still supported "which is being deprecated". A URL ending in `/sse` selects SSE. [conn-build] [conn-add]
- The server URL is an HTTPS address. [conn-add] It has to be reachable from the public internet; private-network servers need MCP tunnels. [conn-add] [search: support article 11175166]
- Anthropic's outbound IPs, used for example for MCP tool calls: `160.79.104.0/21` and `153.61.208.0/20` (IPv4). These "will not change without notice". [ips] The connector auth page cites only `160.79.104.0/21`. [conn-auth]
- The authorization server's discovery endpoints must also be reachable from the same range. [conn-auth]
- Limits on claude.ai and Desktop: about 150,000 characters per tool result and 240 seconds per tool call. Resource subscriptions and sampling are not supported. [conn-build]
- Custom connectors can be added on Free (one connector), Pro, Max, Ultra, Team and Enterprise. On Team and Enterprise, an Owner adds them. [conn-add]

### B2. Authentication

- Supported types [conn-auth]:
  - `oauth_dcr` (RFC 7591);
  - `oauth_cimd`;
  - `oauth_anthropic_creds` (directory listings);
  - `custom_connection` (contact Anthropic);
  - `static_headers` (beta, a limited set of organizations);
  - `none` (authless, "Supported by default").
- Custom connector dialog [conn-add]:
  - **Authentication**: Sign in now, Sign in when needed, or No sign-in.
  - **OAuth client**: "Use Claude's published identity" (a CIMD that Anthropic hosts, recommended), "Register automatically" (DCR), or "Use your own OAuth client" (a client id, with a secret only if the authorization server requires one).
  - Authentication settings can't be changed after adding; the connector is removed and re-added.
- Static bearer: the **Request headers** section takes up to four headers, such as `authorization`, `x-api-key` or `x-auth-token`. Values are sent exactly as entered, so `Bearer ` must be included. Custom header names need Anthropic's approval. [conn-add]
- This is beta, for a limited set of organizations; without access the section isn't shown. For an API key, the dialog says to choose No sign-in and add the key under Request headers. The credential is the organization's, not a person's. [conn-add] [conn-auth]
- CIMD selection: Claude uses CIMD only when the authorization server metadata advertises `"client_id_metadata_document_supported": true` and `"none"` in `token_endpoint_auth_methods_supported`. Otherwise it falls back to DCR. With `private_key_jwt` listed, it can present a confidential-client document. [conn-auth]
- Discovery [conn-auth]:
  - a `401` with `WWW-Authenticate: Bearer resource_metadata="..."` is required, and the header is ignored on a 200;
  - the RFC 9728 document's `resource` must equal the server URL exactly;
  - only the first `authorization_servers` entry is used;
  - the authorization server serves RFC 8414 or OIDC Discovery metadata;
  - the fallback probes `/.well-known/oauth-protected-resource/<path>` and then the root.
- PKCE: S256 is always sent, and `code_challenge_methods_supported: ["S256"]` is expected. [conn-auth]
- Scopes [conn-auth]:
  - the `scope` from the 401 challenge is used, or else the PRM `scopes_supported`;
  - `offline_access` is appended when the authorization server lists it.
- Redirect URIs [conn-auth]:
  - hosted apps (claude.ai, Desktop, mobile, Cowork) use exactly `https://claude.ai/api/mcp/auth_callback`;
  - Claude Code uses a loopback `http://localhost:<port>/callback` or `http://127.0.0.1:<port>/callback` on an ephemeral port, to be matched with the port ignored;
  - Claude Code's CIMD is at `https://claude.ai/oauth/claude-code-client-metadata`.
- Tokens [conn-auth]:
  - refreshed reactively on a 401 and proactively up to 5 minutes before expiry;
  - an invalid refresh token gets `invalid_grant`;
  - refresh tokens are rotated for public clients (DCR and CIMD);
  - the token endpoint must accept `application/x-www-form-urlencoded`;
  - Claude waits 10 seconds on discovery, registration and token endpoints, and 30 seconds on refresh;
  - the `client_credentials` grant is not supported.
- Authorization spec revisions followed: 2025-03-26, 2025-06-18 and 2025-11-25. [conn-build]

### B3. MCP specification, current revision

- The current ("latest") revision is **2026-07-28**. Its pages link to `/specification/2026-07-28/...`, and its examples use `MCP-Protocol-Version: 2026-07-28`. [mcp-auth] Claude Code negotiates revision 2026-07-28 with servers that support it, claude.ai connectors included. [mcp]
- Main requirements of the 2026-07-28 authorization spec [mcp-auth] [mcp-reg] [mcp-sec]:
  - the authorization server MUST implement OAuth 2.1;
  - CIMD SHOULD be supported;
  - DCR MAY be supported and is "deprecated", kept for at least twelve months;
  - the MCP server MUST implement RFC 9728 PRM, and the client MUST use it;
  - the authorization server MUST offer RFC 8414 or OIDC Discovery;
  - clients MUST implement RFC 8707 and send `resource` (the canonical server URI) in both authorization and token requests;
  - servers MUST validate the token audience and MUST NOT pass tokens through;
  - clients MUST use PKCE S256 and refuse when `code_challenge_methods_supported` is absent;
  - authorization server endpoints MUST be HTTPS, and redirect URIs localhost or HTTPS;
  - the authorization server MUST rotate refresh tokens for public clients;
  - RFC 9207 `iss` validation;
  - insufficient scope gets a 403 with `error="insufficient_scope"`, and clients step up.
- Client registration priority (SHOULD) [mcp-reg]:
  1. pre-registered client;
  2. CIMD if `client_id_metadata_document_supported`;
  3. DCR if `registration_endpoint`;
  4. ask the user.
- CIMD requirements [mcp-reg]:
  - the `client_id` is an HTTPS URL with a path;
  - the document contains at least `client_id`, `client_name` and `redirect_uris`;
  - the authorization server validates that `client_id` matches the URL and checks the redirect URIs.

## C. Terms

- Terms that apply to Claude Code: Commercial Terms for Team, Enterprise and API users; Consumer Terms for Free, Pro, Max and Ultra. [legal]
- The Consumer Terms (effective 2025-10-08, the version served here names Anthropic Ireland, Limited) forbid "Except when you are accessing our Services via an Anthropic API Key or where we otherwise explicitly permit it, to access the Services through automated or non-human means, whether through a bot, script, or otherwise". [consumer-terms]
- The same terms forbid sharing "Account login information, Anthropic API key, or Account credentials with anyone else or make your Account available to anyone else", and reselling the Services. [consumer-terms]
- The Claude Code legal page [legal]:
  - OAuth authentication is "designed to support ordinary use of Claude Code and other native Anthropic applications";
  - developers building products "should use API key authentication";
  - "Anthropic does not permit third-party developers to offer Claude.ai login into their own applications, or to route requests through Free, Pro, Max, or Ultra plan credentials on behalf of their users";
  - "developers may not collect, store, or intermediate Claude.ai credentials or session tokens — sign-in to a Claude account must complete through Anthropic's own flow";
  - advertised Pro, Max and Ultra limits "assume ordinary, individual usage of Claude Code and the Agent SDK".
- Relevant to Sofa [fire-api] [routines]:
  - Anthropic documents the fire endpoint for exactly this kind of caller: "alerting systems, CI pipelines, and internal tools that need to start a Claude Code session programmatically";
  - the routine token is a per-routine trigger token, not a login credential ("grants no read access ... no access to account data");
  - usage is billed to the routine owner's subscription;
  - the docs show the token being stored in a third party's secret store, such as "your alerting tool's secret store" or GitHub Actions secrets.

## Not confirmed

- Whether the April 2026 daily caps (Pro 5, Max 15, Team and Enterprise 25 runs per day) still apply. The current docs list only hourly limits.
- How many routine sessions may run at once per account or per organization. A limit exists but its size is not stated.
- Any limit on the number of routines per account, and the per-routine and per-account GitHub event caps.
- A maximum session duration or wall-clock limit for a routine run, beyond idle pause and reclaim.
- Whether HTTP hooks, and other requests that Claude Code itself makes from the VM, go through the environment's network allowlist like commands do. A Stop hook POSTing to Sofa likely needs Sofa's host allowed or Full access, but this is not stated.
- Any API to list, poll, stop or archive Claude Code cloud sessions, any session-end webhook, or transcript export for them. None is documented, and the Compliance API excludes them.
- Whether a routine's model can be changed per fire. No field exists and unknown fields are ignored, so it is effectively no.
- The URL of the Client ID Metadata Document that the hosted Claude apps use ("Claude's published identity"). Only Claude Code's CIMD URL is published.
- Whether request-header (static bearer) authentication is available to a given Pro, Max or Team account. It is beta for "a limited set of organizations".
- Whether claude.ai's connector client already implements the 2026-07-28 authorization revision. The connector docs name only revisions up to 2025-11-25, while Claude Code negotiates 2026-07-28.
- Whether the "explicitly permit it" exception in the Consumer Terms covers a third-party service, such as Sofa, firing a user's routine with a token the user gave it. No source addresses this directly. The Usage Policy (AUP) was not read for this point.
- The US-region Consumer Terms text. The version fetched was the Anthropic Ireland one.
- The Commercial Terms' wording on automation. Not read.

## Sources

- [routines]: https://code.claude.com/docs/en/routines
- [fire-api]: https://platform.claude.com/docs/en/api/claude-code/routines-fire
- [blog]: https://claude.com/blog/introducing-routines-in-claude-code (2026-04-14)
- [web]: https://code.claude.com/docs/en/claude-code-on-the-web
- [cloud-env]: https://code.claude.com/docs/en/cloud-environments
- [settings]: https://code.claude.com/docs/en/settings (section "Settings in cloud sessions")
- [hooks]: https://code.claude.com/docs/en/hooks
- [mcp]: https://code.claude.com/docs/en/mcp (sections "Use MCP servers from claude.ai", "How connectors reach Claude Code", "Authenticate with remote MCP servers")
- [selfhosted-test]: https://code.claude.com/docs/en/self-hosted-environments-testing
- [xsession]: https://code.claude.com/docs/en/cross-session-messaging
- [compliance]: https://platform.claude.com/docs/en/manage-claude/compliance-sessions
- [conn-auth]: https://claude.com/docs/connectors/building/authentication
- [conn-build]: https://claude.com/docs/connectors/building
- [conn-add]: https://claude.com/docs/connectors/custom/remote-mcp
- [ips]: https://platform.claude.com/docs/en/api/ip-addresses
- [mcp-auth]: https://modelcontextprotocol.io/specification/latest/basic/authorization (revision 2026-07-28)
- [mcp-reg]: https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization/client-registration
- [mcp-sec]: https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization/security-considerations
- [legal]: https://code.claude.com/docs/en/legal-and-compliance
- [consumer-terms]: https://www.anthropic.com/legal/consumer-terms (effective 2025-10-08)
- [search: support article 11175166]: https://support.claude.com/en/articles/11175166-get-started-with-custom-connectors-using-remote-mcp (seen only in a search summary, not fetched)
