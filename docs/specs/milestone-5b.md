# Milestone 5b: Usage

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 5a.

## Goal

Every Run costs tokens and, on an API key, money, and a subscription has limits it can hit, but Sofa keeps none of it: a Run's cost is written once into its transcript as text ("costing $X") and read by no one. A User can't see what a Request cost, which Agent or Project spends most, or how close a Runner is to what they meant to spend, until a bill or a refused Run tells them. Screenshots and Previews opened, which a Preview host's limits count (ADR 0003), aren't counted at all.

This milestone counts Usage, per Workspace, Team, Project, Agent and Runner: each Run's tokens, estimated cost, turns and duration from what Claude Code reports, screenshots taken and Previews opened. A User sees it on a Usage page, on each Run and on each Work Item, and may give a Runner a monthly budget that warns in their Inbox at 80% and 100%. Nothing is held back by it: a Runner's only enforced limit stays its Runs at once.

## Decisions

| ADR | Decision |
|---|---|
| 0095 | Execution keeps a Run's turns, duration, tokens per model and cost from Claude Code's `result`, shown as estimates; a Run with no `result` keeps none |
| 0096 | Notices adds Usage up per day by Workspace, Team, Project, Agent and Runner; a Preview opened through Sofa is counted on its way; a Runner's monthly budget warns at 80% and 100% and holds nothing back |

## The demo

Run end to end by the agent, acting as the User: it files the issues, sets the budget and opens the Previews itself, after agreeing the plan with the User. On `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet`, once on a subscription Runner, after milestone 5a's demo:

1. **The page.** The Usage page shows this month for the Workspace, broken down by Project (WEB and DOTNET), by Agent and by Runner. Runs from before 5b are counted as Runs with no figures, and say so.
2. **A Request's cost.** The agent sets the subscription Runner's monthly budget just above what it has spent this month, and labels a Small Request on **DOTNET**, such as *list recipes by preparation time*. Each of its Runs' pages shows its turns, duration, tokens by kind and "≈ $X at API prices"; DOTNET-n's page shows its total.
3. **The budget.** As the Runs end, the Runner crosses 80% and then 100% of its budget; each time a warning appears in the agent's Inbox, and the Runs go on. Runners shows "$X of $Y this month".
4. **Screenshots and Previews.** A Small Request on **WEB** goes through Showcase; its checks' screenshots are counted against WEB, and opening its Preview twice from its guide shows two Previews opened on WEB.
5. **The sums.** The Usage page's figures for that day, by Project, match the sum of those Runs' figures.

The integration suite covers, with the stub Runner: a Run that ends with no `result`, stopped or crashed, counted with no figures; a team Runner's Usage seen by its Team's Users and the Admins only, and a personal Runner's by its owner and the Admins; a budget crossed by one Run warning once for 80% and once for 100%; a new month starting from nothing; and a period and breakdown changed in the address.

## What it builds

### 1. A Run's figures

- Before anything else, one real Run on a subscription Runner and one on an API key show what Claude Code's `result` carries for each (ADR 0095 leaves whether a subscription's has its cost unconfirmed); if a subscription's has none, the slice stops there for the User to choose between a price table of Sofa's own and tokens alone, as the demo's steps 2 and 3 need a cost.
- Execution reads the `result` line of a Run's output as it passes it to Records, and keeps on the Run its turns, duration, tokens per model (input, output, cache read, cache written) and estimated cost. `RunEnded` carries them, with the number of screenshots in its checks. A Run ending with no `result` keeps none.
- A Run's page shows its figures; a Work Item's page its total, its children's included; Runs gains columns for cost and tokens. A cost reads "≈ $X" on an API key Runner and "≈ $X at API prices" on a subscription's.
- These are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** step 2 of the demo, and with the stub Runner a stopped Run shows no figures.

### 2. Usage in Notices and its page

- Notices hears `RunEnded` and adds up, per day in UTC, by Workspace, Team, Project, Agent and Runner: Runs, Runs with no figures, duration, tokens by kind, estimated cost and screenshots.
- A Preview's link in the web client goes through `/api/workspaces/{id}/projects/{key}/work-items/{workItemKey}/preview/openings`: the App Gateway reads its address from the Work Item Flow keeps, sends Notices `CountPreviewOpened` and answers the address, which the web client opens, as a link can't carry the User's token (ADR 0096). Notices counts it against the Work Item's Project.
- Runs that ended before Notices heard `RunEnded` are counted when it starts, from Execution's ended Runs (ADR 0096).
- A **Usage** page in the sidebar shows a period (this month by default, or any month or range) and a breakdown (Project, Agent, Runner, and Team for Admins), each row with its figures and the total, both in the address (ADR 0080). A User sees the Projects they reach and the Runners they own or their Team's; an Admin the whole Workspace.
- The page is screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** steps 1, 4 and 5 of the demo, and with the stub Runner a team Runner's Usage is hidden from a User outside its Team.

### 3. A Runner's budget

- A Runner's card on Runners gains a monthly budget in dollars, empty by default, set by whoever may change the Runner and kept by Notices. Runners shows "$X of $Y this month" beside each Runner with one.
- When a Runner's estimated cost this calendar month (UTC) first reaches 80%, and then 100%, of its budget, Notices puts a warning in the Inbox of its owner, or of the Admins for a team Runner, naming the Runner, what it spent and its budget. Runs go on. The budget is checked as each Run's figures are counted; a budget set, lowered or raised above what was spent warns again for what it reaches after (ADR 0096).
- The budget, the warning and the Runners column are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** step 3 of the demo, and with the stub Runner one Run crossing both thresholds warns twice and a new month warns afresh.

## Out of scope

Holding Runs back at a budget, or a budget per Project, Agent or Team; a subscription's remaining limit, which Claude Code doesn't report to a Worker's sign-in (ADR 0095); exact bills from Anthropic's Admin API; figures for Runs before this milestone, which aren't read back from their transcripts; GitHub API calls, Publishes and other Sofa work counted as Usage; Previews opened outside Sofa or by Runs; Usage of other vendors (milestone 6).

**Shown when:** the demo runs on `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet` on real GitHub, once on a subscription Runner, with the integration suite passing three times in a row on `main`.
