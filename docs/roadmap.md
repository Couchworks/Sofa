# Roadmap

Vocabulary follows `CONTEXT.md`; hard-to-reverse decisions are in `docs/adr/`.

## Settled

Choices that aren't ADRs but shouldn't be reopened without reason.

- **API.** REST with OpenAPI from ASP.NET Core; each frontend's client is generated from it.
- **Gateways.** YARP for both the App Gateway and the Agent Gateway; the official C# MCP SDK serves MCP on the Agent Gateway.
- **Live updates.** SignalR on the App Gateway, with a backplane once it runs as several replicas.
- **Observability.** OpenTelemetry in every service.
- **Secrets.** Connections encrypts what it holds with envelope encryption: a key from configuration on one box, a key vault later, behind an interface once both exist (ADR 0078).
- **First Runners.** A Sofa-hosted Worker running Claude Code on an API key, and one running Claude Code on a User's own subscription. A User's own machine, Managed Agents and other vendors come after.
- **Frontends.** The web client comes first; desktop and mobile follow, as clients of the same API (ADR 0020).
- **Web client libraries.** shadcn/ui with Tailwind for components, TanStack Query beside the generated API client, TanStack Table for lists, React Hook Form for forms. A diff viewer is chosen when code review's screens are.

## Milestones

Each is usable before the next starts.

