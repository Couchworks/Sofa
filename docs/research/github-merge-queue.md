# GitHub merge queue and the APIs for merging pull requests

Research for planning milestone 3: how Sofa's GitHub App can land a Request's pull requests safely, and what GitHub's merge queue offers for that. All sources were read on 2026-11-29. They are docs.github.com pages (undated, current on that day) and GitHub Changelog posts (dated). The test organization, Couchworks, is on GitHub Free for organizations, and its repositories are private.

## Summary

- **No merge queue for Couchworks.** Merge queues are available "in any public repository owned by an organization, or in private repositories owned by organizations using GitHub Enterprise Cloud". A private repository of a Free or Team organization cannot use one. A public repository of a Free organization can. [mq-manage] [mq-merge] [mq-ga]
- **No branch protection, rulesets or auto-merge for Couchworks either.** All three are available in public repositories on Free, and in private repositories only on Pro, Team, Enterprise Cloud and Enterprise Server. On a private repository of a Free organization Sofa cannot rely on GitHub to enforce anything on a branch. [protected] [rulesets] [auto-merge] [rest-bp]
- **An installation token can enqueue a pull request.** The REST endpoint `PUT /repos/{owner}/{repo}/pulls/{pull_number}/merge-async` with `merge_action: merge_queue` adds a pull request to the queue. It is documented to work with GitHub App installation tokens and needs "Contents" write. GitHub made it generally available on 2026-10-01 and recommends it over the synchronous REST endpoint and the GraphQL mutations. The GraphQL mutations `enqueuePullRequest` and `dequeuePullRequest` also exist, but their reference doesn't say which App permission they need. [rest-pulls] [async-ga] [gql-pulls] [mq-api]
- **Events**: `merge_group` (`checks_requested`, `destroyed` with `reason` `merged`, `dequeued` or `invalidated`) needs the "Merge queues" repository permission (read) and is delivered to Apps only. `pull_request` has `enqueued` and `dequeued` actions (`dequeued` carries a required `reason`), and `closed` with `merged: true` for a merge. [webhooks] [mq-ga]
- **CI must answer `merge_group`.** The queue waits for required checks on the merge group's own commit, a temporary `gh-readonly-queue/{base_branch}/...` branch. GitHub Actions workflows must add the `merge_group` trigger, otherwise the required check is never reported and the merge fails. What a queue does with no required checks at all is not documented. [mq-manage] [actions-events]
- **A non-default branch can have a queue**, as long as the branch protection rule names it without wildcards. The GraphQL `Repository.mergeQueue` field takes a `branch` argument, and `merge_group` workflows can filter on target branches. [mq-manage] [gql-repos] [actions-events]
- **Without a queue**: the synchronous `PUT .../pulls/{n}/merge` takes `sha` and returns 409 when the head moved and 405 when the merge cannot be performed. `PUT .../update-branch` merges the base into the head, takes `expected_head_sha`, and returns 422 on a mismatch. `POST /repos/{owner}/{repo}/merges` returns 201 (merged), 204 (already merged) or 409 (conflict). `POST .../git/refs` creates a branch at a commit. All of these work with installation tokens. [rest-pulls] [rest-branches] [rest-refs] [perms]

## A. Merge queue

### A1. Availability by plan and visibility

- Docs, "Who can use this feature?", on both merge queue pages: "Pull request merge queues are available in any public repository owned by an organization, or in private repositories owned by organizations using GitHub Enterprise Cloud." [mq-manage] [mq-merge]
- The same sentence is the note on the "Require merge queue" step in "Managing a branch protection rule". [bp-rule]
- The GA changelog (2023-07-12): "Merge queue is available on private and public repos on the GitHub Enterprise Cloud plan" and "all public repos owned by organizations". [mq-ga]
- By plan, then:

  | Plan | Public, organization-owned | Private, organization-owned |
  | --- | --- | --- |
  | Free for organizations | yes | no |
  | Team | yes | no |
  | Enterprise Cloud | yes | yes |

  Repositories owned by a personal account are not covered by either sentence. [mq-manage]
- A ruleset rule for the merge queue became generally available on 2024-07-31. [repo-updates-2024]

### A2. Adding and removing a pull request

