# Sofa merges children into the Integration branch through its own merge queue

When an approved plan Splits a Work Item into two or more children, Code makes the root's Integration branch, `sofa/<root key>`, from the main branch. Each child's Builder opens its pull request into the Integration branch, named by the child's key. Once a child's Review ends without a fix, Flow queues its pull request, and Sofa merges it itself: one merge at a time per Integration branch, in the order the children were queued, each merge asking GitHub to merge only at the head its Review, or an Integrator after it, left. A head that moved since leaves the child to be reviewed again; a pull request that no longer merges goes to Integrate (ADR 0061). A child is done when its pull request is merged, and a child Blocked by others starts Implement only once every one of them is done, from the Integration branch as it then is. When every child is done, Sofa opens the root's pull request from the Integration branch to the main branch, which a User merges on GitHub until the Validation modes of milestone 4.

GitHub's merge queue isn't relied on. It exists only in public repositories of an organisation, or private ones under GitHub Enterprise Cloud, and on a private repository of a Free organisation GitHub enforces no branch protection, ruleset or auto-merge either (`docs/research/github-merge-queue.md`). Code merges through GitHub's asynchronous merge with its default action, which goes through a queue where the branch has one and merges directly where it doesn't, with the head Sofa expects.

## Considered Options

- **GitHub's merge queue**: GitHub tests each merge group before merging, but not on Couchworks' private repositories or any on Free or Team, and it waits for required checks that a Project may not have.
- **A User merging each child on GitHub**: no merging by Sofa before milestone 4, but a User's step per child for work no User reviews by hand, which is what Review is for.
- **Sofa merging children in checkouts of its own**: ruled out by ADR 0019.

## Consequences

- Only a merge of the root's pull request into the main branch finishes the Request (milestone 1b); a child's merge into its Integration branch finishes only the child.
- A Repository's main branch is still reached only by a User's merge in milestone 3b.
- The path through GitHub's merge queue stays untested until a Project's Repository has one.
- Blocks now relate Work Items as well as Requests.
