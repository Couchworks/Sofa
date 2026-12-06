# Knowledge writes the files, and Code Publishes them as a pull request through its queue

When proposals are accepted, Knowledge reads the binding's Repository at the main branch's head and writes the files they change: a new decision numbered from the highest there, a superseded decision's line, a Term added at the end of its section or redefined in place, creating the folder, the file or the section if missing. It sends Code `PublishKnowledge`, naming the Repository, the main branch's head it wrote them from, the files, and a title and body naming the Work Item and its proposals. Proposals accepted together, as at one plan's Gate, are one Publish.

Code writes one commit with GitHub's Git Data API (a tree with each file's content on the head's tree, a commit, and a new ref `sofa/knowledge/<id>`), records the push as its own (ADR 0065), opens a pull request to the main branch and queues it in its merge queue, which merges one pull request at a time per Repository, roots' and Publishes' alike. If the main branch has moved past the head Knowledge wrote from by the time it merges, Code merges nothing and tells Knowledge, which writes the files again from the new head, renumbering if need be, and sends a new Publish; Code closes the old pull request and deletes its branch. A merge GitHub refuses, such as for a review a branch's rules require, waits in the Inbox of the Project's Admins with the pull request's address, and the proposals stay accepted; a merge on GitHub by a User finishes it the same as Sofa's.

Once merged, Knowledge marks the proposals Published, and Intake posts a Report on the Request's issue naming each with a link to its file.

## Considered Options

- **Knowledge writing to GitHub itself**: one service fewer in the path, but two services pushing to the same Repositories, Code undoing pushes it doesn't know as its own, and two queues merging into one main branch.
- **A Run writing the docs**: the agent could word them, but a Run costs minutes and tokens for what is mechanical, and its Sandbox would need to push to the main branch's neighbourhood.
- **A commit straight to the main branch**: no pull request, but past the checks and rules a Repository puts on it, and with no place for a User to see what Sofa changed.
- **Rebasing the commit on a moved head**: keeps the pull request, but a decision's number taken in between needs the file renamed and its links rewritten, which is writing it again.

## Consequences

- Code gains GitHub's Git Data calls and a push reason for Knowledge's commits; the App's `contents: write` already covers them.
- A Repository requiring reviews on its main branch needs the App as a bypass actor, for pull requests only, or a User merging each Publish.
- A Publish never joins an Integration branch, so a decision agreed in a plan stays agreed if the code after it is Corrected (ADR 0002).