- **REST, asynchronous merge** (`PUT /repos/{owner}/{repo}/pulls/{pull_number}/merge-async`) [rest-pulls]:
  - "Merges a pull request into the base branch in the background or adds it to a merge queue."
  - `merge_action`: `direct_merge` merges without the queue, `merge_queue` adds the pull request to the queue, and `default` "uses a merge queue if one is configured for the target branch, or merges directly otherwise". The default is `default`.
  - `sha`: "SHA that pull request head must match to allow merge. If not provided, the current head of the PR at the time of the request will be used; if the PR is pushed in between the merge being requested and being executed, the merge will be cancelled."
  - `commit_title`, `commit_message` and `merge_method` are "Only supported for direct merges". `bypass_rules` (default `false`) bypasses the rules the actor may bypass.
  - Responses: 202 accepted, with a UUID to poll; 200 when the pull request is already merged or already in a queue; 400 when it "cannot be merged (e.g. because it is closed, or still a draft)"; 409 when another asynchronous merge request is pending for it; 403, 404, 422. "Branch protection rules and repository rules are not run at this stage, only basic pull request state checks are performed."
  - `GET .../merge-async/{uuid}` returns `pending`, `merged` (with the merge commit OID), `enqueued` or `failed` (with a message). "An enqueued result is final for the merge queue requests and does not mean the pull request has merged." Results are kept for 24 hours.
  - Tokens: GitHub App user access tokens, GitHub App installation access tokens and fine-grained PATs, with "Contents" repository permission (write). This holds for both the PUT and the GET. [rest-pulls] [perms]
  - The changelog (2026-10-01) calls it "the recommended path for programmatically merging pull requests", instead of "the synchronous REST endpoint or GraphQL mutations", and "the only merge API that supports stacked pull requests". [async-ga]
- **GraphQL** [gql-pulls] [mq-api]:
  - `enqueuePullRequest(input: {pullRequestId, expectedHeadOid, jump})` returns the `mergeQueueEntry`. The docs: "To add a pull request to the queue only if it can be added immediately, without enabling auto-merge, use the `enqueuePullRequest` GraphQL mutation. If the pull request can't be added, the mutation returns an error that explains why." [mq-merge]
  - `dequeuePullRequest(input: {id})` removes a pull request from the queue.
  - `enablePullRequestAutoMerge` on a queue branch: its `commitHeadline`, `commitBody` and `mergeMethod` are ignored "when merging with a merge queue".
  - Read side: `PullRequest.isInMergeQueue`, `isMergeQueueEnabled`, `mergeQueueEntry`. `MergeQueueEntry.state` is one of `AWAITING_CHECKS`, `LOCKED`, `MERGEABLE`, `QUEUED` or `UNMERGEABLE`. `Repository.mergeQueue(branch:)` and `MergeQueue.configuration` expose the settings.
  - The GraphQL reference does not state which App permission these mutations need.
- **Web and CLI**: "Merge when ready" adds the pull request to the queue. If it can't be added yet, GitHub "enables auto-merge and adds the pull request to the queue when requirements are met, even if **Allow auto-merge** is disabled for the repository." `gh pr merge` behaves the same way. The CLI cannot remove a pull request from a queue. [mq-merge] [auto-merge]
- **The synchronous REST merge endpoint** "does not support stacked pull requests or merging with a merge queue". [rest-pulls]
- **Why a pull request leaves the queue** [mq-manage] [mq-merge]:
  - CI reports test failures for a merge group;
  - CI times out, by the configured timeout;
  - a user removes it "via the API or merge queue interface";
  - a "Branch protection failure that could not automatically be resolved".

  Failed required checks and conflicts with the base branch both remove it, and the pull request timeline shows the reason. [mq-manage]

### A3. Events

- **`merge_group`** [webhooks]:
  - Needs "at least read-level access for the "Merge queues" repository permission". It is available to `app` webhooks only, not repository or organization webhooks.
  - `checks_requested`: "This happens when a merge group is created or added to by the merge queue because a pull request was queued. When you receive this event, you should perform checks on the head SHA and report status back using check runs or commit statuses."
  - `destroyed`: "This happens when a pull request is removed from the queue: any group containing that pull request is also destroyed." `reason`: "The group could have been merged, removed from the queue (dequeued), or invalidated by an earlier queue entry being dequeued (invalidated)."
  - In GitHub Actions only `checks_requested` triggers a workflow. `GITHUB_SHA` is "SHA of the merge group" and `GITHUB_REF` is "Ref of the merge group". [actions-events]
