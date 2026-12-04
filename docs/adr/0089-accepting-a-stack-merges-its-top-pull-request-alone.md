# Accepting a Stack merges its top pull request alone

Accepting a Request accepts every Request of its Stack not yet accepted, and they reach the main branch in order. A blocked Request's Integration branch already holds the work of every Request blocking it (ADR 0088), so Sofa merges the Stack by merging the accepted Request's pull request alone, at the head it was accepted for: the main branch goes from before the Stack to after it in one merge, and never holds a corrected Request without its Correction. Sofa then marks each Request below it Accepted, by the same User and Accept, and closes their pull requests with a comment naming the merge, if GitHub hasn't already shown them merged.

Accepting a Request lower in a Stack merges that Request's pull request alone, and those above it keep waiting; their Integration branches already hold its work, so nothing changes for them but a smaller diff. Accepting a Request whose blockers are not all accepted is an Accept of each of them, shown to the User before they confirm.

## Considered Options

- **Merging each pull request of the Stack in order**: each Request's merge on its own pull request, but the main branch would hold each lower Request's work alone between merges, a corrected Request among them.
- **Squash-merging the Stack**: one commit, but the lower Requests' commits would never reach the main branch, so GitHub could never show their pull requests merged.

## Consequences

- A lower Request's pull request ends closed, not merged, unless GitHub marks it merged once its head is in the main branch, which wasn't confirmed.
- The merge commit's message names every Request of the Stack it brings in.
- Withdrawing a Stack's Accept withdraws it from every Request it accepted.
