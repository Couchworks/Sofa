# A plan's children are checked at `finish` and made as Work Items of the root's Request

The 3b spec has Flow check a plan's children before its Gate: no cycles, and Blocks only to children of the same list. Flow only hears of a Run once it has ended, so, as ADR 0063 found for a triage's settlements, a refusal there would leave the Lead nothing to put right but a User's Retry. So the check moves to `finish`: a Run writing the plan (Plan's Solo, its Synthesis and a Discussion's revision) passes the children in `finish`'s `children`, each with its title, what it covers, the spec's acceptance criteria it meets, and the children blocking it by their place in the list, from 1; Execution refuses a list with a cycle, a child blocked by itself or by a place the list doesn't have, or a child without a title or what it covers, naming the problem, so the Run corrects it in its next turn. No other Run passes children. The rule lives in `Sofa.Contracts`, as `PlannedChildren`, where Flow reads it too, and Execution keeps the children on the Run and puts them on `RunEnded`; Flow keeps them on its own record of the Run.

When the plan goes on from its Gate, whether approved, Auto or left Unverified, and lists two children or more, Flow Splits the Work Item. The children are Work Items like any other, with the root as their parent: each takes the next number from the Project's counter, such as `WEB-14` and `WEB-15` under `WEB-13`, shares the root's Request, delegating User and Track, keeps its place in the plan, what it covers, its acceptance criteria and the children blocking it, and starts at the Phase after Plan, unless blocked. A Request still has one root Work Item: the index keeping a Request to one Work Item now holds for Work Items without a parent only. A plan of one child or none sends the root on as before.

## Considered Options

- **Flow refusing the plan after its Run ended**, as the spec put it: nothing new for Execution, but a cycle would always end in a User's hands, though the Lead could have taken out a Block in one more turn.
- **Children as a list on the root**, not Work Items of their own: no new Work Items for Flow's steps, Reports and pages to tell apart, but each child is built, reviewed, retried and waited on exactly as a Work Item is, and its pull request is linked by its own key (ADR 0047).
- **A Request of their own for each child**: a child would fit every place that expects one Work Item per Request, but ADR 0001 keeps agent-sized pieces of work out of the Request Provider.

## Consequences

- A Run started before this lists no children, and its plan goes on unsplit.
- A child's messages name the root's Request: its Reports go to the root's issue, so Intake keeps a child's Report comment by the child's key, and a child entering a Phase doesn't relabel the issue.
- A Split takes its children's numbers from the Project's counter before it saves them, so a Split that fails to save leaves a gap in the numbers.
- Blocks between Work Items are kept on the blocked child as the ids of the children blocking it, within one Split only.
