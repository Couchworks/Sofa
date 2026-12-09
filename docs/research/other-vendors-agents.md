# Other vendors' coding agents as Sofa Runners

Research for planning milestone 6a: which first-party coding agents of vendors other than Anthropic could run a Run in a Worker, behind the same Runner and Worker seam as Claude Code (ADR 0008). All sources were read on 2026-12-08.

Versions read:

- **OpenAI Codex CLI**: latest stable release `0.174.0` (2026-12-04), and source on `main` at commit `40ab6ca` (2026-12-08); alphas of `0.176.0` were published the same day. [codex-releases]
- **Google Gemini CLI**: latest stable release `v0.72.1` (2026-12-07), and source and docs on `main` at commit `47337ee` (2026-12-08), whose `package.json` says `0.73.0-nightly`. [gemini-releases]

OpenAI's Codex docs moved during 2026: every `developers.openai.com/codex/...` URL now answers 308 to `learn.chatgpt.com/docs/...`. Both are given where they differ. Gemini CLI's docs are read from the repository's `docs/` folder, which geminicli.com publishes.

Where a claim comes from source code rather than documentation, it is marked **(source)**. Source behaviour can change between releases without notice.

## What Sofa relies on in Claude Code today

These are the capabilities each candidate has to replace. They come from `src/Sofa.Execution/Workers/WorkerCommand.cs` and the ADRs.

- One prompt, run to completion: `claude -p "$SOFA_BRIEF"`, with stdin closed.
- A JSONL transcript (`--output-format stream-json --verbose`). Its last `result` line carries turns, duration, cost and tokens per model (ADR 0095).
- A remote MCP server, Sofa's Agent Gateway, reached over HTTP with `Authorization: Bearer <run token>`. It is set from a generated file (`--mcp-config … --strict-mcp-config`), and the browser is added as a stdio MCP server for a Showcase.
- Tool rules: `--allowedTools` per Sandbox, and `--disallowedTools` for the never-reachable paths. Those are `/claude/**` (the sign-in), `/proc/**`, `.git/` and `.claude/` writes, and `git diff --no-index` (ADR 0046). Git is allowed only as named commands matched by their start (ADR 0051).
- The model per Run (`--model`), an extra writable directory (`--add-dir /work`), and no session files (`--no-session-persistence`).
- Credentials: an API key in the environment, or a subscription's sign-in on a per-Runner volume. The User signs in on the box through the vendor's own flow (`sofa runner login`, ADR 0033), and Sofa never reads the volume (ADR 0009).
- Network: the egress relay passes TLS by SNI, and only to allow-listed names. Workers reach those names through `--add-host`, with no proxy variables (ADR 0045).

---

## 1. OpenAI Codex CLI (`codex exec`)

### 1.1 Headless mode and exit behaviour

- `codex exec "<prompt>"` runs Codex without its TUI. "Progress goes to stderr and only the final agent message goes to stdout". `codex exec -` reads the whole prompt from stdin. When stdin is piped and a prompt argument is also given, the piped content is appended as extra context. [codex-noninteractive] [codex-exec-cli]
- `--ephemeral` skips writing session rollout files, which matches `--no-session-persistence`. [codex-noninteractive] [codex-exec-cli]
- Codex normally refuses to run outside a Git repository; `--skip-git-repo-check` overrides that. [codex-noninteractive]
- Other useful flags: `-C/--cd DIR`, `--add-dir DIR` (more writable roots), `-m/--model`, `-s/--sandbox`, `--ignore-user-config`, `--ignore-rules`, `--strict-config` (fail on unknown config keys), `--output-schema FILE`, and `-o/--output-last-message FILE`. Any config key can also be set with `-c key=value`. [codex-exec-cli] [codex-shared-cli]
- **Exit codes**: the docs give no exit-code table. In the source, `codex exec` exits 1 on config and bootstrap errors, and "Track[s] whether a fatal error was reported by the server so we can exit with a non-zero status for automation-friendly signaling" **(source)**. An MCP server marked `required = true` that fails to start makes `codex exec` exit with an error. [codex-exec-lib] [codex-noninteractive]

### 1.2 Machine-readable transcript

- `--json` turns stdout into JSONL. **(source)** defines these event types: `thread.started {thread_id}`, `turn.started {}`, `turn.completed {usage}`, `turn.failed {error:{message}}`, `item.started` / `item.updated` / `item.completed {item}`, and `error {message}`. [codex-exec-events]
- Item types **(source)**:
  - `agent_message {text, phase?}`
  - `reasoning {text}`
  - `command_execution {command, aggregated_output, exit_code, status: in_progress|completed|failed|declined}`
  - `file_change {changes:[{path, kind: add|delete|update}], status}`
  - `mcp_tool_call {server, tool, arguments, result{content, structured_content, _meta}, error, status}`
  - `collab_tool_call` (subagents)
  - `web_search`
  - `todo_list`
  - `error`

  [codex-exec-events]
- **Figures**: `turn.completed.usage` has `input_tokens`, `cached_input_tokens`, `cache_write_input_tokens`, `output_tokens` and `reasoning_output_tokens`. [codex-exec-events] The JSONL processor fills it from the thread's latest *total* token usage, so it is cumulative for the thread **(source)**. [codex-jsonl-processor]
  - There is **no cost, no duration, no turn count and no per-model breakdown**. The documentation itself says the page "has no cost, duration, or turn-count fields". [codex-noninteractive]
  - No event names the model; `thread.started` carries only `thread_id`. [codex-exec-events]
  - Sofa would time the Run itself, take the model it passed, and price the tokens from its own table.
  - Whether `usage` includes subagents (`collab_tool_call`) is not documented.
- A Codex "turn" is one user prompt with all its tool calls, so a single `codex exec` is one turn. The equivalent of Claude Code's `num_turns` would be a count of items.

### 1.3 MCP client

