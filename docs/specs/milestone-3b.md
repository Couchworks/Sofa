# Milestone 3b: Many Work Items

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 3a.

## Goal

A Request bigger than one pull request is split by its plan into child Work Items, which are built and reviewed at once where nothing blocks them, merged by Sofa into the Request's Integration branch one at a time, with conflicts resolved by an Integrator rather than a User. The Integration branch then reaches the main branch as one pull request, which a User merges on GitHub until milestone 4's Validation modes.

## The demo

On `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet`, once on a subscription Runner:

1. On **WEB**, a User labels a Full-Track issue sized to split, such as *add a settings page with a theme switch and a font-size choice*. The plan lists three children, the third Blocked by the first. The User approves; Sofa makes the children and the Integration branch, and reports the Split on the issue.
2. The two unblocked children are implemented and reviewed at once, each with its pull request into `sofa/WEB-n`. Sofa merges the first to come back clean; the second now conflicts, as both touch the settings index.
3. The Integrator merges the Integration branch into the second child's branch, resolves the conflict, runs the tests and pushes, and Sofa merges it.
4. The blocked child starts from the Integration branch, is reviewed and merged.
5. Sofa opens the root's pull request to the main branch and reports it. The User merges it on GitHub; the root finishes and the issue closes.
6. On **DOTNET**, a Request whose plan splits nothing goes through as in milestone 3a.

The conflict is staged by asking for children that share a file. The integration suite covers every path with the stub Runner, including a root pull request that conflicts with the main branch.

## What it builds

### 1. Split

- The Lead's final Synthesis carries the children in its `finish`, each with a title, what it covers, the spec's acceptance criteria it meets, and the children it is Blocked by. Flow checks the list before the Gate: no cycles, and Blocks only to children of the same list.
- The Approve Gate shows the children and their Blocks with the plan; the User approves or sends it back with a comment. Editing children by hand waits.
- Approving makes the children, numbered from the Project's counter under the root (such as `WEB-14` and `WEB-15` under `WEB-13`), with no issue of their own (ADR 0001), and their Blocks. A plan of one child or none sends the root through Implement and Review itself, as in milestone 3a.
- The root's page lists its children, each with its Phase, what it waits for and its pull request, and the Integration branch. A child waiting for a User shows in the Inbox by its key and its root's.
- The root's issue gets a Report when the Split happens and one when the root's pull request opens; a child's Review reports there, naming the child, only as in milestone 3a. Follow-ups from a child link to the root's issue.

**Shown when:** with the stub Runner, an approved plan makes its children and Blocks, a plan with a cycle is refused before its Gate, and a plan of one child runs unsplit.

### 2. The Integration branch and Sofa's merge queue

- On a Split of two or more children, Code makes `sofa/<root key>` from the main branch. Each child's Builder works on `sofa/<child key>` from the Integration branch and opens its pull request into it (ADR 0060).
- A child whose Review ends without a fix is queued; Sofa merges queued children one at a time per Integration branch, in order, each only at the head its Review or an Integrator left, through GitHub's asynchronous merge with its default action. A moved head sends the child back to Review. A merged child is done.
- A child Blocked by others starts Implement once each of them is done; children blocked by nothing run at once, up to the Runner's limit.
- Once every child is done, Integrate runs on the root and Sofa opens the root's pull request from the Integration branch to the main branch. The children's Reviews stand for it; the User merges it on GitHub, which finishes the root and its Request.

**Shown when:** with the stub Runner, three children with a Block merge into their Integration branch in order and the root's pull request opens.

### 3. Integrate

- A child's pull request that no longer merges into its Integration branch starts a Run of the Integrator (Sonnet), which merges the Integration branch into the child's branch, resolves the conflict, runs the tests and pushes; the child is queued again without a new Review (ADR 0061).
- The root's pull request that no longer merges into the main branch, as Code notices (ADR 0056), starts an Integrator Run that merges the main branch into the Integration branch the same way.
- The Integrator's Sandbox pushes to the Integration branch and its Request's children's branches only. An Integrator Run gone wrong past its retry limit, or asking a Question, waits for the delegating User. Unsplit Work Items keep Resolve.
- New Projects get the Integrator; the migration of milestone 3a's casts adds it to existing ones.

**Shown when:** steps 2 and 3 of the demo, and with the stub Runner a root pull request that conflicts with the main branch is resolved without a User.

## Out of scope

Blocks between Requests and Stacks, Integration branches starting from other Requests', Showcase and the Validation modes, and Sofa merging into the main branch (milestone 4); GitHub's merge queue on a Repository that has one, which Code's merge already goes through but no test covers; a Review of the root's whole pull request; editing a plan's children by hand. The caught push that ends every Run able to make it becomes likelier with children pushing at once, and stays a Known gap for an investigation of its own.

**Shown when:** the demo runs on both trial Repositories on real GitHub, once on a subscription Runner, with the integration suite passing several times in a row.
