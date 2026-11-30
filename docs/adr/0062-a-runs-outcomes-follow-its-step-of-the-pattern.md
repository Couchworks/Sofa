# A Run's Outcomes follow its step of the Pattern, which Execution keeps

Until now a Run's Outcomes were its Phase's: Execution checked `finish` against them and listed them in the Brief, knowing only the Run's Phase. A Discussion's Runs are in Plan but don't end it: a Planner's comment ends **agrees** or **objects**, and the Lead's revision **agreed** or **revised** (ADR 0058). So `StartRun` now names the step of the Pattern the Run belongs to (Solo, Panel, Synthesis, Comment or Revision), Execution keeps it on the Run and its retries, and the Outcomes a Run takes are those of its Phase and step: a comment's and a revision's are their own, every other step's are its Phase's. Execution lists them in the Brief and refuses any other in `finish`, and Flow reads a Run's Outcome by the same step.

A Discussion that ends puts the Phase's own Outcome, `planned`, on its Phase's end, from the Run whose Contribution is the final plan: the Synthesis when every Planner agrees in the first round, or else the last revision.

## Considered Options

- **The Outcomes listed in `StartRun`**, Flow sending the names and meanings it accepts: Execution would know nothing of Patterns, but every Run would carry a copy of what `PhaseOutcomes` already says, and a Run's Outcomes could drift from what Flow reads.
- **Every Outcome in Plan's list**, `planned`, `agrees`, `objects`, `agreed` and `revised` together: nothing new for Execution, but a Planner's comment could end `planned` and a Synthesis `agrees`, which Flow would only find out once the Run had ended, and every Brief in Plan would list Outcomes its Run must not use.

## Consequences

- A Run started before this is a Solo Run, as every Run was.
- Review's Reviewers and triage (milestone 3a's next slice) take Outcomes of their own steps the same way.
- The stub Worker picks an Outcome named by `STUB: outcome …` only when its Brief offers it, so one Agent's instructions can name the Outcome of each of its steps.
