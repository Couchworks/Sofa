# Code asks GitHub whether a pull request still merges, and Resolve sends it back to the Builder

GitHub sends no event when a pull request starts to conflict: a merge into the main branch only pushes the main branch. So Code asks. When the default branch of a Repository it holds is pushed to, by anyone, Code checks every open pull request it keeps there into that branch. It checks a pull request again when that pull request is opened or pushed to. A check reads the pull request from GitHub. GitHub works out whether it merges after it is asked, answering `mergeable: null` meanwhile, so Code asks again a few seconds later, up to a limit. A pull request whose answer changes becomes `PullRequestConflicting` or `PullRequestMergeable`.

Flow moves a Work Item waiting for its pull request to its delegating User's Inbox when that pull request conflicts. A User's **Resolve** starts a new Run of Implement, cast as before, whose Brief says its pull request conflicts with the main branch: merge the main branch into its own branch, resolve the conflict, run the tests, push, and open no new pull request. When that Run finishes, the Work Item waits for its pull request again. If the pull request merges again before a User resolves it, such as when someone fixed it by hand, the Work Item goes back to waiting for its pull request without a Run.

## Considered Options

- **Resolving on its own, without a User**: no Inbox step, but a Run spending a subscription or a key on every conflict, even one a person is already fixing. Integrate's own handling of conflicts in milestone 3 decides that for Integration branches.
- **Rebasing instead of merging the main branch in**: a tidier history, but a force-push to a branch a User may have looked at, and the Sandbox allows no force-push.
- **Checking on a timer**: no webhook needed, but a call per open pull request on every tick, and a conflict noticed late.

## Consequences

- Code now hears every push to a default branch, not only those made by Sofa's App.
- A check spends a few GitHub calls per open pull request each time the main branch moves.
- A conflict GitHub takes longer to work out than Code asks for is noticed only at the next push to the main branch or to the pull request.

Integration branches: ADR 0061.
