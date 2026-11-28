# Claude Code on the web is parked

Milestone 2 would have made a User's claude.ai routines a personal Runner (ADR 0021). Planning it against Anthropic's documentation (`docs/research/claude-code-on-the-web.md`, read on 2026-11-28) showed that a routine shares almost nothing with a Worker, so each part of Sofa a Run touches would need an exception of its own:

- **Who a Run is.** A routine reaches Sofa through the User's claude.ai connector, whose token is the User's, so the Agent Gateway would accept User tokens naming a Run beside Run tokens (ADR 0025, ADR 0039).
- **The Sandbox.** Sofa sets neither the network nor Claude Code's rules in a routine's session, and can't make a Run read-only (ADRs 0011, 0045, 0046): the session may do whatever its User may on GitHub.
- **Pull requests.** GitHub is reached through Anthropic's proxy as the User, which refuses GraphQL, so `gh pr create` fails and Code would open the pull request instead.
- **The Transcript.** No API reads a session or tells when it ends. A Stop hook committed to the Repository runs only in a session of one Repository, holds no Sofa token, and may be blocked by the environment's allowlist.
- **Lost and stopped Runs.** A Run would be lost only after a set time without an MCP call, and a stopped one could only be refused further calls, its session left for the User to stop by hand.
- **Setting up.** A routine fixes its model, Repositories and environment, and only the claude.ai web interface makes its API trigger, so every routine is made and kept by hand.
- **Signing in a connector.** OpenIddict 7.9 offers neither Client ID Metadata Documents nor dynamic client registration, nor protected resource metadata, so claude.ai would sign in as a client the User names by hand (ADR 0015).
- **The terms.** Claude Code's legal terms forbid routing requests through Pro, Max or Ultra credentials on behalf of their users; no source says whether a service firing its User's routine with a token they handed it is that.

A User already runs Runs on their own subscription on a Worker (ADR 0009), so the web adds a second place to run them, not something Sofa lacks. Sofa doesn't build it. ADR 0021 is superseded and milestone 2 is parked; it is worth looking at again when Anthropic offers a way to read a session and its end, and to choose its model and Repositories per fire.

Working it out also settled what Local-only marks, for whichever outside Runner comes first: a Phase of a Project's Flow may be Local-only for every Request, such as Implement where it needs the box, and a User may mark a whole Request Local-only, which covers each of its Phases.

## Considered Options

- **Building it with each exception**, as milestone 2 planned: Runs in Anthropic's cloud on a User's subscription, at the cost of a Runner that is unsandboxed, unrecorded and set up by hand.
- **A slimmer web Runner**: the exceptions come from what a routine is, not from how much of it Sofa uses, so few of them go.

## Consequences

- Runs run on Sofa-hosted Workers only, until a User's own machine or Managed Agents (milestone 6); Managed Agents is pushed to like a routine, but on an API key and with a sessions API.
- Sofa needs no public address for MCP, no OAuth for connectors and no Runner order per User yet, and Local-only stays unbuilt until a Runner off the box exists.
- The roadmap's milestones keep their numbers; milestone 3 comes next.
