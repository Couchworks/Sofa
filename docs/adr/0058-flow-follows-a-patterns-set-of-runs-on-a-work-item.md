# Flow follows a Pattern's set of Runs on a Work Item

A Phase's Pattern asks for several Runs: a Panel's one per Agent of its cast, then a Synthesis, a Discussion's round of comments and its revision, a Review's Reviewers and their triage. Flow now keeps, on each Work Item, the step of the Pattern it is in and every Run of that step it follows, rather than one Run (ADR 0048). It starts a step's Runs together, and Execution runs as many at once as their Runner's limit allows, the rest waiting their turn as any Run does. Flow moves the Pattern on when it has heard `RunEnded` for every Run of the step: each that finished gives its Contribution and Outcome to the next step, whose Briefs name them. A Run gone wrong is followed into its retry as before; past its retry limit the Work Item waits for its delegating User, who may Retry it or, for a Panel's Run while at least two of that Panel's Runs finished (one for a Small Track's Review), **Go on without it**. A Synthesis, a revision or a triage is never gone on without.

A Discussion round ends by its Outcomes: each Planner's comment ends **agrees** or **objects**, and the Lead's revision **agreed** or **revised**. When every Planner agrees, the round skips the revision and the plan stands. The Discussion ends on **agreed**, or when its round limit runs out, and the plan then goes to its Gate marked as having run out of rounds, its open objections beside it.

## Considered Options

- **One Run at a time, a Pattern's Runs one after another**, keeping ADR 0048 as it is: simpler to follow and lighter on a subscription's rate limit, but a Panel would take as long as all its Runs together, and the Runner's limit on Runs at once, already its owner's say, would mean nothing on one Work Item.
- **A Run per Agent for the whole Phase**, keeping its session through rounds: ruled out by ADR 0010.

## Consequences

- ADR 0048's "a Work Item runs one Run at a time" no longer holds; everything else of it does: Flow still moves only on `RunEnded` for a Run it follows.
- A Panel on a subscription Runner with a limit of one still runs, one Run after another.
- A Phase's cast and round limits are a Project's to change in the web client; a Panel needs at least two Agents.
- The Inbox's Run gone wrong gains **Go on without it** where it applies.
