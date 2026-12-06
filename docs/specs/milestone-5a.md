# Milestone 5a: Knowledge

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 4b.

## Goal

A Run knows what its Project decided only from the Request, the Contributions before it and whatever its clone happens to hold. A plan lists the decisions it makes in prose, "each marked as new", and approving it puts them nowhere: the next Request decides again, maybe otherwise, and a User without Sofa can't find what was agreed.

This milestone gives a Project Knowledge in a Repository of its own choosing, as ADR 0002 has it: numbered decisions in a folder and a glossary of Terms, by default `docs/adr/` and `CONTEXT.md` as in Sofa itself. Runs read it through three tools. Spec and the plan propose new decisions and Terms; a User accepts them by approving the plan with them unchanged, or one by one in the Inbox; and Sofa Publishes what is accepted as a pull request of its own that it merges into the main branch. Milestone 5b, Usage, follows.

## Decisions

| ADR | Decision |
|---|---|
| 0092 | A Project's Knowledge binding names a Repository, a decisions folder and a glossary file, and is off until a User sets it; Runs read Knowledge through `read_glossary`, `list_decisions` and `read_decision`, which Knowledge answers from the main branch's head, kept until it moves |
| 0093 | Spec and a plan's final Run send decisions and Terms as structured `proposals` with `finish`; approving the plan accepts those left ticked and unedited; every other proposal waits in the Inbox to be accepted, edited and accepted, or rejected with a reason; no Work Item waits for one; Knowledge keeps their state |
| 0094 | Knowledge writes the files; Code commits them with Git Data on a branch of their own, opens a pull request and merges it through its queue; a moved main branch has Knowledge write them again |

## The demo

Run end to end by the agent, acting as the User: it files the issues, ticks and unticks proposals, approves, accepts and rejects itself, after agreeing the plan with the User. On `Couchworks/sofa-trial-web`, once on a subscription Runner:

1. **The seed.** The agent commits to WEB's main branch `docs/adr/0001-the-list-keeps-its-filters-in-the-address.md` and a `CONTEXT.md` of three Terms (such as **Item**, **List** and **Filter**, each with what to avoid), and sets WEB's Knowledge binding in its settings, keeping the defaults.
2. **Reading.** It labels a Full Request touching filtering, such as *let a User save a filter and pick it again*. Triage and Spec run; the Spec's transcript shows `read_glossary` and `list_decisions` called, and its spec uses the seeded Terms. The Spec proposes one Term, such as **Saved filter**, which waits in the Inbox as "Proposal from WEB-n".
3. **The plan's shortcut.** The plan follows ADR 0001, keeping a saved filter's choice in the address, and proposes two decisions, such as *saved filters live in the browser's storage* and *a saved filter is named by the User*. At the plan's Approve Gate WEB-n's page lists both, ticked; the agent unticks the second and approves. Sofa opens `sofa/knowledge/…`'s pull request adding `docs/adr/0002-saved-filters-live-in-the-browsers-storage.md` and merges it; the issue gets a Report naming it with a link. The unticked decision waits in the Inbox. The Request goes on through Implement and Review meanwhile.
4. **The Inbox.** The agent edits the Term's definition and accepts it, which Publishes it into `CONTEXT.md` in a pull request Sofa merges; it rejects the second decision, *a name is asked only once two are saved*, and WEB-n's page shows it rejected with the reason. WEB's settings list the Project's proposals: one Published decision, one Published Term, one rejected.
5. **Read back.** A later Small Request on WEB, such as *clear a saved filter*, reads `docs/adr/0002` through `read_decision`, which its transcript shows, and its plan follows it.

The integration suite covers, with the stub Runner and a fake GitHub: a Project with no binding, whose tools say so and whose `finish` with `proposals` is refused; `proposals` from a Panel's Planner refused; a proposal superseding a decision, which marks it superseded; a Term redefining one in place; a Publish whose main branch moved, written again from the new head and renumbered; a merge GitHub refuses waiting in the Admins' Inbox; a merge on GitHub finishing a Publish; and a plan sent back, whose proposals stay proposed until the next plan.

## What it builds

### 1. The Knowledge binding and reading it

