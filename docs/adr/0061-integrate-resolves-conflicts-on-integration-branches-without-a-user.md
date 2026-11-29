# Integrate resolves conflicts on Integration branches without a User

ADR 0056 left a User's **Resolve** for a pull request into the main branch and Integrate's handling of conflicts for milestone 3. On an Integration branch Sofa resolves a conflict on its own. When a child's pull request no longer merges into its Integration branch, such as after a sibling merged, a Run of the Integrator starts: it merges the Integration branch into the child's branch, resolves the conflict, runs the tests and pushes, and the child goes back into the merge queue (ADR 0060) without a new Review; the Integrator's Contribution says what it resolved and how. When the root's pull request no longer merges into the main branch, the Integrator merges the main branch into the Integration branch the same way. An Integrator Run that fails past its retry limit, or asks a Question, leaves the work waiting for a User.

The Integrator's Sandbox pushes to the Integration branch and to the branches of its Request's children, and to nothing else; Code's grant for its token names those branches, so a push elsewhere is caught (ADR 0044). The Integrator never rebases or force-pushes.

## Considered Options

- **Resolve for every conflict**, as on the main branch: no Run spent on a conflict a person might fix, but on an Integration branch no person is working, and the Request would stop at every sibling's merge.
- **Resolving on the Integration branch alone**, merging the child into it there: one place for every conflict, but the Integration branch would carry a resolution no Review and no queue saw.

## Consequences

- Pull requests into the main branch of an unsplit Work Item keep ADR 0056's Resolve.
- A child's resolution is reviewed only by its Integrator's tests and the Contribution a User can read afterwards.
- A Run's own branch (ADR 0044) is no longer only `sofa/<key>`: an Integrator's covers several branches.