- **`pull_request`** (needs "Pull requests" read) [webhooks]:
  - `enqueued`: "A pull request was added to the merge queue."
  - `dequeued`: "A pull request was removed from the merge queue." It carries a required `reason` string, whose values are not listed.
  - `closed`: "If merged is true in the webhook payload, the pull request was merged."
  - Also `auto_merge_enabled` and `auto_merge_disabled`.
- The GA changelog fixed `pull_request.dequeued` to fire "whenever a pull request leaves the queue, including when the queue merges it". It also fixed `push` events for the temporary queue branches. [mq-ga]
- **How a merge by the queue shows up**: once a group's checks pass, "the temporary branch `main/pr-2` will be merged in to the target branch". [mq-manage] By the events above, that means a `pull_request` `dequeued` and a `closed` with `merged: true` for each pull request, a `merge_group` `destroyed` with `reason` `merged`, and a `push` to the base branch. The docs don't describe the push to the base or its order relative to the other events.

### A4. Required checks, CI and configuration

- "A merge queue will wait for required checks to be reported before it can proceed with merging. You must update your CI configuration to trigger and report on merge group events when requiring a merge queue." [mq-manage]
- GitHub Actions: "You **must** use the `merge_group` event to trigger your GitHub Actions workflow when a pull request is added to a merge queue." Without it, "status checks will not be triggered when you add a pull request to a merge queue. The merge will fail as the required status check will not be reported." [mq-manage] [actions-events]
- Other CI: run on pushes to branches that begin with `gh-readonly-queue/{base_branch}`. These "contain a different `sha` from the pull request". [mq-manage]
- Checks and the queue are "coupled and configured under branch protection rules or rulesets". [mq-manage]
- **Settings**, once "Require merge queue" is on [mq-manage] [rest-rules]:

  | Setting | Docs | Ruleset parameter |
  | --- | --- | --- |
  | Merge method | merge, rebase or squash | `merge_method`: `MERGE`, `SQUASH`, `REBASE` |
  | Build concurrency | 1–100 `merge_group` webhooks at once | `max_entries_to_build`, 0–100 |
  | Only merge non-failing pull requests | on: every pull request must pass; off: a failing one may merge if the last in its group passes | `grouping_strategy`: `ALLGREEN` or `HEADGREEN` |
  | Status check timeout | how long to wait before assuming failure | `check_response_timeout_minutes`, 1–360 |
  | Minimum and maximum group size | 1–100 | `min_entries_to_merge`, `max_entries_to_merge`, 0–100 |
  | Wait time | timeout for reaching the minimum group size | `min_entries_to_merge_wait_minutes`, 0–360 |

- Merge limits "do not combine `merge_group` **builds**", they only affect merges to the base. [mq-manage]
- "Jump to the top of the queue" rebuilds all in-progress groups. The GraphQL `enqueuePullRequest` has a `jump` input. [mq-manage] [gql-pulls]

### A5. Non-default branches

- A branch protection rule can target "a specific branch, all branches, or any branch that matches a name pattern". [protected] Rulesets target branches by `fnmatch` patterns, such as `releases/**/*`. [rulesets]
- The one restriction: "A merge queue cannot be enabled with branch protection rules that use wildcard characters (`*`) in the branch name pattern." [mq-manage]
- `Repository.mergeQueue` returns "The merge queue for a specified branch, otherwise the default branch if not provided". [gql-repos]
- A `merge_group` workflow can filter with `branches`. [actions-events]
- A long-lived integration branch can therefore have its own queue, through a rule that names it exactly. The docs give no example of this, though.

## B. Merging without a queue

### B1. Auto-merge

- "Auto-merge for pull requests is available in public repositories with GitHub Free and GitHub Free for organizations, and in public and private repositories with GitHub Pro, GitHub Team, GitHub Enterprise Cloud, and GitHub Enterprise Server." It is not available on a private repository of a Free organization. [auto-merge]
- It must be allowed in the repository settings, unless the branch requires a merge queue. [auto-merge] [auto-merge-repo]
- "The option to enable auto-merge is shown only on pull requests that cannot be merged immediately", for example when a branch protection rule requires reviews or status checks that are not met yet. Auto-merge therefore needs some protection to be useful. [auto-merge]
- "Auto-merge is disabled if someone without write permissions pushes new changes to the head branch or switches the base branch." [auto-merge]
- GraphQL `enablePullRequestAutoMerge` takes `pullRequestId`, `expectedHeadOid`, `mergeMethod`, `commitHeadline`, `commitBody`, `authorEmail` and `includeStack`. [gql-pulls]

