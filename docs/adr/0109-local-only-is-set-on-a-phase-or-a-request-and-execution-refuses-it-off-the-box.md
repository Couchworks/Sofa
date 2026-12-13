# Local-only is set on a Phase or a Request, and Execution refuses it off the box

ADR 0057 settled what Local-only marks, for whichever Runner off the box came first: a Phase of a Project's Flow for every Request, such as Implement where it needs the Workspace's machines, and a whole Request, covering each of its Phases. Managed Agents is that Runner (ADR 0103).

- **On a Phase**: each Phase of a Project's Flow has a *Local-only* switch on its page, off by default.
- **On a Request**: a switch on its page, or the `sofa:local-only` label, as `sofa:autonomous` sets the Validation mode (ADR 0087). Its Work Items inherit it. Only a User sets or clears it; no tool lets an Agent.
- **Choosing a Runner**: a Run is Local-only when its Phase or its Request is. It skips Runners off the box and takes the next in its order (ADR 0108); with none it waits, saying so in the Inbox and on the issue.
- **Refused off the box**: before creating a session, Execution checks the mark again as it stands; a Local-only Run handed to a Runner on Managed Agents anyway is refused, *Local-only: it can't run on Managed Agents*, and waits for a User, as a Run refused for leaving its Sandbox does (ADR 0044).

A mark set while a Run is already running off the box doesn't stop it; it covers the Runs that start after it.

## Considered Options

- **Local-only on a Request alone**: one place, but a Project whose Implement needs its own network would mark every Request.
- **Local-only on a Project**: simplest, but a Project then never uses Managed Agents for any Phase.
- **Stopping a running Run off the box when the mark is set**: stricter, but the Run has already seen what it read, so stopping it protects nothing.

## Consequences

- `CONTEXT.md`'s Local-only covers a Phase as well as a Request.
- Workers of a Sofa the Workspace doesn't run itself don't exist yet; when they do, they count as off the box.
