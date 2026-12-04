# Milestone 4a: Showcase

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 3d; the research is `docs/research/previews-from-deployments.md`.

## Goal

A Request's work reaches a User as a pull request and a stream of Reports: to see what it does, they check out the branch and run it themselves. Every Project worth validating already builds Previews of its branches, or can with one workflow, and Sofa doesn't know they exist.

This milestone has Sofa learn where the Preview of a Request's Integration branch is, from GitHub's deployments, and adds Showcase: a Phase in which an Agent opens the Preview, shows each acceptance criterion in a screenshot, and writes the Validation guide, which a User reads on the root Work Item's page and in the Report on the issue. How work reaches the main branch doesn't change: a User still merges the root's pull request on GitHub, until milestone 4b's Validation modes.

## Decisions

| ADR | Decision |
|---|---|
| 0083 | A Preview is learnt from GitHub's deployment statuses, in the environment a Project names, matched by the branch's head commit |
| 0084 | Showcase is the Showcaser's Solo Run on the root, driving the Preview through Playwright's MCP server limited to tools that run no code, in a Sandbox that reaches only the Preview's host |
| 0085 | The guide lives in Sofa; its screenshots reach the issue's Report through GitHub's attachment upload, which the Report never waits on |
| 0086 | The root's branch is the Integration branch, split or not; Showcase and Validate come after Integrate, entered by the root only |

## The demo

On `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet`, once on a subscription Runner. Beforehand, `sofa-trial-web` gets a workflow that builds on every push to `sofa/**` and deploys `dist/` with `cloudflare/wrangler-action` (`pages deploy dist --branch=<branch>`, with the repository's `GITHUB_TOKEN`), so each branch gets its Preview at `<branch>.<project>.pages.dev` and a deployment in the `preview` environment; the Sofa Couchworks App is granted Deployments: read.

1. On **WEB**, whose Preview environment is `preview`, a User labels a Small-Track issue with something to see, such as *add a switch between a light and a dark theme*. Triage, Plan, Implement and Review run as in milestone 3a.
2. The root enters Showcase and waits for its Preview; its page says so. The workflow deploys `sofa/WEB-n`, and the Showcaser starts once the deployment's status is `success`.
3. The Showcaser opens the Preview, clicks the switch, and screenshots each check, light and dark. Its guide shows on WEB-n's page under **Validation**: what changed, the Preview's address, each check with its steps and screenshot, and the pull request with its main files. The issue gets Showcase's Report with the screenshots inline (or, if the installation's token can't upload, without them and linking to the guide).
4. A commit pushed to the main branch leaves the root's pull request conflicting; the Integrator merges the main branch in and pushes, the Preview deploys again, and Showcase runs again on the new head. The User merges the pull request on GitHub; the root finishes.
5. On **DOTNET**, which names no Preview environment, a Small Request skips Showcase and goes through as in milestone 3a.

The integration suite covers, with the stub Runner and a fake GitHub sending `deployment_status`: a Preview already deployed when Showcase starts, one that fails, one that never comes, a split root's Showcase, and a `finish` refused for a check without its screenshot.

## What it builds

### 1. Previews

- The GitHub App asks for Deployments: read and the `deployment_status` event; the README's setup says so, and the Admins' GitHub page shows when the installation hasn't granted it yet.
- A Project names its Preview environment in its settings, `preview` for new Projects, none for existing ones until an Admin sets it.
- Code keeps the latest status per Repository, environment and commit from `deployment_status`, and, asked for the Preview of a branch's head, reads the commit's deployments from GitHub once if it has heard none. It tells Flow `PreviewReady` with the address, or `PreviewFailed` with the status's description and log address.
- The root's page and the Work Items list show the Preview's address once there is one.
- Before any of this is built, one upload through GitHub's attachment endpoint with the Sofa Couchworks installation's token, on `sofa-trial-web`, settles whether ADR 0085's inline screenshots can work.

**Shown when:** with the stub Runner and a fake GitHub, a `deployment_status` of `success` for a branch's head shows the Preview on its root's page, one for an older commit doesn't, and a `failure` is told to Flow; and on `sofa-trial-web` a push to a `sofa/` branch shows its real Preview.

### 2. Showcase

- Showcase and Validate join the Flow after Integrate (ADR 0086). In 4a Validate does nothing yet: a root goes from Showcase to awaiting its pull request's merge, as it awaited it before. New Projects get the Showcaser, on Sonnet, with instructions to show each acceptance criterion in the Preview; existing Projects get it and Showcase, Gate Auto, when Flow starts.
- The root enters Showcase when its work is all on its Integration branch: an unsplit root after Review, a split root when Integrate has taken its last child. A Project without a Preview environment skips it.
- The root waits for the Preview of its Integration branch's head. When it is ready, a Showcaser Run starts with the Preview's address on its Run. A failed Preview, or none after 30 minutes, leaves the root waiting for its delegating User with **Retry**, which waits again, and **Go on without a Preview**, which runs the Showcaser on the code alone, its guide saying no Preview was seen.
- Showcase's Sandbox (ADR 0084): read-only clone of the Integration branch, the relay allowing the Preview's host for the Run, and Playwright's MCP server in the Worker image with only its navigate, click, type, press, wait, snapshot and screenshot tools allowed.
- `finish` takes the guide: a summary, and checks each with its criterion, its address and steps, and its screenshot among the Run's attachments. Execution refuses no checks, or a check missing its screenshot or steps. The Outcome is `showcased`.
- A push to the Integration branch while the root waits after Showcase, such as an Integrator's merge of the main branch, sends the root back to Showcase for the new head.
- The Showcaser asks a Question when the Preview doesn't show what the plan says it should; the answer starts a new Run, as in every Phase.

**Shown when:** steps 1 to 3 of the demo on WEB, step 5 on DOTNET, and with the stub Runner a Preview that never comes waits for a User, and a moved head runs Showcase again.

### 3. The Validation guide

- The root's page gains a **Validation** section, between its plan and its children: the summary, the Preview's address, each check with its criterion, steps and screenshot (opened large on a click), and links to the pull request and its changed files. An older guide, from before the head moved, is kept under the Run that wrote it.
- Showcase's Report on the issue: the summary, the Preview's address, each check with its screenshot inline, and a link to the guide. Intake uploads each screenshot once through GitHub's attachment endpoint with the installation token (ADR 0085); a refused upload leaves that image out and names it as seen in Sofa.
- A child's page links to its root's guide.
- The new section and its states (waiting for a Preview, Preview failed, guide without a Preview) are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** step 3 of the demo, and the CI screenshots of WEB-n's Validation section.

## Out of scope

Validate as more than a place in the Flow, the Validation modes, Accept, Sofa merging into the main branch, Corrections, Blocks between Requests and Stacks (milestone 4b); a URL template for hosts that report no deployment; Previews behind a sign-in, such as Vercel's protection; a Preview for `sofa-trial-dotnet`, which needs a host that runs .NET; Usage of screenshots and Previews opened (milestone 5); the guide in the pull request's description.

**Shown when:** the demo runs on both trial Repositories on real GitHub, once on a subscription Runner, with the integration suite passing three times in a row on `main`.
