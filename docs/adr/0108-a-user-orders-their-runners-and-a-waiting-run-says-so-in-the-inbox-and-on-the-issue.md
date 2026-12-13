# A User orders their Runners, and a waiting Run says so in the Inbox and on the issue

A Run spends the delegating User's personal Runner of its vendor, or else their Team's (ADR 0009), and waits when its vendor has no Runner it may spend (ADR 0097). With one Runner per vendor nothing chose between them. A User may now hold an Anthropic subscription on a Worker and an API key on Managed Agents (ADR 0103), and some Runs may not go off the box at all (ADR 0109).

So a User puts **their personal Runners of a vendor in an order** on Runners, and a Team's Admins put the Team's in one; a new Runner goes last. A Run takes the first Runner in the delegating User's order, then the Team's, that it may spend, skipping Runners on Managed Agents for a Local-only Run or a Showcase Run (ADR 0105); if that Runner is at its limit, the Run waits for it, rather than moving down the order as load changes, as ADR 0097 has for vendors.

A Run that waits because **no Runner it may spend exists**, such as a Local-only Run whose User holds only Runners off the box, or a pinned Run whose vendor they hold none of, says why: its Work Item's page and Runs show *Waiting for a Runner* with the reason; the delegating User gets an Inbox item, live, linking Runners and the Request's mark; and Intake posts a comment on the Request's issue naming the User, with an @-mention when their GitHub account is linked, which it edits to say the Run started once it does. The Inbox item clears itself then. A Run waiting for a full Runner says nothing more than today.

## Considered Options

- **The first Runner with room**: busy Runners used fully, but which Runner, and so which place and credentials, a Run spends would hang on load.
- **A Project choosing Managed Agents**: one switch, but whose credentials a Run spends is the delegating User's to choose (ADR 0009), not the Project's.
- **The Inbox alone**: nothing on the issue, but a User who doesn't watch Sofa never learns their Request stopped.
- **Refusing the Run**: a User's decision forced at once, but a Run that never started anywhere has done nothing wrong; it is waiting for a Runner, as a pinned Run does.

## Consequences

- Existing Runners keep the order they were added in.
- A Run's Runner is fixed when it starts; reordering touches only Runs started after it.
- The issue's comment is a Report-like comment Intake keeps one of per waiting Run, and inherits the Known gap of a comment posted twice on a crash.
