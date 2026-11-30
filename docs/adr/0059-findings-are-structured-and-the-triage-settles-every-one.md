# A Review's Findings are structured, and its triage settles every one

A Reviewer's Run hands its Findings to `finish` as a list, each with a title, its detail, where it is when it has a place (a file and a range of lines), and whether the Reviewer holds it **blocking** or not. Sofa numbers each Finding on the Work Item. The Lead's triage Run then settles every Finding of the round by its number as **fix**, **follow-up** or **dismiss**, each with its reason, and may overrule a Reviewer's blocking; Flow refuses a triage that leaves a Finding unsettled or names one it doesn't have. A fix sends the Work Item back to Implement as a round, whose Brief lists only the fixes, and the next Review's Reviewers read the earlier Findings and how they were settled, so a dismissed one isn't raised again. Past the round limit the Work Item waits for its delegating User with **One more round** or **Leave as is**, which turns the fixes still open into follow-ups.

## Considered Options

- **Findings as prose in the Reviewer's Contribution**, the Lead's triage another prose Contribution: nothing new for `finish`, but no way to tell that every Finding was settled, to list a fix in the next Brief, or to file a follow-up from it.
- **A Finding per Run**: each Finding a record of its own from the start, but a Run makes one Contribution (ADR 0010), and a Reviewer finding five issues would need five Runs.

## Consequences

- `finish` takes Findings for a Review Run and their settlements for a triage Run; other Phases' Runs pass neither.
- A follow-up becomes something Sofa files: in milestone 3a, a new issue in the Request Provider, linked to the Request and the Work Item and without the Project's label, so a User decides whether to delegate it. Where it goes by Validation mode comes with milestone 4.
- Every Finding, its Reviewer, its place and its settlement show on the Work Item's page; Review reports to the Request only when a Finding became a follow-up or waits for a User.

Execution, not Flow, refuses a triage that leaves a Finding unsettled, at `finish`, and Intake files the follow-ups: ADR 0063.
