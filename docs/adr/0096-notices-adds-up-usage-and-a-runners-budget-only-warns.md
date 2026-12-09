# Notices adds up Usage, and a Runner's budget only warns

Usage stays in Notices, as ADR 0012 has it. Notices hears `RunEnded` with its figures (ADR 0095), which names the Run's Agent and Runner and when it ended, and `CountPreviewOpened`, and adds them up per day in UTC: Runs, Runs with no figures, duration, tokens by kind, estimated cost, screenshots and Previews opened. It keeps a day's sums by Project, Agent, Runner, vendor and model; the Workspace's are its Projects' added up, and a Team's its team Runners', the Runs on personal Runners making a row of their own. A Run counts under the vendor it ran on and the model it started with (ADR 0097), which `RunEnded` names, all its figures under that one model, even a Claude Code Run whose subagents used another, so the rows of each breakdown add up to the same total; a Run whose model has no price in Sofa's table (ADR 0100) counts its tokens and as a Run without a price. A Run counts only once it has run on a Runner, on the day it ended, and once only: Notices keeps the id of each Run and each opening it counted. The App Gateway reads Usage for a period and a breakdown, naming its rows.

Runs that ended before Notices heard `RunEnded`, those from before 5b among them, are counted when Notices starts: it reads Execution's ended Runs and counts those it hasn't, a Run from before 5b's first slice as a Run with no figures. Notices marks each Run it counts by vendor and model; one counted before it kept them, before 6a's fourth slice, is added to its vendor and model on the day it ended when Notices next starts, from the same read of Execution's ended Runs, which name both, Runs from before 6a as Anthropic's on the model their Agent named.

A Preview is opened through Sofa: the web client's link to a Preview posts to `/api/workspaces/{id}/projects/{key}/work-items/{workItemKey}/preview/openings`, naming the guide it was opened from if any; the App Gateway reads the Preview's address from the Work Item Flow keeps, as Code told it, sends Notices `CountPreviewOpened` through its outbox (ADR 0069) without waiting for Notices to count it, and answers the address at once, and the web client goes there. Notices counts each opening once, by its id, whenever it arrives. A link can't carry the User's token, which the web client sends in a header, so the address is answered rather than redirected to. A Preview opened from its address directly, in a new tab, or by a Run, isn't counted.

A User sees every Project's and Agent's Usage, as every User reaches every Project, and the Runners they own and their Teams'; an Admin every Runner and the breakdown by Team. Notices decides it, from the User's standing in Identity and each Runner's owner in Execution.

A Runner may have a monthly budget in dollars, in whole cents, set on Runners by whoever may change the Runner and kept by Notices, which asks Execution for the Runner's owner and Identity whether the User is an Admin; who may change a Runner is its owner's rule in Contracts, which Execution asks too. When a Runner's estimated cost this calendar month (UTC) first reaches 80% and then 100% of it, Notices puts a warning in the Inbox of its owner, or of the Workspace's Admins for a team Runner, naming the Runner, what it spent and its budget. Runs go on regardless; a Runner's only enforced limit stays its Runs at once.

The budget is checked as each Run's figures are counted, when Notices hears `RunEnded` and when it catches up on start, for a Run that ended this month: Notices adds the Run's cost to what the Runner spent this month and warns for each threshold it reaches that it hasn't warned for this month, so one Run crossing both warns twice. Each warning is an Inbox item of the Run that crossed it. A new month starts from nothing and warns afresh, and the Inbox shows a budget's warnings only in the month they were raised. A budget set where there was none warns as the Runner's next Run is counted for every threshold it then reaches, so a budget set below what was already spent still warns; a budget changed keeps a threshold warned only while what was spent still reaches it under the new budget, so one raised above what was spent warns again as it is reached, and one lowered warns for what it newly reaches. Clearing the budget removes it.

## Considered Options

- **A redirect from `/api/…/preview`**: a plain link, but a link sends no token, and a token in the address would land in the browser's history and in request traces.
- **Execution republishing every ended Run on start**: one path for counting, but Flow, Code and Knowledge hear `RunEnded` too; a read of Execution's ended Runs touches only Notices.
- **A Usage service of its own**: a clean home, but one more service to run for what is a few tables of sums, while Notices already sends what the Inbox says about them.
- **Adding up Execution's Runs as a page is read**: no store, but a read across months of Runs on every visit, and screenshots and Previews opened have no home in Execution.
- **A budget warning at each threshold once a month, whatever its changes**: simpler, but a budget raised after its warning would stay silent as the Runner reached the new one.
- **Any change to a budget warning afresh**: simpler too, but nudging a budget already passed would warn again for what the User has just seen.
- **A budget that holds Runs back**: it would keep spending under a limit, but a Pattern half done, such as a Panel with one plan made, would wait indefinitely; what to stop, and who lets it go on, is a design of its own.

## Consequences

- Usage outgrowing Notices becomes a service of its own, which ADR 0012 foresaw; its events don't change.
- A budget is checked when a Run's figures arrive, so a Run that spends a lot crosses 100% only as it ends.
- A warning raised while Notices catches up on start puts the item in the Inbox without telling the web client live; it shows when the Inbox is next read.
- Notices reads every ended Run of Execution each time it starts; a Workspace with many more Runs needs that read paged, or remembered once caught up.
- Each Agent belongs to one Project, so the breakdown by Agent names each with its Project's key.
