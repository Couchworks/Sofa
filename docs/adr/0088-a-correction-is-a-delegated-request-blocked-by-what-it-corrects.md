# A Correction is a delegated Request Blocked by what it corrects, and a blocked Request starts from its blockers' Integration branches

Validation never re-runs finished work, so a User who doesn't accept a Request files a Correction: from the Validation guide, saying what to change and, if they like, which check failed. Intake files it as a new issue in the Request's Repository, carrying the Project's label, so it is delegated at once, by the User who filed it, linking the Request it corrects; Flow makes it Blocked by that Request. It goes through the Flow from Triage like any Request.

Blocks between Requests come with it. A User adds or removes one on a root's page, between Requests of the same Project, and Flow refuses one that would close a cycle; Sofa adds one for a Correction; an Agent adding one waits. A blocked Request's Phases before Implement run at once. Implement starts once every Request blocking it has reached Validate or merged, and Code makes its Integration branch by merging their Integration branches, or the main branch for those already merged; a conflict there goes to the Integrator (ADR 0061). When a blocking Request's Integration branch moves afterwards, the Integrator merges it into the blocked one, whose Showcase then runs again (ADR 0087). A blocked Request never merges into the main branch before the Requests blocking it, whatever its mode: an Autonomous Request blocked by a Gated one waits in Validate for that one's Accept. Its pull request goes to the main branch, its diff showing its blockers' work until they merge.

Under Gated, the corrected Request stays on its Integration branch, so its work never reaches the main branch without its Correction unless a User Accepts it alone. Under Autonomous it has already merged, and the Correction starts from the main branch, its Block only recording what it corrects.

## Considered Options

- **Sending the Request back to Implement with the User's comment**: no new Request, but it re-runs finished work, and the Correction's own spec, plan and Review would have nowhere to live.
- **Filing the Correction without the label**, for a User to delegate as follow-ups are: one more choice for a User, who has just written what to change.
- **Stacked pull requests**, each based on its blocker's Integration branch: a diff of the Request's own work only, but GitHub retargets or closes a pull request whose base branch merges or goes, so Sofa would have to keep each base right.

## Consequences

- Blocks, until now only between children of one Split (ADR 0064), now relate root Work Items too, kept on the blocked root as the Requests blocking it.
- A blocked Request may wait in Spec or Plan's Gate long after its blockers finished, or reach Implement only once they have.
- The Integrator now merges a blocking Request's Integration branch into a blocked one's. Its Run is the blocked root's, so the branch it pushes is its own; its Brief names the blocking branches, and a push to one of them is caught as any push outside its grant.
- A Correction may itself be corrected, making a Stack of three or more.
