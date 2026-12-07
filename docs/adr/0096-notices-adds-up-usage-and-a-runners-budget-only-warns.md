# Notices adds up Usage, and a Runner's budget only warns

Usage stays in Notices, as ADR 0012 has it. Notices hears `RunEnded` with its figures (ADR 0095), which names the Run's Agent and Runner and when it ended, and `CountPreviewOpened`, and adds them up per day in UTC: Runs, Runs with no figures, duration, tokens by kind, estimated cost, screenshots and Previews opened. It keeps a day's sums by Project, Agent and Runner; the Workspace's are its Projects' added up, and a Team's its team Runners', the Runs on personal Runners making a row of their own. A Run counts only once it has run on a Runner, on the day it ended, and once only: Notices keeps the id of each Run and each opening it counted. The App Gateway reads Usage for a period and a breakdown, naming its rows.

Runs that ended before Notices heard `RunEnded`, those from before 5b among them, are counted when Notices starts: it reads Execution's ended Runs and counts those it hasn't, a Run from before 5b's first slice as a Run with no figures.

A Preview is opened through Sofa: the web client's link to a Preview posts to `/api/workspaces/{id}/projects/{key}/work-items/{workItemKey}/preview/openings`, naming the guide it was opened from if any; the App Gateway reads the Preview's address from the Work Item Flow keeps, as Code told it, sends Notices `CountPreviewOpened` and answers the address, and the web client goes there. A link can't carry the User's token, which the web client sends in a header, so the address is answered rather than redirected to. A Preview opened from its address directly, in a new tab, or by a Run, isn't counted.

A User sees every Project's and Agent's Usage, as every User reaches every Project, and the Runners they own and their Teams'; an Admin every Runner and the breakdown by Team. Notices decides it, from the User's standing in Identity and each Runner's owner in Execution.

A Runner may have a monthly budget in dollars, set in its dialog by whoever may change the Runner and kept by Notices. When a Runner's estimated cost this calendar month (UTC) first reaches 80% and then 100% of it, Notices puts a warning in the Inbox of its owner, or of its Team's Admins for a team Runner. Runs go on regardless; a Runner's only enforced limit stays its Runs at once.

## Considered Options

- **A redirect from `/api/…/preview`**: a plain link, but a link sends no token, and a token in the address would land in the browser's history and in request traces.
- **Execution republishing every ended Run on start**: one path for counting, but Flow, Code and Knowledge hear `RunEnded` too; a read of Execution's ended Runs touches only Notices.
- **A Usage service of its own**: a clean home, but one more service to run for what is a few tables of sums, while Notices already sends what the Inbox says about them.
- **Adding up Execution's Runs as a page is read**: no store, but a read across months of Runs on every visit, and screenshots and Previews opened have no home in Execution.
- **A budget that holds Runs back**: it would keep spending under a limit, but a Pattern half done, such as a Panel with one plan made, would wait indefinitely; what to stop, and who lets it go on, is a design of its own.

## Consequences

- Usage outgrowing Notices becomes a service of its own, which ADR 0012 foresaw; its events don't change.
- A budget is checked when a Run's figures arrive, so a Run that spends a lot crosses 100% only as it ends.
- Notices reads every ended Run of Execution each time it starts; a Workspace with many more Runs needs that read paged, or remembered once caught up.
- Each Agent belongs to one Project, so the breakdown by Agent names each with its Project's key.