- A Project's settings gain **Knowledge**: off until a User turns it on, with the Repository (one the Project's Connection reaches, its code Repository by default), the decisions folder (`docs/adr/`) and the glossary file (`CONTEXT.md`). Flow keeps it with the Project's bindings and carries it in `ProjectBound`; Knowledge keeps a copy (ADR 0034).
- Knowledge reads the binding's Repository at its main branch's head through a Connections token: the decisions folder's file names and first headings, and the glossary file. It keeps what it read under that head's commit, fetching again after a push to the main branch.
- The Agent Gateway serves `read_glossary`, `list_decisions` and `read_decision(number)` to every Run, in every Sandbox, answered by Knowledge over HTTP. For a Project with no binding, each answers that the Project keeps no Knowledge.
- The Brief names the tools when the Project keeps Knowledge; Spec's, Plan's and Review's default instructions ask the Agent to follow what is decided and use the glossary's Terms.
- The settings section is screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** steps 1 and 2 of the demo show the tools read on WEB, and with the stub Runner a Project with no binding answers that it keeps none.

### 2. Proposals

- `finish` gains `proposals`: decisions (title, context, decision, considered options, consequences, and optionally the number superseded) and Terms (name, definition, words to avoid, section, and optionally the Term redefined). Execution accepts them from Spec and from a plan's Solo, Synthesis and revision Runs only, and only for a Project keeping Knowledge; Plan's instructions ask for decisions there rather than in prose marked "new".
- Knowledge keeps each proposal with its Work Item, Run and state (proposed, accepted, rejected with its reason, Published with its pull request).
- `read_work_item` gains a section listing the Work Item's proposals, their state and any reason.
- A Work Item's page shows its proposals under the Contribution that made them, each with its state.

**Shown when:** steps 2 and 3 of the demo show a Spec's Term and a plan's two decisions proposed, and with the stub Runner a Planner's proposals are refused.

### 3. Accepting: the plan's Gate and the Inbox

- A plan at an Approve Gate lists its proposals, each ticked, with an edit beside each. **Approve** sends `ApprovePhase` with the proposals held back (unticked or edited); Flow approves, and Knowledge marks the rest accepted by that User and Publishes them together.
- Every proposal held back, every Spec's proposal and every proposal of a plan whose Gate isn't Approve go to the Inbox of the Project's Users as "Proposal from WEB-n", showing the proposal and the Work Item it came from, with **Accept**, **Edit and accept** and **Reject**, which asks for a reason.
- A plan sent back leaves its proposals proposed; they stay in the Inbox, and the next plan may propose them again.
- A Project's page lists its proposals by state, open ones first.
- The Gate's list, the Inbox item and the Project's proposals are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** steps 3 and 4 of the demo, and with the stub Runner a plan sent back keeps its proposals proposed.

### 4. Publishing

- Knowledge writes the files of what's accepted from the main branch's head: a decision numbered from the highest there, as `NNNN-slug.md` in Sofa's shape; `Superseded by ADR NNNN.` under a superseded one's title; a Term at the end of its section, or in place of the one it redefines; the folder, file or section made if missing. It sends Code `PublishKnowledge`.
- Code writes one commit through Git Data on `sofa/knowledge/<id>`, keeps it as its own push (ADR 0065), opens its pull request and merges it through the merge queue. If the main branch moved past the head Knowledge wrote from, Code merges nothing, closes the pull request and deletes its branch, and Knowledge writes the files again and sends a new Publish. A merge GitHub refuses waits in the Admins' Inbox; a merge on GitHub by a User finishes the Publish.
- Once merged, the proposals are Published, and Intake posts a Report on the Request's issue naming each, with a link to its file.

**Shown when:** steps 3 to 5 of the demo, and with the stub Runner and a fake GitHub a moved main branch has the decision renumbered and a refused merge waits in the Inbox.

## Out of scope

Confluence and every other Knowledge Provider, and a search over Knowledge (milestone 6); a Knowledge Repository shared by several Projects or the whole Workspace; proposals from Implement, Review or Showcase; changing or deleting Knowledge in Sofa other than by a proposal; Knowledge read by Triage beyond what its tools give; agents proposing Blocks; Usage (milestone 5b).

**Shown when:** the demo runs on `Couchworks/sofa-trial-web` on real GitHub, once on a subscription Runner, with the integration suite passing three times in a row on `main`.