### B2. Synchronous merge, `PUT /repos/{owner}/{repo}/pulls/{pull_number}/merge`

- Body: `commit_title`, `commit_message`, `sha` ("SHA that pull request head must match to allow merge"), `merge_method` (`merge`, `squash` or `rebase`). [rest-pulls]
- Responses [rest-pulls]:
  - 200 "if merge was successful", with `sha`, `merged` and `message`;
  - 403, 404;
  - 405 "Method Not Allowed if merge cannot be performed";
  - 409 "Conflict if sha was provided and pull request head did not match";
  - 422 "Validation failed, or the endpoint has been spammed".
- Needs "Contents" write, and works with installation tokens. [rest-pulls] [perms]
- GitHub now recommends the asynchronous API instead (A2). [rest-pulls] [async-ga]
- `GET .../pulls/{n}/merge` returns 204 when the pull request has been merged and 404 when it has not ("Pull requests" read). [rest-pulls]

### B3. Update branch, merge branches, create a branch

- **`PUT /repos/{owner}/{repo}/pulls/{pull_number}/update-branch`** [rest-pulls]:
  - "Updates the pull request branch with the latest upstream changes by merging HEAD from the base branch into the pull request branch."
  - `expected_head_sha`: "If the expected SHA does not match the pull request's HEAD, you will receive a 422 Unprocessable Entity status." It defaults to the current head.
  - Responses: 202 Accepted (with `message` and `url`), 403, 422. The merge happens after the response.
  - Needs "Pull requests" write, and "If making a request on behalf of a GitHub App you must also have permissions to write the contents of the head repository."
- **`POST /repos/{owner}/{repo}/merges`** (`base`, `head` as a branch name or commit SHA, optional `commit_message`) [rest-branches]:
  - 201 "Successful Response (The resulting merge commit)";
  - 204 "Response when already merged";
  - 404 "when the base or head does not exist";
  - 409 "Conflict when there is a merge conflict";
  - 403, 422.
  - Needs "Contents" write. [rest-branches] [perms]
- **`POST /repos/{owner}/{repo}/git/refs`** (`ref` such as `refs/heads/featureA`, which must start with `refs` and contain at least two slashes; `sha`) [rest-refs]:
  - responses 201, 409, 422;
  - it cannot create refs in an empty repository;
  - needs "Contents" write.
- **`PATCH .../git/refs/{ref}`** moves a ref, fast-forward only unless `force: true`. Responses 200, 409, 422. [rest-refs]

## C. Branch protection and rulesets on Free

- Protected branches: "available in public repositories with GitHub Free and GitHub Free for organizations. Protected branches are also available in public and private repositories with GitHub Pro, GitHub Team, GitHub Enterprise Cloud, and GitHub Enterprise Server." The REST reference repeats this. [protected] [rest-bp]
- Rulesets: "available in public repositories with GitHub Free and GitHub Free for organizations, and in public and private repositories with GitHub Pro, GitHub Team, and GitHub Enterprise Cloud." [rulesets]
- The plans page lists "Protected branches" among the "Advanced tools and insights in private repositories" that GitHub Team adds over Free for organizations. Free for organizations gives "unlimited private repositories with a limited feature set". [plans]
- On a private Couchworks repository, then, GitHub offers none of these:
  - required status checks;
  - required reviews;
  - "Require branches to be up to date";
  - auto-merge;
  - a merge queue.

  Anyone, or any App, with write access can push to or merge into any branch.

## Not confirmed

- What a merge queue does when the branch has no required status checks. The docs only say the queue waits for required checks to be reported.
- Which GitHub App permission the GraphQL `enqueuePullRequest` and `dequeuePullRequest` mutations need. "Merge queues" read is documented only for the `merge_group` webhook. The permissions reference lists only REST endpoints and has no "Merge queues" section. The REST `merge-async` path (Contents write) is the documented one for installation tokens.
- Whether a REST or API call can remove a pull request from a queue other than GraphQL `dequeuePullRequest`. `merge-async` only adds, and the docs mention removal "via the API" without naming an endpoint.
- The values of `pull_request.dequeued`'s `reason`.
- The exact order and shape of events when the queue merges: the push to the base branch, `closed`, `dequeued` and `merge_group.destroyed`. The docs say only "merged in to the target branch" and do not describe the push.
- What the synchronous merge endpoint returns when called on a branch that requires a merge queue. The docs say it "does not support" the queue, without an error code.
- What `update-branch` returns, or does, when the base merge conflicts. Only 202, 403 and 422 are documented, and the merge runs after the 202.
- The exact error a private repository of a Free organization gets when an API call tries to create branch protection, a ruleset or auto-merge.
- Whether a queue on a non-default branch behaves any differently from one on the default branch. Nothing says it does, but there is no worked example.

