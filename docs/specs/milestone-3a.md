# Milestone 3a: Many agents

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`.

## Goal

Until now every Phase is one Agent's. This milestone lets several Agents work on one Work Item: three Planners propose, the Lead synthesises and they discuss it, and once Implement has opened its pull request a Panel of Reviewers raises Findings that the Lead triages into fixes, follow-ups and dismissals. The pull request still goes to the main branch and a User still merges it on GitHub; splitting into child Work Items is milestone 3b's.

## The demo

On `Couchworks/sofa-trial-web` and `Couchworks/sofa-trial-dotnet`, once on a subscription Runner:

1. On **WEB**, a User labels a Full-Track issue asking for a modest feature, such as *add a sortable list with a filter*. After Spec, three Planners each write a plan at once, as far as the Runner's limit allows, and the Lead synthesises them.
2. In a Discussion round a Planner objects and the Lead revises. The plan waits at its Approve Gate, which shows the Planners' plans, the synthesis, the comments and the revision.
3. The User approves. Implement opens the pull request. Two Reviewers raise Findings; the Lead's triage settles one as fix, one as follow-up, filed as a new unlabelled issue linked to the first, and one as dismiss. Review reports the follow-up on the issue.
4. The Builder fixes, and the next Review comes back clean. The User merges the pull request on GitHub, which finishes the Work Item.
5. On **DOTNET**, a Small-Track issue: the Lead plans alone, and Review runs with the Reviewers.
6. On the Project's page the User lowers Plan's Planners to two and its Discussion rounds to none; the next Request plans that way.

Every Run, every Finding and its settlement are readable on the Work Item's page. A demo can't make a Planner object or a Reviewer raise a Finding on cue, so the integration suite covers each path with the stub Runner, and the demo shows them on real GitHub as they come.

## What it builds

### 1. Several Runs on a Work Item

- Flow follows a Pattern's set of Runs on a Work Item, starting a step's Runs together and moving the Pattern on once every one has ended (ADR 0058). Execution runs them up to their Runner's limit on Runs at once.
- Plan on the Full Track becomes a Panel of the three Planners of `docs/default-flow.md` (simplest thing that works on Sonnet, robust and ready to grow on Opus, the user's experience first on Opus), then the Lead's Synthesis, which keeps, merges and discards parts with reasons. The Small Track plans with the Lead alone, as now.
- A Run gone wrong past its retry limit waits for the delegating User with Retry, and, for a Panel's Run while at least two of the Panel's Runs finished (one for a Small Review), **Go on without it**. A Synthesis or triage gets Retry only.
- The Work Item's page shows each step of a Pattern and its Runs.

**Shown when:** a Full Request's Plan runs three Planners at once on a Runner with a limit of three, and one after another on a limit of one, before its Synthesis.

### 2. Discussion

- After the Synthesis, each Planner comments on it and ends **agrees** or **objects**; the Lead revises and ends **agreed** or **revised**, and may overrule an objection with a reason. When every Planner agrees, the revision is skipped.
- The Discussion ends on **agreed** or when its round limit (default 2) runs out; then the plan goes to its Gate marked as having run out of rounds, with the objections still open beside it.
- The Approve Gate shows the final plan with the Panel's plans, the Synthesis, each round's comments and revisions. Plan's Report stays the final plan.

**Shown when:** with the stub Runner, a Discussion ends by agreement, by every Planner agreeing, and by running out of rounds.

### 3. Review and Findings

- A Review Phase between Implement and waiting for the pull request: a Panel of Reviewers, by default correctness (Opus) and the spec and the Project's standards (Sonnet), with a security Reviewer (Opus) the Project may add, then the Lead's triage (Review-and-triage). Its Sandbox is read-only, on the Work Item's branch.
- A Reviewer's `finish` carries its Findings, each with a title, its detail, an optional place (a file and a range of lines) and whether it is blocking; the triage's `finish` settles every one as fix, follow-up or dismiss with its reason, and Flow refuses a triage that leaves one unsettled (ADR 0059).
- A fix sends the Work Item back to Implement on the same branch and pull request, its Brief listing only the fixes; the next Review runs the whole Panel on the whole diff again, reading earlier Findings and their settlements. Past the fix round limit (default 2) the Work Item waits for its delegating User with **One more round** or **Leave as is**, which turns the fixes still open into follow-ups. Merging the pull request on GitHub finishes the Work Item at any time, as now.
- A follow-up is filed as a new issue in the Request Provider, linked to the Request and the Work Item, without the Project's label.
- The Work Item's page lists every Finding, its Reviewer, its place and its settlement. Review reports to the Request only when a Finding became a follow-up or waits for a User.

**Shown when:** with the stub Runner, a Review settles a fix, a follow-up and a dismissal, the fix round comes back clean, and a Review past its round limit waits in the Inbox.

### 4. A Phase's cast and limits

- A Project's Phase page in the web client: its cast as slots, where a User swaps, removes or adds an Agent (a Panel keeps at least two), Plan's Discussion round limit (0 to 3; at 0 the plan is the Synthesis) and Review's fix round limit. Agents' models and briefs stay editable on each Agent.
- New Projects get the Planners and Reviewers and these casts; a migration gives them to existing Projects, so WEB and DOTNET start on the defaults.

**Shown when:** step 6 of the demo.

## Out of scope

Split, child Work Items, Integration branches, Integrate and merging by Sofa (milestone 3b); Findings as line comments on the pull request; a follow-up as a Work Item in Sofa, which waits for the Validation modes (milestone 4); the Known gaps, and milestone 4 onwards.

**Shown when:** the demo runs on both trial Repositories on real GitHub, once on a subscription Runner, with the integration suite passing several times in a row.
