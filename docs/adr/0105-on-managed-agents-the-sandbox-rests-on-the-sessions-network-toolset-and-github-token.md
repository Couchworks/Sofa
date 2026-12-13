# On Managed Agents the Sandbox rests on the session's network, toolset and GitHub token

A Phase's Sandbox (ADR 0011) is kept on a Worker by the container, the relay, the scoped Repository token, Code's undo and the agent's own rules (ADRs 0044, 0045, 0046, 0098). A Managed Agents session runs in Anthropic's sandbox, which Sofa can't put on its own network, but whose environment, tools and mounted Repositories it sets. So, as ADR 0098 has it for an agent that can't keep Sofa's tool rules, the Sandbox rests on what holds outside the agent:

- **A fresh sandbox per Run**: each Run is a session of its own (ADR 0103).
- **The network**: an environment with `limited` networking allowing `github.com` and `api.github.com`, and in Implement and Integrate `allow_package_managers` as well, as ADR 0055 lets them reach registries. The agent's `web_fetch` and `web_search` are disabled.
- **The toolset**: `write` and `edit` are disabled where nothing is pushed, such as Triage, Spec, Plan and Review; `bash`, `read`, `glob` and `grep` stay, as a Run reads the history and runs the tests. Every tool is `always_allow`, as a Run asks no one.
- **The Repository token**: each Repository is mounted as a `github_repository` resource with Code's installation token scoped to the Sandbox, reading only or pushing to the Run's own branch, and Code undoes a push anywhere else (ADR 0044). Execution asks Code for a new token and puts it on the session's resources before its hour ends.
- **Showcase stays on Workers**: it needs Playwright's MCP server beside the agent and a Preview that may be reachable only from the Workspace's network (ADR 0084), so its Runs skip Runners on Managed Agents.

A Run there may therefore write its clone where its Phase pushes nothing, and its commands may read the token, as Anthropic doesn't say whether the token is readable in the sandbox; nothing written leaves, and the token can push nothing or only the Run's own branch. It reaches nothing more outside the sandbox than a Worker's Run.

## Considered Options

- **`bash` off where nothing is pushed**, only `read`, `glob` and `grep`: the clone can't change, but Plan and Review lose `git log`, `git diff` and the tests.
- **Only Phases that push nothing on Managed Agents**, code written on the box alone: less at stake, but Managed Agents would be a Runner a User can't cast across the Flow.
- **A browser in the sandbox for Showcase**: every Phase off the box, but a browser to install per session and a Preview that has to be public.
- **`unrestricted` networking**: nothing to keep up, but a Run could reach anything, as no Worker can.

## Consequences

- A Phase's Sandbox reads the same wherever it runs; what Managed Agents keeps of it is listed in the README beside each vendor's.
- `allow_package_managers` opens Anthropic's list of registries, which may not match the relay's (ADR 0055).
- A Repository token readable in the sandbox is the risk ADR 0098 accepted for Codex: short-lived and scoped, and caught by Code if it pushes elsewhere.
