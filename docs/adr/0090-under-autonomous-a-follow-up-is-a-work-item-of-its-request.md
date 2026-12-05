# Under Autonomous a follow-up is a Work Item of its Request

ADR 0059 left where a follow-up goes by Validation mode to milestone 4. Under Gated it stays a new issue filed in the Request Provider without the Project's label, for a User to delegate (ADR 0063). Under Autonomous Flow makes it a Work Item of the same Request instead, with no issue of its own (ADR 0001): a root Work Item, numbered from the Project's counter, delegated by the same User, on the Small Track, starting at Plan with the Finding as its Brief, linked to the Work Item and Finding it came from. Its Plan runs at once, but it then waits *Blocked* in Plan until the root it follows up has reached the main branch, so its own Integration branch starts from a main branch holding the work its Finding is about. It has its Showcase and its Validation, and merges as any Autonomous root does; its Reports go to the Request's issue, naming it, each kept under its own key. It takes no Blocks of its own, and stands in no Stack. A Request with follow-up Work Items is done only when every one of its roots is.

## Considered Options

- **A child of the Work Item that raised it**: it would sit under what it follows from, but that Work Item has merged or is about to, and a child merges into an Integration branch that by then is gone.
- **A new Request filed and labelled at once**: one root per Request kept, but every Finding settled as a follow-up would become an issue in the Request Provider, which ADR 0001 keeps agent-sized work out of.

## Consequences

- A Request may now have several root Work Items: its first and its follow-ups; the index keeping one root per Request holds for roots that aren't follow-ups.
- A Request's issue gets Reports from each of its roots, and its state, where Sofa keeps it, follows the last to finish: Intake closes it only once every root is done. Only the last root still open names the issue with a closing keyword, so a merge on GitHub doesn't close it early: Code takes the keyword off the root's pull request when a follow-up is made, and names the issue in the last one's.
- A follow-up of a follow-up is made the same way.
