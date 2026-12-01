# Integrate is entered only when its work comes

ADR 0061 has an Integrator resolve conflicts on Integration branches. The Integrator's Phase, Integrate, comes after Review in a Project's Flow, but no Work Item goes there by the Flow's order: Flow skips it when it looks for the next Phase, so an unsplit Work Item and a child still await their pull request after Review. A Work Item enters Integrate in three ways:

- **A child's conflict.** When a queued child's pull request no longer merges into its Integration branch, whether Code's check after a sibling's merge or GitHub refusing Sofa's merge says so, the child enters Integrate and an Integrator Run starts on it. Its `finish` ends `integrated`, and the child is queued again without a new Review.
- **The root's conflict.** When the root's pull request no longer merges into the main branch, the root enters Integrate again with an Integrator Run, which merges the main branch into the Integration branch; the root then awaits its pull request again.
- **The root's last child done.** The root enters Integrate with no Run once every child is done, and Code opens its pull request from there, so a split root no longer waits for its pull request in Plan.

A Work Item whose pull request still conflicts after its Integrator resolved it three times in a row, counted since its last Review, waits for a User's Resolve instead, as an unsplit Work Item's conflict does. A Project whose Flow has no Integrate leaves every conflict to a User.

The Integrator's Run pushes its own branch, `sofa/<key>`, which is the child's branch on a child and the Integration branch on the root, and the branches beyond it that ADR 0061 allows: the Integration branch and every child's branch of its Request. Flow names those on the Run it starts (`StartRun.AlsoPushes`), Execution passes them when it asks Code for the Run's token, and Code keeps them on the Run's grant, refusing them for any Sandbox but the Integration branch's. Its Sandbox installs, builds and tests as Implement's does, reaching the package registries, without screenshots.

Projects made before Integrate get the Integrator, on Sonnet, and Integrate when Flow starts, as milestone 3a's Projects got Plan's Planners and Review.

## Considered Options

- **Integrate in the Flow's order**, after Review: one rule for every Phase, but every child and unsplit Work Item would pass through a Phase that has nothing to do unless something conflicts.
- **The Integrator as a Run of Implement**, as a User's Resolve is: no new Phase, but its cast, Sandbox and Brief differ from the Builder's, and a Project could no longer change the Integrator's cast or Gate on its own.
- **No limit on integrations in a row**: a conflict that the Integrator can't resolve, or that comes back with every push, would spend Runs without end.
- **Code working out the children's branches itself**, from the merge queue and the Integration branches it made: no new field on a Run, but Code would need to know a Request's children, which only Flow keeps.

## Consequences

- An Integrator Run and the Builders of the same Repository can each end the others when one of them pushes where it shouldn't, as any Runs able to push there can (ADR 0044).
- A root's pull request still conflicting after its Integrator pushed is noticed only when Code's answer changes; one that conflicted before and still does sends no new event, and the root waits for its pull request without a User being told.
- The Phase a User sees on a split root is Integrate from its last child's merge until its pull request is merged.
