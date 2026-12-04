# Under Autonomous a follow-up is a Work Item of its Request

ADR 0059 left where a follow-up goes by Validation mode to milestone 4. Under Gated it stays a new issue filed in the Request Provider without the Project's label, for a User to delegate (ADR 0063). Under Autonomous Flow makes it a Work Item of the same Request instead, with no issue of its own (ADR 0001): a root Work Item, numbered from the Project's counter, delegated by the same User, on the Small Track, starting at Plan with the Finding as its Brief, linked to the Work Item and Finding it came from. It has its own Integration branch from the main branch, its Showcase and its Validation, and merges as any Autonomous root does; its Reports go to the Request's issue, naming it. A Request with follow-up Work Items is done only when every one of its roots is.

## Considered Options

- **A child of the Work Item that raised it**: it would sit under what it follows from, but that Work Item has merged or is about to, and a child merges into an Integration branch that by then is gone.
- **A new Request filed and labelled at once**: one root per Request kept, but every Finding settled as a follow-up would become an issue in the Request Provider, which ADR 0001 keeps agent-sized work out of.

## Consequences

- A Request may now have several root Work Items: its first and its follow-ups; the index keeping one root per Request holds for roots that aren't follow-ups.
- A Request's issue gets Reports from each of its roots, and its state, where Sofa keeps it, follows the last to finish.
- A follow-up of a follow-up is made the same way.
