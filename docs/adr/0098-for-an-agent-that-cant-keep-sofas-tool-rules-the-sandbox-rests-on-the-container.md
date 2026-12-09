# For an agent that can't keep Sofa's tool rules, the Sandbox rests on the container

Claude Code keeps a Run's Sandbox in part by its own rules: only the tools named are allowed, so a Review can't edit a file, `/claude` and `/proc` can't be read, and only named git commands run (ADR 0046). OpenAI's Codex has no rule refusing what isn't listed. Its boundary is its own bubblewrap sandbox, which can't make namespaces in a Worker's unprivileged container, the wall ADR 0046 met; in a container OpenAI says to run it with `--sandbox danger-full-access` and isolate the container instead (`docs/research/other-vendors-agents.md`, 1.4). Its command rules can only forbid what they match.

So for a vendor whose agent can't keep Sofa's tool rules, Sofa keeps the Sandbox outside the agent, with what already holds for every Run:

- **A fresh container per Run** (ADR 0017), on the internal network whose relay lets it reach only its vendor's API or Sofa's forwarder, GitHub and the Agent Gateway (ADR 0045).
- **The clone mounted read-only** in a Sandbox that pushes nothing, such as Triage's, Spec's, Plan's and Review's, so a Run that may not change the code can't change it in its clone either; writable in Implement and Integrate.
- **A repository token scoped to the Sandbox** (ADR 0011): reading only, or pushing to the Run's own branch, with Code undoing a push anywhere else (ADR 0044).
- **What the agent offers on top**: for Codex, `approval_policy = never`; no Repository config or MCP servers, as `--trust` isn't given; the environment scrubbed of `*KEY*`, `*SECRET*` and `*TOKEN*` for the commands it runs; and command rules forbidding `git config` and reading its home; where a Run may push stays the token's and Code's to hold. These guard against accidents, as ADR 0046's do, not against an agent set on getting round them.

A Codex Run may therefore do more inside its container than a Claude Code Run of the same Phase: run any command, read `/proc` and, on a subscription, its sign-in. It can reach nothing more outside it. Its API key never enters the container (ADR 0099).

## Considered Options

- **Letting bubblewrap run in the Worker**, with the seccomp profile and user namespaces it needs, and Codex's own `read-only` and `workspace-write` modes: Codex's rules kept, but every Run's container weakened, which ADR 0046 refused for Claude Code.
- **Keeping Codex out of Implement and Integrate** until OpenAI ships a rule refusing what isn't listed: safer, but a vendor that may only read isn't one a User can cast across the Flow.
- **Sofa's own shell in front of the agent's commands**: a deny-by-default list Sofa controls, but the agent's own tools would bypass it, and keeping it would mean following every vendor's tool surface.

## Consequences

- A Phase's Sandbox reads the same whichever vendor runs it; what differs, the agent's own rules, is listed per vendor in the README.
- The Known gap that Implement's scripts can read its credentials is wider for Codex in every Phase, so a ChatGPT sign-in readable in its container is an accepted risk of its User's own Runner, remedied by signing out.
- A later vendor whose agent keeps a deny-by-default list, such as Gemini CLI's Policy Engine, uses it as Claude Code's are used, on top of the same container.
