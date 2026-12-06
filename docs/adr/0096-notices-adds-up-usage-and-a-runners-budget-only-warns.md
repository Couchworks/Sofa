# Notices adds up Usage, and a Runner's budget only warns

Usage stays in Notices, as ADR 0012 has it. Notices hears `RunEnded` with its figures (ADR 0095) and `PreviewOpened`, and adds them up per day in UTC by Workspace, Team, Project, Agent and Runner: Runs, Runs with no figures, duration, tokens by kind, estimated cost, screenshots and Previews opened. The App Gateway reads them for a period and a breakdown.

A Preview is opened through Sofa: the web client links to `/api/workspaces/{id}/work-items/{key}/preview`, where the App Gateway reads the Preview's address from Code, sends Notices `CountPreviewOpened` and redirects. A Preview opened from its address directly, or by a Run, isn't counted.

A User sees Usage for the Projects they reach and the Runners they own; a Team's Runners for the Team's Users; the whole Workspace and every Runner for its Admins.

A Runner may have a monthly budget in dollars, set in its dialog by whoever may change the Runner and kept by Notices. When a Runner's estimated cost this calendar month (UTC) first reaches 80% and then 100% of it, Notices puts a warning in the Inbox of its owner, or of its Team's Admins for a team Runner. Runs go on regardless; a Runner's only enforced limit stays its Runs at once.

## Considered Options

- **A Usage service of its own**: a clean home, but one more service to run for what is a few tables of sums, while Notices already sends what the Inbox says about them.
- **Adding up Execution's Runs as a page is read**: no store, but a read across months of Runs on every visit, and screenshots and Previews opened have no home in Execution.
- **A budget that holds Runs back**: it would keep spending under a limit, but a Pattern half done, such as a Panel with one plan made, would wait indefinitely; what to stop, and who lets it go on, is a design of its own.

## Consequences

- Usage outgrowing Notices becomes a service of its own, which ADR 0012 foresaw; its events don't change.
- A budget is checked when a Run's figures arrive, so a Run that spends a lot crosses 100% only as it ends.
