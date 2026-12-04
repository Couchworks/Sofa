# Milestone 4b: Validate

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 4a.

## Goal

After milestone 4a a User reads a Request's Validation guide and its Preview, and then still merges its pull request on GitHub, or doesn't and has nowhere to say why. Sofa can't merge anything into the main branch, nor relate one Request to another.

This milestone makes Validation Sofa's own. A Project's Validation mode decides how finished work reaches its main branch: **Gated**, waiting on its Integration branch until a User Accepts it, or **Autonomous**, merging when its Flow ends and waiting Unverified for Validation afterwards. Sofa merges into the main branch itself. A User who doesn't accept files a Correction, a Request Blocked by the one it corrects that builds on its work; with Blocks between Requests come Stacks, accepted whole or in part.

## Decisions

| ADR | Decision |
|---|---|
| 0087 | Sofa merges the root's pull request into the main branch through its queue, at the head Showcase judged; Gated waits for an Accept, Autonomous merges and waits Unverified; an Accept stands for one head; a User's merge on GitHub counts as their Accept |
| 0088 | A Correction is filed from the guide as a delegated issue Blocked by the Request it corrects; a blocked Request's Integration branch merges its blockers', and never reaches the main branch before them |
| 0089 | Accepting a Stack merges its top pull request alone; accepting lower in it leaves those above waiting |
| 0090 | Under Autonomous a follow-up is a root Work Item of the same Request, on the Small Track from Plan |

There is no Reopen: an Accepted Request stays accepted, and a problem found later is a new Request or a Correction filed from the finished root's page.

## The demo

On `Couchworks/sofa-trial-web`, with the Previews of milestone 4a, once on a subscription Runner:

1. **WEB** is Gated. A User delegates a Small Request, such as *add a switch between a light and a dark theme*. After Showcase the root waits in Validate; the Inbox shows "Validate WEB-n" with its guide.
2. The User doesn't accept it and files a Correction from the guide: *the switch should remember the choice after a reload*. Sofa files a new issue with the Project's label, linking WEB-n, and its root WEB-m is Blocked by WEB-n; WEB-n's page shows it waits for its Correction.
3. WEB-m runs through the Flow. Its Integration branch starts from `sofa/WEB-n`, its Preview shows both changes, and its guide shows the choice kept after a reload. Nothing of either has reached the main branch.
4. The User Accepts WEB-m, which accepts the Stack. Sofa merges WEB-m's pull request alone, which brings in both; WEB-n is marked Accepted and its pull request closed, naming the merge. Both issues get their Reports.
5. A User labels another Small Request with `sofa:autonomous`. After Showcase Sofa merges it on its own; it waits in the Inbox as Unverified, and the User Accepts it afterwards.

The integration suite covers, with the stub Runner: accepting the lower Request of a Stack while the upper keeps waiting; a User's merge on GitHub counted as their Accept; an Accept withdrawn before its merge; an Accept voided by a moved head and asked again; a blocking Request's branch moving under a blocked one; an Autonomous Request blocked by a Gated one waiting for its Accept; a Block that would close a cycle refused; and a follow-up becoming a Work Item under Autonomous.

## What it builds

### 1. Validate and the Validation modes

- A Project's settings gain its Validation mode, Gated for new and existing Projects. A root's page shows its Request's mode and lets a User override it; Intake reads `sofa:gated` and `sofa:autonomous` on the issue as the same override, the last change winning.
- A root enters Validate after Showcase, or where Showcase is skipped, after Review or its last child. Under **Gated** it waits there, with "Validate WEB-n" in the Inbox of the Project's Users opening its guide, and **Accept** and **File a Correction** beside it; an Accept names the head it was given for and queues the merge, and the delegating User's Inbox shows it until it merges. Under **Autonomous** Flow queues the merge at once.
- Code merges roots' pull requests into the main branch through its merge queue, one at a time per Repository, at the head the root was judged at. A merged Gated root finishes Accepted; a merged Autonomous root finishes Unverified, and "Validate WEB-n" stays in the Inbox until a User Accepts it or files a Correction.
- An Accept can be withdrawn until its merge starts. A head moved since the Accept voids it and sends the root back to Showcase. A merge refused for a conflict goes to the Integrator, as for children. A root whose pull request a User merged on GitHub finishes Accepted, by the Sofa User linked to their GitHub account or by their login.
- Accepting, withdrawing and merging post Reports on the issue. The pull request names its issue with a closing keyword, so a merged root's issue closes (the Known gap *A split Request's issue left open*).

**Shown when:** steps 1 and 5 of the demo, and with the stub Runner an Accept voided by a moved head is asked again and a merge on GitHub finishes the root Accepted.

### 2. Blocks between Requests and Corrections

- A root's page lists the Requests blocking it and blocked by it, and a User adds one from a picker of the Project's Requests or removes one; Flow refuses a cycle. Blocks on roots are kept like the children's (ADR 0064), naming Requests.
- A blocked Request's Triage, Spec and Plan run at once; its Implement starts once every Request blocking it is in Validate or merged. Code makes its Integration branch by merging theirs, or the main branch for merged ones; a conflict starts the Integrator. A blocking Request's Integration branch moving afterwards starts an Integrator Run on the blocked Request, whose grant names both branches, and then its Showcase again.
- A blocked root waits in Validate, whatever its mode, until every Request blocking it has merged or merges with it.
- **File a Correction**, on a guide in Validate or on a finished root's page, asks what to change and which checks failed. Intake files the issue in the Request's Repository with the Project's label, delegated by the filing User, linking the Request; Flow makes the Correction's root Blocked by the Request it corrects. A Gated Request stays waiting, its page naming its Correction.

**Shown when:** steps 2 and 3 of the demo, and with the stub Runner a Block that would close a cycle is refused and a moved blocking branch is merged into the blocked one.

### 3. Stacks

- A root's page shows its Stack: the Requests below and above it, each with its Phase and whether it is accepted.
- Accepting a Request whose Stack has unaccepted Requests below it shows them before the User confirms. Code merges the accepted Request's pull request alone; Flow marks each Request below it Accepted by the same Accept, and Code closes their pull requests with a comment naming the merge if GitHub hasn't shown them merged (ADR 0089). Withdrawing that Accept withdraws it from all of them.
- Accepting a Request lower in a Stack merges it alone; those above keep waiting, their pull requests' diffs shrinking.
- The Stack, the Accept dialog and the Validate Inbox item are screenshotted in light, dark and at 390 px from the fake API (ADR 0082).

**Shown when:** step 4 of the demo, and with the stub Runner accepting the lower of two leaves the upper waiting.

### 4. Follow-ups under Autonomous

- A Finding settled as a follow-up on a Request whose mode is Autonomous becomes a root Work Item of the same Request (ADR 0090): Small Track, from Plan, the Finding as its Brief, its own Integration branch, Showcase and Validation. Under Gated it is filed as an issue, as now.
- The Request's page and issue list its follow-up Work Items, and the Request is done when all its roots are.

**Shown when:** with the stub Runner, an Autonomous Request's follow-up runs as a Work Item and merges on its own.

## Out of scope

Agents adding Blocks, from Triage, Spec or Plan; Blocks across Projects; filing a Correction or Accepting from a comment on the issue; stacked pull requests; keeping an Accept across a merge of the main branch that leaves the Request's diff the same; a Review of the root's whole pull request; Usage (milestone 5); the Known gaps *A slow merge* and *A Request across several Repositories*, which now hold for the main branch too.

**Shown when:** the demo runs on `Couchworks/sofa-trial-web` on real GitHub, once on a subscription Runner, with the integration suite passing three times in a row on `main`.
