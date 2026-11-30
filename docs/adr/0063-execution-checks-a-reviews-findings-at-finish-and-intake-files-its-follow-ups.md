# Execution checks a Review's Findings at `finish`, and Intake files its follow-ups

ADR 0059 makes Findings structured and has Flow refuse a triage that leaves one unsettled. Flow only hears of a Run once it has ended, so a refusal there would leave the triage nothing to put right: its Run is over, and Flow could only wait for a User. So the check moves to `finish`, where the Run can still correct itself. `StartRun` of a triage names the Findings it settles, by their numbers, beside its step of the Pattern (ADR 0062); Execution keeps them on the Run and its retries, and refuses a `finish` that leaves one unsettled, names one the round doesn't have, settles one twice, or settles one as anything but `fix`, `follow-up` or `dismiss` or without a reason. A Reviewer's Findings are checked there too: each has a title and its detail, and lines only within a file, in order. Only a Reviewer's Run in Review passes `findings`, and only a triage passes `settlements`. Execution keeps both on the Run and puts them on `RunEnded`, from which Flow numbers the Findings on the Work Item and settles them.

A follow-up is something Sofa files, not a Run: Flow asks Intake, which owns the Request Provider, to file it with `FileFollowUp`, and Intake files a new issue in the Request's Repository, with no label, linking the Request and the Work Item, and answers `FollowUpFiled` with the issue's address, which Flow keeps on the Finding. Intake keeps each follow-up it filed by its Work Item and Finding, so a message delivered twice files one issue. Review's Report is made from the Work Item's Findings, not from a Contribution: Flow posts it when a follow-up is filed and when the Work Item waits for a User past its fix round limit, and Intake edits the one Review comment on the issue each time.

A Review's Runs read the Work Item's branch: the Review Phase has a Sandbox of its own, read-only on the Work Item's branch, for which Code issues a token that only reads and names the branch to check out, and which allows `gh pr view` and `gh pr diff`.

## Considered Options

- **Flow refusing an unsettled triage after it ended**, as ADR 0059 first put it: nothing new for Execution, but the triage would always end in a User's hands, though the Run could have settled what it missed in one more turn.
- **The Agent Gateway asking Flow at `finish`** which Findings the round has: no copy of the numbers in Execution, but every `finish` would wait on a read across services, and a triage's retry could see a different round.
- **The triage filing its follow-ups itself** with `gh issue create`: no new message, but a read-only Run would need a token that writes issues, and a Run that ended before filing them would leave follow-ups settled and never filed.

## Consequences

- A Run started before this settles nothing and raises nothing; its `RunEnded` carries neither.
- A Reviewer's Findings live in two places for a while: on its Run in Execution and on the Work Item in Flow, which numbers them.
- A follow-up filed on GitHub whose `FollowUpFiled` is lost is filed again only if `FileFollowUp` is delivered again; Intake then answers with the issue it filed before.
- A round in which no Reviewer raises a Finding has no triage: the Review ends there.