- Codex supports stdio servers and Streamable HTTP servers ("accessed at an address"). They are configured in `config.toml` under `[mcp_servers.<name>]`. [codex-mcp]
- Keys for an HTTP server:
  - `url`
  - `bearer_token_env_var`: the "Environment variable name for a bearer token to send in `Authorization`"
  - `http_headers` (static values)
  - `env_http_headers` (header name to environment variable name)
  - `enabled_tools` / `disabled_tools`
  - `required`
  - `startup_timeout_sec` (default 10)
  - `tool_timeout_sec` (default 60)
  - `default_tools_approval_mode` and per-tool `tools.<tool>.approval_mode`, each `auto|prompt|writes|approve`

  [codex-mcp] [codex-config-schema]
- So Sofa's run token can go in an environment variable named by `bearer_token_env_var`, or into a generated config. Config can be given as a file in a per-Run `CODEX_HOME`, or as `-c mcp_servers.sofa.url=…` overrides. [codex-shared-cli]
- **Unlike Sofa's `unset SOFA_RUN_TOKEN`**, a variable named by `bearer_token_env_var` has to stay in Codex's environment, where every subprocess inherits it unless `shell_environment_policy` removes it (see 1.4). Writing the token into a generated `config.toml` instead puts it in a file the agent could read.
- Project-defined MCP servers and project `.codex/` config load "only for trusted projects". `codex exec` treats a project as untrusted unless `--trust` is given. That is safer than Claude Code by default: a Repository can't add servers. [codex-noninteractive]
- The default tool approval is `auto` **(source)**. How `prompt`-mode MCP tools behave under `approval_policy = never` in `exec` is not documented; set Sofa's servers to `approve` explicitly. [codex-mcp-types]

### 1.4 Permissions, sandbox, approvals

- **Sandbox modes**: `read-only` (the default for `codex exec`), `workspace-write` and `danger-full-access`. [codex-noninteractive] [codex-sandboxing]
- **Approval policies**: `on-request`, `never` and `granular`. `untrusted` was retired in CLI 0.149.0. `--full-auto` "is no longer supported", replaced by `--sandbox workspace-write` or `--approve-for-me`, which routes approvals through automatic model review. [codex-approvals] [codex-help-plan] [codex-noninteractive]
- Fully non-interactive runs use `--sandbox <mode> --ask-for-approval never`. `--dangerously-bypass-approvals-and-sandbox` ("EXTREMELY DANGEROUS. Intended solely for running in environments that are externally sandboxed") turns off both. [codex-approvals] [codex-shared-cli]
- **Linux sandbox**: bubblewrap for filesystem and namespace isolation, plus seccomp. Landlock remains only as a "legacy" path. It needs `bwrap` on `PATH` (or the bundled one) and unprivileged user namespaces. [codex-linux-sandbox] [codex-sandboxing]
- **Inside Docker**: OpenAI says the sandbox "may not work if the host or container configuration blocks the namespace" operations it needs. In that case, "configure the container for isolation, then run Codex with `--sandbox danger-full-access` inside it". [codex-approvals] This is the same wall ADR 0046 hit with Claude Code's bubblewrap. A Sofa Worker would run Codex in `danger-full-access` and rely on the container and the egress relay.
- **Command rules ("execpolicy")**: Starlark `prefix_rule(pattern=[…], decision=allow|prompt|forbidden)` in `rules/*.rules` under each config layer (`~/.codex/rules/`). Project rules load only when the project is trusted. When several rules match, the most restrictive decision wins. [codex-rules] [codex-execpolicy-readme]
  - The rules decide "which commands Codex can run *outside* the sandbox". `allow` lets the command bypass the sandbox. [codex-rules] [codex-exec-policy-src]
  - Under `approval_policy = never`, a `prompt` decision becomes `Forbidden` **(source)**. [codex-exec-policy-src]
  - A linear chain joined by `&&`, `||`, `;` or `|` is split and each part checked. Scripts with redirection, substitution, variables, globs or control flow are checked whole as `bash -lc "<script>"`. [codex-rules]
  - Rules are "experimental and may change". [codex-rules]
- **The gap for Sofa: no deny-by-default allowlist.** Claude Code's `--allowedTools` refuses whatever isn't listed. Codex's boundary is the sandbox: a command no rule matches runs under the sandbox and approval policy. With `danger-full-access` (as in Docker), nothing confines it, so only `forbidden` prefixes block anything.
  - No documented setting makes unmatched commands forbidden.
  - There are no path-based rules like Claude Code's `Read(/claude/**)` outside the sandbox. A Codex Run in a Worker could `cat $CODEX_HOME/auth.json`.