## What this means for Sofa

- On Couchworks as it is (Free, private), Sofa cannot use a merge queue, branch protection, rulesets or auto-merge. Testing any of them needs a public repository in Couchworks, or Team (for protection and auto-merge) or Enterprise Cloud (for a private merge queue).
- Sofa's own guarantee that a pull request lands only on a tested head has to come from conditional APIs, which work on every plan:
  - `PUT .../merge` with `sha` (409 if the head moved);
  - `PUT .../update-branch` with `expected_head_sha` (422 on a mismatch);
  - `POST .../merges` (409 on a conflict);
  - `PATCH .../git/refs` without `force` (fast-forward only).
- Where a queue is available, `merge-async` with `merge_action: default` lets one call work both ways: it enqueues where the base branch has a queue and merges directly where it does not. It needs only "Contents" write, and the outcome still arrives as `pull_request` `closed` with `merged: true`.
- Sofa can treat the merge as done when `pull_request` `closed` arrives with `merged: true`, on any plan. To follow a queue it also needs the "Merge queues" read permission (for `merge_group`) and the `enqueued` and `dequeued` actions. Every repository's CI must then trigger on `merge_group`.
- A long-lived integration branch as a pull request's base is compatible with a merge queue, if the protection rule names the branch exactly. Without a queue, Sofa can keep such a branch up to date itself with `POST .../merges` and `git/refs`.

## Sources

- [mq-manage]: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/configuring-pull-request-merges/managing-a-merge-queue
- [mq-merge]: https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/merging-a-pull-request-with-a-merge-queue
- [bp-rule]: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/managing-a-branch-protection-rule
- [protected]: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches
- [rulesets]: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/about-rulesets
- [auto-merge]: https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/automatically-merging-a-pull-request
- [auto-merge-repo]: https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/configuring-pull-request-merges/managing-auto-merge-for-pull-requests-in-your-repository
- [plans]: https://docs.github.com/en/get-started/learning-about-github/githubs-plans
- [webhooks]: https://docs.github.com/en/webhooks/webhook-events-and-payloads (sections `merge_group`, `pull_request`)
- [actions-events]: https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows#merge_group
- [rest-pulls]: https://docs.github.com/en/rest/pulls/pulls (sections "Merge a pull request", "Merge a pull request asynchronously", "Get the result of an asynchronous merge", "Update a pull request branch", "Check if a pull request has been merged")
- [rest-branches]: https://docs.github.com/en/rest/branches/branches#merge-a-branch
- [rest-refs]: https://docs.github.com/en/rest/git/refs
- [rest-bp]: https://docs.github.com/en/rest/branches/branch-protection
- [rest-rules]: https://docs.github.com/en/rest/repos/rules (rule type `merge_queue`)
- [perms]: https://docs.github.com/en/rest/authentication/permissions-required-for-github-apps (section "Repository permissions for "Contents"")
- [gql-pulls]: https://docs.github.com/en/graphql/reference/pulls (`enqueuePullRequest`, `dequeuePullRequest`, `enablePullRequestAutoMerge`, `MergeQueue*`, `PullRequest`)
- [gql-repos]: https://docs.github.com/en/graphql/reference/repos (`Repository.mergeQueue`)
- [mq-ga]: https://github.blog/changelog/2023-07-12-pull-request-merge-queue-is-now-generally-available/ (2023-07-12)
- [mq-api]: https://github.blog/changelog/2023-04-19-pull-request-merge-queue-public-beta-api-support-and-recent-fixes/ (2023-04-19)
- [repo-updates-2024]: https://github.blog/changelog/2024-07-31-repository-updates-july-31st-2024/ (2024-07-31, seen only in a search summary, not fetched)
- [async-ga]: https://github.blog/changelog/2026-10-01-github-async-merge-api-generally-available/ (2026-10-01)
