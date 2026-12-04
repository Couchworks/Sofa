# Sofa merges into the main branch, and an Accept stands for the head it saw

ADR 0060 left the root's pull request to a User's merge on GitHub until the Validation modes. Now Sofa merges it, through the merge queue it already runs for children: one merge at a time per Repository's main branch, through GitHub's asynchronous merge with its default action, each only at the head of the Integration branch that Showcase judged, or Review where the Project has no Showcase. When it is queued depends on the Request's Validation mode, which its Project sets, Gated by default, and a Request overrides on its root's page or with the label `sofa:gated` or `sofa:autonomous` on its issue:

- **Gated:** the root waits in Validate until a User with access to the Project Accepts it. The Accept names the head it was given for, and queues the merge. The merge finishes the root **Accepted**.
- **Autonomous:** Flow queues the merge as the root enters Validate. The merge finishes the root **Unverified**, and it waits in the Inbox for a User's Validation; an Accept then marks it Accepted, with nothing more to do.

A User may withdraw an Accept until its merge starts. A head that has moved since the Accept, whether an Integrator merged the main branch in or a blocking Request's branch moved under it, voids the Accept: Showcase runs again on the new head, and a Gated root waits for Validation again, because the User accepted other code. A User's own merge of the root's pull request on GitHub counts as their Accept, given by the Sofa User linked to their GitHub account or, without one, recorded by their GitHub login; it finishes the root Accepted under either mode. Changing a waiting root's mode takes effect at once: to Autonomous queues its merge.

## Considered Options

- **Keeping an Accept when only the main branch moved**, the Request's own diff unchanged: fewer Validations asked twice, but telling the two apart reliably means comparing diffs across a merge, and a merge of the main branch can change what the Request's code does.
- **A User's merge on GitHub as an override**, leaving the root Unverified: Sofa's record would be exact, but under Gated a root would then show as never accepted though a User chose to merge it.
- **Squash-merging into the main branch**: one commit per Request, but different from how children merge, and a Stack's lower Requests would no longer be found in the main branch by their commits.

## Consequences

- A Repository's main branch is now reached without a User only under Autonomous; under Gated it still takes a User's Accept or merge.
- Branch protection that requires a review blocks Sofa's merge, and the root waits in Validate; a Project wanting Sofa to merge leaves the review to Validation.
- The Known gaps *A slow merge* and *A root still conflicting after its Integrator* now hold for the main branch too.
- Accepting, withdrawing and merging each post a Report on the Request's issue.
