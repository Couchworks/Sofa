# Code knows its own pushes by the commit each leaves

Code judges every `push` event made by Sofa's GitHub App, undoing one to a branch that is no running Run's own (ADR 0044). Milestone 3b has Code push too, with no Run behind it: it makes a Split's Integration branch, `sofa/<root key>`, from the main branch, and merges each child into it through its merge queue (ADR 0060). GitHub names Sofa's App for those pushes as it does for a Run's, so Code would undo its own work and end every Run able to push to the Repository.

So Code keeps each push it makes itself as the ref and the commit it leaves there, as it already kept its undoings: a made Integration branch at the main branch's head, read before the branch is made, and a merge at its merge commit. A `push` event leaving that ref at that commit is Code's own: it is not judged, and the record is spent. A merge's commit is known only once GitHub has made it, which it does in the background, so while Code is merging into a branch a push to that branch by the App waits, being judged again every three seconds, until Code has heard how its merge went, up to a minute; it is then judged as any other. Every other push by the App to an Integration branch is caught as before: no Run's own branch is an Integration branch, so a Builder pushing there leaves its Sandbox.

## Considered Options

- **Allowing every push to an Integration branch while its Request is split**: no records, but a Run pushing there would go unnoticed, and the Integration branch would carry work no Review and no queue saw.
- **A grant of Code's own**, as a Run's, naming the Integration branch: it fits the judging as it is, but a grant allows a branch for as long as it lasts, not one commit, so it has the same hole.
- **Asking GitHub after each push** whether its commit is the merge of a pull request Code merged: exact, but a call to GitHub per push, and nothing to ask for a made branch.

## Consequences

- `undone_pushes` becomes `pushes_by_code`, each with why Code made it: an undoing, an Integration branch or a merge.
- A Run pushing to a branch while Code merges into it is caught up to a minute late; it can't be told from the merge until then.
- A push GitHub never sends leaves its record behind; nothing reads a spent or stale record but a push leaving the same ref at the same commit.
- The Integrator (ADR 0061) pushes to the Integration branch through a grant naming it, as a Run's own branch, not through these records.
