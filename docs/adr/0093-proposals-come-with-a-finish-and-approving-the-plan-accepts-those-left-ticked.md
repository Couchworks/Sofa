# Proposals are part of a Spec's or plan's finish, and approving the plan accepts those left ticked

Spec and the Run that writes a plan's final text (Solo, the Synthesis, or the Lead's revision) may send `proposals` with `finish`, as a plan sends its children (ADR 0064); a Planner of a Panel, a Discussion comment and every other Phase may not, and Execution refuses them. A proposal is either:

- **a decision**: its title, context, decision, considered options and consequences, and optionally the number of the decision it supersedes; or
- **a Term**: its name, definition, the words to avoid, the glossary section it belongs in, and optionally the existing Term it redefines.

Execution checks them at `finish` against the Phase and the Project having a Knowledge binding, and Knowledge keeps each from then on, with its Work Item, its Run and its state: **proposed**, **accepted**, **rejected** (with the User's reason), **Published** (with its pull request). Its text stays in the Run's Contribution in Records too; Knowledge owns its state. This narrows ADR 0012, which listed proposals under Records.

A plan at an Approve Gate shows its proposals, each ticked. Approving the plan sends the ones still ticked and unedited to Knowledge as accepted by that User, which Publishes them together. A proposal the User unticks or edits, every proposal of a Spec, and every proposal of a plan whose Gate isn't Approve wait in the Inbox as "Proposal from WEB-n" for the Project's Users, with **Accept**, **Edit and accept** and **Reject**, which asks for a reason. Sending the plan back settles none of its proposals; the next plan proposes again.

No Work Item ever waits for a proposal. A proposal stays open after its Request is done, and later Runs read each proposal of their Work Item with its state and any reason through `read_work_item`.

## Considered Options

- **Approving the plan accepts all it proposes**: one click, but a User who disagrees with one decision must send back a plan they'd otherwise approve.
- **No shortcut**: every proposal in the Inbox, which `CONTEXT.md`'s Publish ruled out, and a User approving a plan reads its decisions twice.
- **A Gate waiting for its proposals**: proposals would be settled before work builds on them, but agents would wait for Users where no Gate says so.
- **Proposals from any Phase**: Implement and Review do find things worth deciding, but the plan is where decisions are made and approved; anything later is a Finding.

## Consequences

- `ApprovePhase` carries the proposals held back, by id; an approval without them, from an older client or a Gate on another Phase, holds none back.
- Plan's instructions ask for proposals in `proposals` rather than in prose marked "new".
- A proposal accepted from the Inbox after a later one Published is numbered at its own Publish, not at its proposal.