1. **One agent, one Request.** *Built* (#1–#12): its demo ran end to end from the web client on real GitHub. Spec: `docs/specs/milestone-1.md`. A GitHub label brings a Request in; Triage, Spec and Plan run Solo and Implement opens a pull request to the main branch. Runs use Claude Code in a fresh Worker container on either an API key or the delegating User's own subscription (ADR 0009). Reports go back to the issue; Contributions and transcripts are kept in Records; a minimal web Inbox answers Questions and Approve Gates. Aspire, Identity, Connections (the GitHub App) and both Gateways as far as this needs.
1b. **Ready for real projects.** *Built*: its demo ran on `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet` on a subscription Runner, with the integration suite passing many times in a row. The Known gaps that stopped Sofa on a small real Project: package registries, everyday shell commands, conflicting pull requests, the pull request's base, the last Report, a Track changed to Full, and an intermittent test. Spec: `docs/specs/milestone-1b.md`.
2. **Claude Code on the web.** *Parked* (ADR 0057): a User's claude.ai routines as a personal Runner (ADR 0021) would need an exception in every part a Run touches (its identity, Sandbox, pull request, Transcript and end), and Workers already run a User's subscription. Research: `docs/research/claude-code-on-the-web.md`.
3a. **Many agents.** *Built* (#16–#20): its demo ran on `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet` on a subscription Runner, with the integration suite passing many times in a row. On WEB a Full Request planned with three Planners and the Lead's Synthesis, its Discussion revised the plan on the Planners' objections until they agreed, and its Review's Findings were triaged before a User merged; on DOTNET a Small Request planned with the Lead alone and came back clean from Review; and a Plan lowered on its Phase page to two Planners and no Discussion planned the next Request that way. Its Reviewers' Findings were all dismissed, so fixes and follow-ups were shown by the integration suite only. Several Runs on a Work Item, Plan's Panel, Synthesis and Discussion, a Review Phase with Review-and-triage and Findings, and a Phase's cast and round limits in the web client. Pull requests still go to the main branch for a User to merge. Spec: `docs/specs/milestone-3a.md`.
3b. **Many Work Items.** *Built* (#22–#24): its demo ran on `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet` on a subscription Runner, with the integration suite passing three times in a row on `main`. On WEB a Full Request's plan, approved at its Gate, split it into three children, the third Blocked by the first; Code made its Integration branch and the issue got the Split Report. The two unblocked children were implemented and reviewed at once, each with its pull request into `sofa/WEB-7`; Sofa merged the first to come back clean, which left the second conflicting. Its Reviewers had read the sibling's branch and raised the coming conflict as a Finding, and the triage's fix round merged the Integration branch in itself, so that child came back clean and Sofa merged it without an Integrator. The blocked child then started from the Integration branch and was reviewed and merged, Sofa opened the root's pull request and reported it, and a User's merge finished the root. A commit pushed to the main branch then left the root's pull request conflicting, and the Integrator merged the main branch into the Integration branch, ran the tests and pushed, without a User. On DOTNET a Small Request whose plan split nothing went through as in milestone 3a. The Integrator resolving a child's conflict was shown by the integration suite only. Split into child Work Items (ADR 0064); Integration branches and Sofa's own merge queue (ADR 0060, ADR 0065); Integrate resolving conflicts without a User (ADR 0061, ADR 0066). The root's pull request reaches the main branch by a User's merge. Spec: `docs/specs/milestone-3b.md`.
3c. **Architecture pass.** The rules Sofa's code has kept by copying, written down as ADRs 0067 to 0079 and checked in CI by ArchUnitNET, dependency-cruiser and a Conventions job, each rule failing on a planted violation; and the code made to match them, among it a handler's writes and its messages committed together, HTTP between services that only reads apart from writes an ADR allows, gateways that decide nothing, shared plumbing set once, and one way of reading data in the web client, each thing said once, one type per file and files kept small. Nothing changes for a User. Audit: `docs/research/architecture-audit.md`. Spec: `docs/specs/milestone-3c.md`.
3d. **UI pass.** The web client's screens, to be planned; a router library and TanStack Table come with it.
4. **Validate.** Previews from Deployments, Showcase and the Validation guide, the Gated and Autonomous Validation modes, Stacks and accepting part of one, Corrections.
5. **Knowledge and Usage.** Reading and Publishing Knowledge; Usage.
6. **Later.** A User's own machine, Managed Agents, other vendors, Jira and Confluence.

Milestone 1 also warns a User in their Inbox before their subscription's sign-in on a Worker ends, until the prototype shows whether Runs keep it alive.

Sofa isn't used to build itself yet; that starts once it runs on small real Projects.

## Known gaps

Small things left behind by merged slices, waiting for a slice of their own or a `fix:`.

- **Unclaimed API keys.** An API key saved for a Runner that Execution then refuses stays sealed in Connections, never read (from #5). Connections should remove a key no Runner claimed, when the Runner is refused and in a periodic sweep.
- **Removing a binding.** Flow can't remove a Project's Request Provider binding yet; Intake's side is unit-tested only (from #6).
- **A Report posted twice.** A crash between GitHub accepting a Report's comment and Intake saving its id posts it again on retry (from #6). A follow-up issue is filed twice the same way (ADR 0063).
- **An issue in several Projects.** An issue matching the bindings of several Projects becomes a Request in each (from #6).
- **Delegation fixed at labelling.** A Request's delegating User is whoever labelled it, and can't be changed afterwards (from #6).
- **One Execution per box.** Execution runs as a single copy; running several needs claiming Runs safely (from #7). Plan's Panel now puts three Runs on it at once, and parallel children (milestone 3b) more.
- **A caught push ends every Run that could have made it.** GitHub's push event names only Sofa's App, so every running Run able to push to that Repository ends (from slice 9). Milestone 3b's children push to one Repository at once, which makes it likelier; it needs an investigation of its own.
- **Deleting a Transcript.** A secret the scrubbing missed stays until a User can delete the Transcript (from slice 9).
- **Linux hosts.** The Worker network is tested on Docker Desktop only; on Linux, depending on Docker's version, the box's address on an internal network's bridge may still answer a Worker (from slice 9).
- **A symlink race on attachments.** For Runs allowed to write files, a file can be swapped for a link between the path check and the copy out of the container (from #8).
- **A Contribution of a stopped Run.** A Run stopped between `finish` and its end can keep its Contribution (from #8).
- **A GitHub call per read.** Every `read_work_item` reads the issue from GitHub, spending the installation's rate limit (from #8).
- **Open endpoints on the box.** Connections' and Code's token endpoints answer any caller on the box; running on several machines needs service-to-service authentication (from #9).
- **Leftover relays.** If Execution is killed, a Run's relay container and networks stay behind until removed by hand (from #9).
- **Protecting the main branch.** A push outside its Sandbox stands for a few seconds before Code puts it back, so a Project's Repositories should still protect their main branch (from #9).
- **A subscription's refresh untested.** The host Claude Code refreshes a subscription's sign-in through was allowed from reading its binary; no Run has refreshed one yet (from #9).
- **Work Items from before the Flow.** Work Items opened before slice 8 have no Phase and never start (from slice 8).
- **Implement's scripts can read its credentials.** `npm run` and `node` in Implement run code the agent may write, past the tool rules that keep it from the API key or sign-in (ADR 0050, from slice 8).
- **Triage can't look for duplicates.** A read-only Run's token can't read issues and its Sandbox allows no `gh issue`, so Triage can't search the Repository's issues as its instructions ask (from slice 8).
- **Commands Claude Code still asks about.** Real Runs on small Projects (milestone 1b) still lose a turn when they put a server in the background with `&`, write a file with a heredoc, or nest a command in `$(…)`; each found another way on its next turn. `rm` stays unallowed, as a rule can't keep it inside the clone.
- **Two app hosts started together.** An app host refuses a Postgres volume a running container uses, but two started within seconds of each other both pass the check (ADR 0052).
- **A branch's migrations reach the shared installation.** Starting a branch that adds migrations on `sofa-postgres-data` leaves `main` running on a newer schema, unless the branch starts on a volume of its own (ADR 0052).
- **Live updates on one App Gateway.** Live updates reach the App Gateway on its one queue, so several replicas need a SignalR backplane and a queue each (ADR 0053, from slice 10).
- **A live connection outlives its access.** A live connection keeps the Workspace it was opened for until it reconnects, even once its User is removed or its token has expired (ADR 0053, from slice 10).
- **A Transcript read again, not pushed.** The web client reads a running Run's Transcript again every three seconds rather than hearing each line (ADR 0053, from slice 10).
- **A sign-in warning without a push.** A sign-in entering its last three days appears in the Inbox on the next read of it, not live, as nothing happens at that moment (from slice 10).
- **A conflict worked out late.** Code asks GitHub whether a pull request merges six times, three seconds apart; a conflict GitHub takes longer to work out is noticed only at the next push to the main branch or to the pull request (ADR 0056, from milestone 1b).
- **Who stopped a Run.** A Run a User stopped now reads "Stopped by a User", no longer naming who, since the Inbox showed a raw User id (from #12).
- **A root still conflicting after its Integrator.** Code tells Flow when a pull request's answer to whether it merges changes, so a root's pull request that conflicted before its Integrator pushed and still does afterwards sends nothing, and the root waits for its pull request without a User being told (ADR 0066, from 3b's slice 3).
- **The root waits for its children in Plan.** A split root stays in Plan until its last child is done, and enters Integrate only then (ADR 0066, from 3b's slice 2).
- **The head a Review saw.** Code merges a child only at the head it knew when the child was queued, not the one its Review cloned: a push to a child's branch during its Review goes unnoticed (from 3b's slice 2).
- **A slow merge.** Code checks a merge for a minute; a merge GitHub takes longer over, such as through a merge queue waiting for checks, waits for a User to merge it on GitHub (from 3b's slice 2).
- **A Request across several Repositories.** The Integration branch is made in each of the Project's Repositories and the root's pull request opened in each a child merged into, but the root follows one pull request and finishes on the first merge (from 3b's slice 2).
- **An Integration branch not made.** Code retries making it when GitHub can't be reached, but if GitHub refuses, the children wait for it with nothing in the Inbox (from 3b's slice 2).
- **A split Request's issue left open.** Without *Keep the issue's state*, Sofa never closes an issue, and the root's pull request names its issue without a closing keyword, so a split Request's issue stays open once its root is done; an unsplit one closes only when its Builder writes one (from milestone 3b's demo).
- **Pull requests a read behind.** A Work Item's pull requests are read as Code keeps them, which GitHub's webhooks keep current; a change on GitHub Code heard no webhook for shows from the next read on, as a read only sends their refresh (from 3c's slice 3).
- **Pull request events at once.** Code records a pull request's opening and its merge delivered within the same moment as two inserts of one pull request, and the merge is lost; GitHub sends them seconds apart, and the integration tests wait for the opening before merging (from 3b's slice 1).
- **Postgres runs out of connections in the integration tests.** Every service shares one Postgres with its default limit of 100 connections, and a full run is refused a few hundred times ("too many clients already"), on `main` as well; mostly the retries cover it, but one run in milestone 3b's slice 2 lost 13 tests to it. The services' pools need sizing to the limit, or the test host a higher one. Code now retries a message refused so; the other services don't yet. Milestone 3b's three runs before its demo were refused none.
- **An intermittent integration test.** The failure from #12 never came back in over thirty full runs. A likely cause was fixed in milestone 1b: the egress relay tried the box's IPv6 address, which Docker Desktop names but the relay's network can't reach. `SOFA_TEST_RESOURCE_LOGS_DIR` now keeps each service's log, so a failure can be read afterwards.