- **Protected paths** (only when the sandbox is active): `.git`, `.agents`, `.codex` and `.aws` are read-only inside writable roots. [codex-approvals]
- **Environment scrubbing** (`shell_environment_policy`): `inherit = all|core|none`, `include_only`/`exclude` patterns, and `set`. With `ignore_default_excludes = false`, any variable matching `*KEY*`, `*SECRET*` or `*TOKEN*` is removed from what commands see. The default is `ignore_default_excludes = true`, so out of the box **nothing is scrubbed** **(source)**. [codex-config-schema] [codex-env-policy-src] [codex-env-policy-default-src]
  - Setting it to `false` would keep `CODEX_API_KEY` and `GH_TOKEN` out of commands without bubblewrap. That goes further than Claude Code allows today (ADR 0046's rejected option). `/proc/<codex pid>/environ` is still readable without a sandbox.

### 1.5 Network

- Codex's HTTP client honours `HTTPS_PROXY` and a custom CA from `CODEX_CA_CERTIFICATE`, falling back to `SSL_CERT_FILE` **(source)**. [codex-custom-ca] Sofa's relay passes TLS through by SNI, so neither is needed: `--add-host` per name works as it does for Claude Code.
- Hosts **(source)**:
  - API key: `https://api.openai.com/v1`.
  - ChatGPT sign-in: `https://chatgpt.com/backend-api/codex` (Responses over HTTPS, and WebSockets on the same host).
  - Sign-in and token refresh: `https://auth.openai.com` (`/oauth/token`, `/deviceauth/*`).

  [codex-auth-server] [codex-device-auth] [codex-chatgpt-base]
- A complete list of hosts a run touches (telemetry, feature flags, model list, update checks) is not documented. It should be read off the relay's log in a trial.

### 1.6 Authentication

- **API key**: `CODEX_API_KEY` "can be set inline for a single run" with `codex exec`. `printenv OPENAI_API_KEY | codex login --with-api-key` stores one in `auth.json`. OpenAI warns against setting either variable for a job "that run[s] repository-controlled code". [codex-noninteractive] [codex-login-cli]
- **ChatGPT plan sign-in**:
  - Browser flow with a localhost callback on port 1455.
  - Device code, `codex login --device-auth` (beta). It has to be enabled first "in your ChatGPT security settings (personal account)" or by a workspace admin.
  - Fallbacks: copy `~/.codex/auth.json` from another machine, or forward port 1455 over SSH.
  - `codex login status` reports the state.

  [codex-auth] [codex-login-cli] Device code fits `sofa runner login` (ADR 0033): a throwaway container on the Runner's volume runs `codex login --device-auth`.
- **Storage**: `cli_auth_credentials_store = file|keyring|auto|ephemeral`. `file` writes `auth.json` under `CODEX_HOME`, which defaults to `~/.codex`. In a container with no keyring, `auto` falls back to the file. [codex-auth] So the Runner's volume would be mounted as `CODEX_HOME`.
- **Refresh**: "Codex refreshes tokens automatically during use before they expire". The CI guide adds that if `last_refresh` is older than about 8 days, Codex refreshes before the run and writes the new tokens back to `auth.json`. A 401 triggers refresh-and-retry. [codex-auth] [codex-ci-auth]
- **Concurrency risk**: "Do not share the same file across concurrent jobs or multiple machines". Refresh can break if "another machine or concurrent job rotated the token first", and the refresh-token-reused error says to sign in again. [codex-ci-auth] [codex-auth-manager] **A Codex subscription Runner should run one Run at a time on its volume**, or concurrent Runs risk logging it out.
- `forced_login_method` and `forced_chatgpt_workspace_id` restrict which sign-in is accepted. [codex-auth]

### 1.7 Terms

- **ChatGPT plans include Codex**: "Codex is included across ChatGPT plans, including Free and Go". Usage "counts toward your normal Codex usage limits". [codex-help-plan]
- **Automation with a ChatGPT sign-in is documented by OpenAI itself**, with limits:
  - "API keys are still the recommended default for automation". ChatGPT access tokens "are intended for trusted scripts, schedulers, and private CI runners". [codex-auth]
  - The CI/CD guide applies when "The runner is trusted private infrastructure" and "Only one machine or serialized job stream uses a given copy". It says "Do not use this workflow for public or open-source repositories". [codex-ci-auth]
  - That is a closer fit for a personal Runner on the User's own Worker than anything Anthropic documents, provided Runs are serialized and the Repositories are private.
- **OpenAI Terms of Use** (consumer, updated 2026-01-16): "You may not share your account credentials or make your account available to anyone else". Among the prohibited uses is "Automatically or programmatically extracting data or Output". [openai-tou] The extraction clause is about scraping; Codex's own docs endorse scripted `codex exec` on a ChatGPT sign-in. Personal Runners stay personal, as ADR 0009 already requires.
- **API keys for a team** fall under the Services Agreement (effective 2026-01-01). [openai-services]
  - "Customer will not share Account access credentials or individual login credentials between multiple users". "End User Accounts may only be provisioned to, registered for, and used by, a single End User". Customers may not "buy, sell, or transfer API keys from, to, or with a third party".
  - The Agreement also grants the right to "make Customer Applications available to End Users".
  - A Team's own key used by the Team's own Sofa, for its members, reads as a Customer Application used by the Customer's End Users. Whether a shared API key counts as "Account access credentials shared between multiple users" is not addressed. See "Couldn't confirm".

### 1.8 Models

- Models listed for Codex on 2026-12-08: GPT-6.2 Astra, GPT-6.2 Sol, GPT-6 Astra, GPT-6.1 Sol, GPT-6.1 Terra and GPT-6 Luna. OpenAI recommends Astra for demanding work and Sol for everyday tasks. [codex-models]
- The model is chosen per run with `codex exec -m <model>` or `-c model=…`. Reasoning effort is a separate setting. [codex-models] [codex-shared-cli]
- With an API key, "model availability follows your API organization and project". With a ChatGPT sign-in, it follows the plan. [codex-models]

### 1.9 Instructions and the brief

- `AGENTS.md`:
  - Global scope: `AGENTS.override.md`, or else `AGENTS.md`, in `CODEX_HOME`.
  - Project scope: one file per directory from the Git root down to the working directory, preferring `AGENTS.override.md`, then any `project_doc_fallback_filenames`.
  - Total size is capped by `project_doc_max_bytes` (32 KiB by default).
  - No documented switch turns it off.

  [codex-agents-md] [codex-config-schema]
- The brief goes in as the prompt argument, or on stdin with `-`. Codex also has `developer_instructions` ("inserted as a `developer` role message") and `model_instructions_file`, which replaces the built-in instructions and which users are "STRONGLY DISCOURAGED from using". [codex-config-schema] `developer_instructions` is the closest match to Sofa keeping the Sandbox rules out of the user prompt.

### 1.10 How it differs from Claude Code as a Sofa Runner

- **No cost, duration or turns in the transcript**: Sofa computes cost from tokens with its own price table, and times the Run itself (ADR 0095's "Another vendor's Runner fills the same figures from what its own agent reports" needs that addition).
- **No deny-by-default tool allowlist** in a container where the bubblewrap sandbox can't run. A read-only Sandbox (Triage, Review) can't be enforced by Codex in `danger-full-access`. Sofa would need the container itself to be read-only for those Runs, or a sandbox that works in the container.
- **The subscription sign-in can be read** by the agent's commands in `danger-full-access`. Claude Code's `Read(/claude/**)` rule has no Codex equivalent outside the sandbox.
- **One Run at a time per subscription volume**, because of refresh-token rotation.
- **Transcript conversion**: the item types map cleanly onto Claude Code's tool use and result. `mcp_tool_call` carries server, tool, arguments and result.
- **Better than Claude Code**: Repository config and MCP servers are ignored unless trusted. `shell_environment_policy` can scrub secrets from commands. OpenAI documents headless ChatGPT sign-in for private runners.

### 1.11 A custom base URL, models and other hosts

A second reading, of `openai/codex` at `main` commit `0471024` and the Codex docs' `.md` pages on 2026-12-08, to see whether an API key can stay outside the Worker.

- **Overriding the built-in provider**: a top-level `openai_base_url = "https://…/v1"` keeps everything else built in: OpenAI's auth, WebSockets (`supports_websockets = true`), remote compaction v2 and internal metadata. A forwarder in front of it would have to carry the WebSocket transport too. `[model_providers.openai]` can't be redefined for this; it takes only a `model_catalog_url` on a ChatGPT host. [codex-config-advanced] [codex-provider-info-src]
- **A custom provider**: `[model_providers.<id>]` takes `name`, `base_url`, `env_key`, `env_key_instructions`, `experimental_bearer_token`, `wire_api = "responses"` (the only value; `"chat"` is an error), `http_headers`, `env_http_headers`, `query_params`, `requires_openai_auth` (default false), `supports_websockets` (default false), `capabilities.remote_compaction = "unsupported"|"v2"`, `model_catalog_url`, retry and timeout keys, and `auth` (a command printing a token). It is chosen with `model_provider = "<id>"`. [codex-config-reference] [codex-provider-info-src]
- **The key as a bearer token**: the value of `env_key`'s variable is sent as `Authorization: Bearer <value>` **(source)**. A forwarder can therefore be handed a Run's own token there and put the Runner's key in its place. [codex-provider-auth-src]
- **What a custom provider loses**: WebSockets unless `supports_websockets = true`; remote compaction, which falls back to local compaction unless `capabilities.remote_compaction = "v2"` **(source)**. The model list is fetched from `{base_url}/models` with the same credentials **(source)**. [codex-capabilities-src] [codex-models-endpoint-src]
- **Models and API access**: the models page recommends `gpt-6.2-astra` for demanding work and `gpt-6.2-sol` for everyday tasks, and lists `gpt-6-astra`, `gpt-6.1-sol`, `gpt-6.1-terra` and `gpt-6-luna`; it flags "API Access" on the last four only. Reasoning effort is `model_reasoning_effort`: `low`, `medium`, `high`, `xhigh`, `max` or `ultra`, each model supporting some. [codex-models] [codex-config-reference]
- **Other hosts**:
  - Metrics go to Statsig at `https://ab.chatgpt.com/otlp/v1/metrics` and analytics events to `{chatgpt_base_url}/codex/analytics-events/events`; `[analytics] enabled = false` turns both off (`otel.metrics_exporter = "none"` the metrics alone). OTel logs and traces are off by default. **(source)** [codex-otel-src] [codex-analytics-src]
  - Update checks run in the TUI and `codex doctor`, not found in `exec`, and are off with `check_for_update_on_startup = false`. Feedback is `feedback.enabled`.

---

## 2. Google Gemini CLI

### 2.1 Headless mode and exit behaviour

- Headless mode runs "when the CLI is run in a non-TTY environment or when providing a query with the `-p` (or `--prompt`) flag". `-p` text is appended to stdin if both are given. [gemini-headless] [gemini-cli-ref]
- **Exit codes**: `0` success, `1` general error or API failure, `42` input error, `53` turn limit exceeded (`model.maxSessionTurns`, default `-1`, unlimited). [gemini-headless] [gemini-config]
- Useful flags (from the source's own option list): `-m/--model`, `--approval-mode default|auto_edit|yolo|plan`, `--policy <file|dir>`, `--admin-policy`, `--allowed-mcp-server-names`, `--include-directories`, `--skip-trust`, `--session-id`, `-o/--output-format text|json|stream-json`, `-s/--sandbox`, `-e/--extensions`. [gemini-cli-ref] [gemini-config-src]
  - `--allowed-tools` and `--yolo` are deprecated in favour of the Policy Engine and `--approval-mode=yolo`. [gemini-cli-ref]
  - There is no flag that turns off session persistence.

### 2.2 Machine-readable transcript

- `--output-format stream-json` writes JSONL. Every event has `type` and `timestamp` **(source)**:
  - `init {session_id, model}`
  - `message {role: user|assistant, content, delta?}`
  - `tool_use {tool_name, tool_id, parameters}`
  - `tool_result {tool_id, status: success|error, output?, error?}`
  - `error {severity: warning|error, message}`
  - `result {status, error?, stats}`

  [gemini-headless] [gemini-output-types]
- **The `result.stats` figures**: `total_tokens`, `input_tokens`, `output_tokens`, `cached`, `input` (input not from cache), `duration_ms` and `tool_calls`. `models` maps each model name to the same token fields. [gemini-output-types]
  - **There is no cost and no turn count.** `tool_calls` is the nearest equivalent.
  - `output_tokens` is the API's `candidates` count. Thinking tokens are not reported separately; they are presumably part of `total_tokens` **(source; the arithmetic is inferred)**. [gemini-stream-formatter]
  - Cached tokens appear only for API key users: "the Gemini Code Assist API does not support cached content creation". [gemini-faq]
- With `-m`, subagents may still use other models: "The `/model` command (and the `--model` flag) does not override the model used by sub-agents". `stats.models` would show them. [gemini-model]

### 2.3 MCP client

- Transports: stdio (`command`), SSE (`url`) and Streamable HTTP (`httpUrl`). Configured under `mcpServers` in `settings.json`. [gemini-mcp]
- Keys: `headers` (for `url` and `httpUrl`), `timeout` (default 600,000 ms), `trust` ("bypasses all tool call confirmations for this server"), `includeTools` / `excludeTools`, plus OAuth and Google service-account options. [gemini-mcp]
- Any string in `settings.json` may reference `$VAR` or `${VAR:-default}`, so `"headers": {"Authorization": "Bearer $SOFA_RUN_TOKEN"}` works. [gemini-config]
  - As with Codex, the token then has to stay in Gemini CLI's environment.
  - Gemini's own redaction of secrets from subprocess environments (`security.environmentVariableRedaction.enabled`, matching names like `/TOKEN/i` and `/KEY/i`) is **off by default**. [gemini-config] [gemini-env-sanitize]
- MCP tools are named `mcp_{server}_{tool}`. `--allowed-mcp-server-names` or `mcp.allowed` limit which configured servers load. [gemini-mcp] [gemini-cli-ref]
- **Settings layers**: system defaults, `~/.gemini/settings.json` (under `GEMINI_CLI_HOME`), project `.gemini/settings.json`, and system overrides at `/etc/gemini-cli/settings.json` (path set by `GEMINI_CLI_SYSTEM_SETTINGS_PATH`), which win over all. [gemini-config]
  - **Folder trust is off by default**, so a Repository's `.gemini/settings.json` (MCP servers, hooks, tool settings) and `.env` load unless trust is turned on. [gemini-trusted]
  - With trust turned on, a headless run in an untrusted folder exits with `FatalUntrustedWorkspaceError`, and every documented way past it trusts the folder. [gemini-trusted]
  - Sofa would pin its settings in the system-overrides file, which outranks project settings.

### 2.4 Permissions, sandbox, approvals

- **Policy Engine**: TOML `[[rule]]`s with `toolName` (wildcards `*`, `mcp_*`, `mcp_server_*`, or `mcpName`), `commandPrefix` or `commandRegex` for `run_shell_command`, `argsPattern` (RE2 over the arguments' JSON), `modes`, `interactive`, `decision = allow|deny|ask_user`, and `priority`. [gemini-policy]
  - "`ask_user` … In non-interactive mode, this is treated as `deny`". By default, write tools (`write_file`, `replace`, `run_shell_command`) are `ask_user` and read-only tools are allowed. [gemini-policy]
  - **This gives a deny-by-default allowlist in headless mode**, like Claude Code's `--allowedTools`: allow `run_shell_command` only for given `commandPrefix`es, and leave the rest denied. [gemini-policy]
  - A global `deny` removes the tool from what the model sees. [gemini-policy]
  - Redirection and command substitution need explicit `allowRedirection` / `allowCommandSubstitution` on the rule. In chained commands, each part must be allowed. [gemini-policy]
- Policy files load from `~/.gemini/policies/*.toml`, from `--policy` (source), and from admin locations (`/etc/gemini-cli/policies`, or `--admin-policy`, which is ignored if system policies exist). [gemini-policy] [gemini-config-src]
  - The Workspace tier (`.gemini/policies` in the project) is "currently non-functional". A Repository can't add policies, which suits Sofa.
- **File tools** "operate within a `rootDirectory` (the current working directory or workspace root)". `--include-directories` adds more. This confines `read_file` away from `~/.gemini`, so reading credentials would need the shell. [gemini-fs] [gemini-cli-ref]
- `run_shell_command` takes a `dir_path` argument. So, unlike ADR 0051's Claude Code case, a Run may run git in another clone without `cd` or `-C`. [gemini-tools-ref]
- **Sandbox**:
  - Off by default (`--sandbox` is `false`). Methods are macOS Seatbelt, Docker/Podman (a sibling container), Windows, gVisor and LXC. [gemini-sandbox] [gemini-cli-ref]
  - Tool-level sandboxing (`security.toolSandboxing`) is also off by default; on Linux it uses bubblewrap **(source)**. [gemini-config] [gemini-bwrap-src]
  - Inside a Docker container, the documented way to sandbox is to mount the host's Docker socket. Sofa won't do that, so Gemini CLI would run unsandboxed inside the Worker, with the Policy Engine as the tool boundary.

### 2.5 Network

- Gemini CLI reads `HTTPS_PROXY` / `https_proxy` (source) and has a documented enterprise proxy setting. [gemini-proxy-src] [gemini-enterprise]
- Hosts:
  - Sign-in subscriptions: `cloudcode-pa.googleapis.com` (the Code Assist API) **(source)**. Sign-in itself uses `codeassist.google.com/authcode` as the redirect for the manual flow **(source)**.
  - Usage statistics: `play.googleapis.com/log` **(source)**, which `privacy.usageStatisticsEnabled: false` turns off. [gemini-code-assist-endpoint] [gemini-oauth-src] [gemini-clearcut-src] [gemini-config]
  - API keys use the Gemini API (`generativelanguage.googleapis.com`), and token refresh goes through Google's OAuth endpoint. Both are defaults of Google's client libraries, not read in Gemini CLI's own source. See "Couldn't confirm".

### 2.6 Authentication

- **API keys**: `GEMINI_API_KEY` (Gemini Developer API), or Vertex AI with `GOOGLE_API_KEY` or ADC and `GOOGLE_CLOUD_PROJECT` / `GOOGLE_CLOUD_LOCATION`. The docs recommend these for headless mode. [gemini-auth]
- **Google account sign-in** ("Sign in with Google", covering Code Assist for individuals and Google AI Pro and Ultra):
  - It "requires a web browser on a machine that can communicate with the terminal". With `NO_BROWSER=true`, the CLI prints a URL and asks for the authorization code shown at `codeassist.google.com/authcode` (a user-code flow, not a device-code flow) **(source)**. [gemini-auth] [gemini-oauth-src]
  - Headless mode "will use your existing authentication method, if an existing authentication credential is cached". [gemini-auth]
  - A `sofa runner login` equivalent would run `NO_BROWSER=true gemini` interactively in a throwaway container on the Runner's volume.
- **Storage**: `oauth_creds.json` in `~/.gemini/` (`$GEMINI_CLI_HOME/.gemini/`), or an encrypted file or keychain when `GEMINI_FORCE_ENCRYPTED_FILE_STORAGE=true` **(source)**. [gemini-storage-src] [gemini-oauth-src] [gemini-paths-src] The Runner's volume would be `GEMINI_CLI_HOME`.
- Google AI Plus is "not supported". [gemini-quota]
- Quotas per user per day: 1,000 requests (Code Assist for individuals), 1,500 (AI Pro) and 2,000 (AI Ultra). [gemini-quota]

### 2.7 Terms

- Gemini CLI's own terms page says: "Directly accessing the services powering Gemini CLI (for example, the Gemini Code Assist service) using third-party software, tools, or services (for example, using OpenClaw with Gemini CLI OAuth) is a violation of applicable terms and policies. Such actions may be grounds for suspension or termination of your account." [gemini-tos]
- The FAQ adds: "Using third-party software, tools, or services to harvest or piggyback on Gemini CLI's OAuth authentication to access our backend services is a direct violation … If you would like to use a third-party coding agent with Gemini, the supported and secure method is to use a Vertex AI or Google AI Studio API key." [gemini-faq]
- Sofa would run the unmodified Gemini CLI, signed in by the User in Gemini CLI's own flow, so it neither harvests nor reuses the OAuth token outside Gemini CLI.
  - Google does **not** say whether a program that launches Gemini CLI headlessly on a subscription sign-in counts as "third-party software … piggyback[ing]".
  - The authentication guide recommends API keys or Vertex AI for headless use. [gemini-auth]
  - Unlike OpenAI's CI guide for Codex, nothing endorses sign-in subscriptions for automation.
- The terms for a sign-in subscription are the Google Terms of Service (effective 2026-07-30), plus Google One's for AI Pro and Ultra. They forbid "bypassing our systems or protective measures" and say "You're responsible for what you do with your Google Account". [gemini-tos] [google-tos]
- **API keys**:
  - The Gemini API Additional Terms (effective 2026-03-23) allow "API Clients" made available to users. Under "Agentic Services", they say "You will not automatically bypass any requests for human confirmation". [gemini-api-terms] That sentence names the Computer Use API; whether it reaches `--approval-mode=yolo` in a coding agent is not stated. A Policy-Engine allowlist with no `ask_user` left avoids the question.
  - The Google APIs Terms (last modified 2021-11-09) say credentials "are intended to be used by you and identify your API Client" and "You will keep your credentials confidential". [google-apis-terms] A Team's key held by the Team's Sofa fits that.
  - Unpaid-tier content may be used to improve Google's products; paid-tier content isn't. [gemini-api-terms]

### 2.8 Models

- The source on 2026-12-08 names `gemini-3-pro-preview`, `gemini-3.1-pro-preview`, `gemini-2.5-pro` (`DEFAULT_GEMINI_MODEL`), `gemini-3.5-flash`, `gemini-3.8-flash`, `gemini-3.1-flash-lite` and `gemini-3.5-flash-lite`. It also has the aliases `auto` (`auto-gemini-3` or `auto-gemini-2.5`), `pro`, `flash` and `flash-lite`. [gemini-models-src]
- The CLI reference's alias table still lists Gemini 2.5 and 3 preview models, so the docs lag the source. [gemini-cli-ref]
- The model is chosen per run with `-m` or `GEMINI_MODEL`. `auto` routes between models within a run. [gemini-cli-ref] [gemini-config]
- `gemini --list-models` exists in the source. [gemini-config-src]

### 2.9 Instructions and the brief

- Context files: `GEMINI.md` by default. `context.fileName` can list others, such as `["AGENTS.md", "CONTEXT.md", "GEMINI.md"]`, read hierarchically from the global, project and subdirectory levels. [gemini-md] [gemini-config]
- The brief is the `-p` prompt. `GEMINI_SYSTEM_MD=<path>` *replaces* the whole built-in system prompt; there's no append option. [gemini-config] [gemini-system-prompt]

### 2.10 How it differs from Claude Code as a Sofa Runner

- **No cost and no turns** in `result`. It does have duration, per-model tokens and tool calls.
- **Subscription use is the open question**. Google's statements point third-party tools to API keys and recommend API keys for headless use. A personal Gemini Runner on a Google AI Pro or Ultra sign-in would need a clearer reading, or an answer from Google, before it is offered.
- **Repository settings load by default** (folder trust off). Sofa must pin its settings with the system-overrides file. Claude Code has the same exposure through a Repository's `.claude/settings.json`.
- **Permissions map well**: Policy Engine rules with `ask_user` treated as `deny` headlessly give the allowlist shape Sofa's Sandboxes already have. `dir_path` removes ADR 0051's `cd` problem.
- **Sign-in is a pasted code, not a device code**, which still fits a terminal on the box.

---

## 3. Other vendors' first-party CLI agents

- **GitHub Copilot CLI** (`copilot`):
  - Programmatic mode is `copilot -p "…"`, with `--allow-tool` / `--deny-tool` patterns like `shell(git:*)`, `write(README.md)` and `github(create_issue)`, plus `--allow-url` / `--deny-url`, `--no-ask-user` and `--model`. `--output-format json` emits JSONL. [copilot-programmatic] [copilot-ref]
  - MCP servers, including remote HTTP, live in `~/.copilot/mcp-config.json` (`COPILOT_HOME`), and the GitHub MCP server comes preconfigured. [copilot-use]
  - Auth tokens come from `COPILOT_GITHUB_TOKEN`, then `GH_TOKEN`, then `GITHUB_TOKEN`. Sofa already puts the Repository token in `GH_TOKEN`, so the two would collide. [copilot-ref]
  - Its models span vendors (examples `gpt-6-astra` and `claude-haiku-4.5`), billed in "GitHub AI Credits". [copilot-ref] [copilot-use]
  - It is GitHub's own agent for a GitHub subscription, but it routes other vendors' models. Under ADR 0008 that is a cross-vendor agent, unless it is treated as "GitHub's" agent for a Copilot subscription.
  - The reference page doesn't document the final JSONL event's fields (tokens, credits).
- **Cursor CLI**: on 2026-12-08, `cursor.com/docs/cli/headless` and `/docs/cli/overview` answered 308 to `docs.grok.com/build/…`, which documents xAI's **Grok CLI** (`grok -p`, `--output-format plain|json|streaming-json`, `--always-approve`, `XAI_API_KEY` or `grok login`). [cursor-redirect] [grok-headless]
  - The Grok page documents no permission rules, no MCP configuration and no figures in the final JSON.
  - Cursor's own agent couldn't be read on that day. If Grok CLI is xAI's first-party agent, it would be the candidate for xAI models, but it is too thinly documented to plan on.
- **Mistral Vibe** (`vibe`, v3.2.1, 2026-12-03, Apache-2.0): [vibe-readme] [vibe-programmatic]
  - Runs with `--prompt` or `--prompt-file` and `--output json|streaming`.
  - Without `--auto-approve`, "a tool call that would ask for approval is denied". Agent profiles give a bash `allowlist`, and "A chained command such as `pytest; rm -rf build` is denied unless every part is allowlisted".
  - Budget and limit flags: `--max-turns`, `--max-price`, `--max-tokens` and `--time-limit`. `--system-prompt-file` replaces Vibe's own instructions while keeping `AGENTS.md`.
  - `--output-dir` writes an `export.json` with "token usage, cost, the number of model calls … the stop reason and the outcome", the closest to Claude Code's `result` of any candidate.
  - Sign-in is "with your Mistral account or an API key".
  - Its MCP, subscription terms and network needs weren't read. It is worth a full look as a third vendor.

---

## 4. Comparison

| | Claude Code (today) | Codex CLI | Gemini CLI |
| --- | --- | --- | --- |
| Headless | `claude -p` | `codex exec` (`--ephemeral`, `--skip-git-repo-check`) | `gemini -p` (non-TTY) |
| Transcript | `stream-json` | `--json` JSONL (thread, turn and item events) | `stream-json` (init, message, tool_use, tool_result, result) |
| Final figures | turns, duration, cost, tokens per model | cumulative tokens (input, cached, cache-write, output, reasoning); **no cost, duration, turns or model** | duration, tool calls, tokens per model; **no cost or turns** |
| Remote MCP + bearer | `--mcp-config` file | `config.toml` / `-c`, `bearer_token_env_var` or headers | `settings.json` `httpUrl` + `headers` with `$VAR` |
| Deny-by-default tool allowlist | `--allowedTools` / `--disallowedTools` | **no**: a sandbox plus prefix rules that mostly allow; the sandbox needs userns, so in Docker it is `danger-full-access` | **yes**: Policy Engine, `ask_user` means deny headlessly, `commandPrefix` rules |
| Own sandbox in a Worker | bubblewrap; not usable (ADR 0046) | bubblewrap + seccomp; not usable unprivileged in Docker | off by default; Docker mode needs the host's socket |
| Repository config loaded | `.claude/settings.json`, `.mcp.json` | only if trusted (`--trust`) | yes, unless folder trust is on |
| Secrets kept from commands | rules deny reading `/claude`, `/proc` | `shell_environment_policy` can strip `*KEY*`/`*TOKEN*` (off by default); no path deny | env redaction (off by default); file tools limited to the workspace |
| Proxy / CA | relay by SNI | `HTTPS_PROXY`, `CODEX_CA_CERTIFICATE` | `HTTPS_PROXY` |
| API key | `ANTHROPIC_API_KEY` | `CODEX_API_KEY` | `GEMINI_API_KEY` / Vertex |
| Subscription sign-in headless | `claude auth login` on the box | `codex login --device-auth` (enable in ChatGPT settings); `auth.json` in `CODEX_HOME` | `NO_BROWSER=true` paste-code; `oauth_creds.json` in `GEMINI_CLI_HOME/.gemini` |
| Subscription in automation, per the vendor | only in unmodified Claude Code, personal | documented for "trusted private CI runners", one job at a time per `auth.json` | third-party tools told to use API keys; headless recommends API keys; launching the CLI itself not addressed |
| Instructions file | `CLAUDE.md` | `AGENTS.md` (32 KiB cap) | `GEMINI.md`, configurable to `AGENTS.md` |
| System prompt | append flags | `developer_instructions` | `GEMINI_SYSTEM_MD` replaces it |

## 5. Couldn't confirm

- **Codex**:
  - Exit codes beyond "non-zero on a fatal error" are not documented.
  - Whether `turn.completed.usage` includes subagents' tokens.
  - How MCP tools with `prompt` approval behave under `approval_policy = never` in `exec`.
  - The full list of hosts a run contacts (telemetry, feature flags, model list, update checks).
  - Whether any setting makes commands that match no execpolicy rule forbidden.
  - Whether `codex login status` has machine-readable output.
  - What Codex does when a custom provider's `/models` fails; a fallback to its bundled model list is likely but unread.
  - Whether analytics events are sent in a session signed in with an API key.
  - Whether `gpt-6.2-astra` and `gpt-6.2-sol` can be reached with an API key; the models page flags API access only on the older four.
  - Whether Codex fetches feature flags remotely; the source names many other `chatgpt.com` hosts (plugins, connectors) that weren't traced.
- **OpenAI terms**: whether the Services Agreement's "Customer will not share Account access credentials … between multiple users" covers one API key used by a Team's members through Sofa. No source addresses a self-hosted tool launching `codex exec` on a personal ChatGPT sign-in beyond the CI/CD auth guide.
- **Gemini**:
  - Whether launching the unmodified Gemini CLI headlessly from another program on a Google AI Pro or Ultra sign-in is "third-party software" under Gemini CLI's terms. Nothing found states it either way.
  - The Gemini Code Assist for individuals terms page was not read.
  - Whether "You will not automatically bypass any requests for human confirmation" (Gemini API Additional Terms) applies to `--approval-mode=yolo`.
  - The hosts for API-key requests and OAuth refresh (`generativelanguage.googleapis.com`, Google's OAuth token endpoint) come from client-library defaults that weren't read.
  - Whether `output_tokens` excludes thinking tokens is inferred from the source's use of `candidates`.
  - The current docs' model table is older than the source's constants.
- **Copilot CLI**: the fields of the final JSONL event (tokens, credits); which token types `COPILOT_GITHUB_TOKEN` accepts.
- **Cursor CLI**: its docs redirect to xAI's Grok CLI docs. Cursor's own current headless agent and its status weren't read.
- **Mistral Vibe**: MCP support, subscription terms and network hosts.

## Sources

- [codex-releases] https://github.com/openai/codex/releases (`gh release list`, read 2026-12-08)
- [codex-noninteractive] https://developers.openai.com/codex/noninteractive → https://learn.chatgpt.com/docs/non-interactive-mode
- [codex-auth] https://developers.openai.com/codex/auth → https://learn.chatgpt.com/docs/auth
- [codex-ci-auth] https://developers.openai.com/codex/auth/ci-cd-auth → https://learn.chatgpt.com/docs/auth/ci-cd-auth
- [codex-sandboxing] https://developers.openai.com/codex/sandboxing → https://learn.chatgpt.com/docs/sandboxing
- [codex-approvals] https://developers.openai.com/codex/agent-approvals-security → https://learn.chatgpt.com/docs/agent-approvals-security
- [codex-rules] https://developers.openai.com/codex/rules → https://learn.chatgpt.com/docs/agent-configuration/rules
- [codex-mcp] https://developers.openai.com/codex/mcp → https://learn.chatgpt.com/docs/extend/mcp?surface=cli
- [codex-agents-md] https://developers.openai.com/codex/guides/agents-md → https://learn.chatgpt.com/docs/agent-configuration/agents-md
- [codex-models] https://learn.chatgpt.com/docs/models
- [codex-help-plan] https://help.openai.com/en/articles/11369540 ("Using Codex with your ChatGPT plan")
- [codex-exec-events] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/exec/src/exec_events.rs
- [codex-jsonl-processor] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/exec/src/event_processor_with_jsonl_output.rs
- [codex-exec-lib] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/exec/src/lib.rs
- [codex-exec-cli] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/exec/src/cli.rs
- [codex-shared-cli] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/utils/cli/src/shared_options.rs
- [codex-login-cli] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/cli/src/main.rs
- [codex-config-schema] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/core/config.schema.json
- [codex-mcp-types] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/config/src/mcp_types.rs
- [codex-exec-policy-src] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/core/src/exec_policy.rs
- [codex-execpolicy-readme] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/execpolicy/README.md
- [codex-env-policy-src] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/protocol/src/shell_environment.rs
- [codex-env-policy-default-src] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/config/src/shell_environment_policy.rs
- [codex-linux-sandbox] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/linux-sandbox/README.md
- [codex-custom-ca] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/http-client/src/custom_ca.rs
- [codex-auth-server] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/login/src/server.rs
- [codex-device-auth] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/login/src/device_code_auth.rs
- [codex-auth-manager] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/login/src/auth/manager.rs
- [codex-chatgpt-base] https://github.com/openai/codex/blob/40ab6ca47aadf2fddea88c70c97a89bf89e96c3d/codex-rs/agent-identity/src/lib.rs
- [codex-config-advanced] https://developers.openai.com/codex/config-advanced.md (read 2026-12-08)
- [codex-config-reference] https://developers.openai.com/codex/config-reference.md (read 2026-12-08)
- [codex-provider-info-src] https://github.com/openai/codex/blob/0471024/codex-rs/model-provider-info/src/lib.rs
- [codex-provider-auth-src] https://github.com/openai/codex/blob/0471024/codex-rs/model-provider/src/auth.rs
- [codex-capabilities-src] https://github.com/openai/codex/blob/0471024/codex-rs/model-provider/src/capabilities.rs
- [codex-models-endpoint-src] `models_endpoint.rs` in https://github.com/openai/codex/tree/0471024/codex-rs (its directory wasn't noted)
- [codex-otel-src] https://github.com/openai/codex/blob/0471024/codex-rs/otel/src/config.rs
- [codex-analytics-src] https://github.com/openai/codex/blob/0471024/codex-rs/analytics/src/client.rs
- [openai-tou] https://openai.com/policies/terms-of-use/ (updated 2026-01-16)
- [openai-services] https://openai.com/policies/services-agreement/ (effective 2026-01-01)
- [gemini-releases] https://github.com/google-gemini/gemini-cli/releases (`gh release list`, read 2026-12-08)
- [gemini-headless] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/headless.md
- [gemini-cli-ref] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/cli-reference.md
- [gemini-config] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/reference/configuration.md
- [gemini-policy] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/reference/policy-engine.md
- [gemini-sandbox] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/sandbox.md
- [gemini-trusted] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/trusted-folders.md
- [gemini-mcp] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/tools/mcp-server.md
- [gemini-fs] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/tools/file-system.md
- [gemini-tools-ref] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/reference/tools.md
- [gemini-auth] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/get-started/authentication.mdx
- [gemini-tos] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/resources/tos-privacy.md
- [gemini-faq] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/resources/faq.md
- [gemini-quota] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/resources/quota-and-pricing.md
- [gemini-model] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/model.md
- [gemini-md] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/gemini-md.md
- [gemini-system-prompt] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/system-prompt.md
- [gemini-enterprise] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/docs/cli/enterprise.md
- [gemini-output-types] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/output/types.ts
- [gemini-stream-formatter] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/output/stream-json-formatter.ts
- [gemini-config-src] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/cli/src/config/config.ts
- [gemini-proxy-src] same file as [gemini-config-src] (`HTTPS_PROXY` handling)
- [gemini-models-src] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/config/models.ts
- [gemini-oauth-src] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/code_assist/oauth2.ts
- [gemini-storage-src] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/config/storage.ts
- [gemini-paths-src] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/utils/paths.ts
- [gemini-code-assist-endpoint] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/code_assist/server.ts
- [gemini-clearcut-src] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/telemetry/clearcut-logger/clearcut-logger.ts
- [gemini-env-sanitize] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/services/environmentSanitization.ts
- [gemini-bwrap-src] https://github.com/google-gemini/gemini-cli/blob/47337ee168e88a99efc7a3f88fefcb539156d9e6/packages/core/src/sandbox/linux/bwrapArgsBuilder.ts
- [gemini-api-terms] https://ai.google.dev/gemini-api/terms → https://aistudio.google.com/docs/terms (effective 2026-03-23)
- [google-apis-terms] https://developers.google.com/terms (last modified 2021-11-09)
- [google-tos] https://policies.google.com/terms (effective 2026-07-30)
- [copilot-use] https://docs.github.com/en/copilot/how-tos/use-copilot-agents/use-copilot-cli
- [copilot-programmatic] https://docs.github.com/en/copilot/how-tos/copilot-cli/automate-copilot-cli/run-cli-programmatically
- [copilot-ref] https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-programmatic-reference
- [cursor-redirect] https://cursor.com/docs/cli/headless and https://cursor.com/docs/cli/overview (both 308 to docs.grok.com on 2026-12-08)
- [grok-headless] https://docs.grok.com/build/cli/headless-scripting
- [vibe-readme] https://github.com/mistralai/mistral-vibe (release v3.2.1, 2026-12-03)
- [vibe-programmatic] https://github.com/mistralai/mistral-vibe/blob/main/docs/programmatic-mode.md
