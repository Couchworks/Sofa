# What Contracts holds, and how messages are named

`Sofa.Contracts` holds only what crosses between services:

- messages and HTTP bodies used by at least two assemblies;
- the names of queues and exchanges, in `SofaServices` and `SofaEvents`;
- rules two services must agree on, each named by its ADR: secret scrubbing (ADR 0043), the checks Execution makes at `finish` (ADR 0063, 0064), and the tools a Sandbox allows (`SofaTools`).

A type sits in the folder of the service that receives it when it is a command, and of the service that publishes it when it is an event. Commands are imperative (`StartRun`), events past tense (`RunEnded`), and a command's reply is `<Thing>Answer`. A command is answered only by a reply to its sender; a fanout event that only the sender reads, as `IntegrationBranchMade` and `PullRequestMergeRefused` were, becomes a reply. Names follow `CONTEXT.md`: no "member" for a User, no "Request" for anything but a Request.

Tests check that every Contracts type is used by two assemblies or more, apart from an allow-list, that every event published to an exchange has its name in `SofaEvents`, and that a folder's commands are handled, and its events published, by that folder's service. A message's tense is kept by review.

## Considered Options

- **Contracts as data only**, with no rules: cleaner, but Execution's checks at `finish` and Records' scrubbing must agree with Flow's and Execution's to the character, and a copy in each would drift.
- **Replies as events**, as two were: the publisher wouldn't know its caller, but the fanout exchange then carries a message that only one service can act on, which ADR 0026 keeps exchanges for.

## Consequences

- Renaming a contract renames it in the stored messages of every outbox and inbox; a rename lands with no messages of the old name in flight, or keeps the old name readable until they drain.
