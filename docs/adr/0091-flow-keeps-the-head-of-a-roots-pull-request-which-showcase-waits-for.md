# Flow keeps the head of a root's pull request, which Showcase waits for

Showcase shows the Preview of the Integration branch's head (ADR 0084), and runs again when that head moves (ADR 0086). Code knows the head; Flow knows whether the root waits for it. So Code tells Flow the head it sees, `PullRequestHeadSeen` with the commit, each time a root's pull request into the main branch opens, reopens or is pushed to, and Flow keeps it on the root as its head. Flow already keeps the latest Preview Code told it of (ADR 0083), naming its commit; the root waits in Showcase until that Preview is of its head:

- Ready: a Showcaser Run starts, its Preview's address on the Run (`StartRun.PreviewAddress`), which Execution lets through the relay for that Run alone and its Brief names. Flow keeps the commit and address the Showcaser shows, so a Run asked again after its Question, or retried, shows the same Preview, and the guide names what it showed.
- Failed: the root waits for its delegating User, with **Retry** and **Go on without a Preview**.
- Neither within the Project's wait, 30 minutes: the same. Flow schedules the end of the wait as a message to itself when it starts waiting, and ignores it if the root no longer waits since that moment.

A head Flow hears that differs from the one it showcased sends the root back to Showcase: at once while it waits for its Preview, its pull request, or a User over its Preview; once the Showcaser finishes while one runs; and when the Integrator finishes, as its push moves the head. A Preview Flow hears before any head takes its commit as the head, as Code tells Flow only of the head's Preview.

## Considered Options

- **Code deciding when Showcase may start**, telling Flow only `PreviewReady` for the head: no head in Flow, but Flow couldn't tell a moved head from a slow Preview, nor time a wait for a head whose Preview never comes, so a root showcased on an old head would never be shown its new one.
- **Flow asking Code for the head when it needs it**: no new event, but HTTP between services only reads (ADR 0068), and Flow would have to ask on a timer to learn that the head moved.
- **The wait in Code**, which hears deployments: Code would need to know which roots wait in Showcase, which only Flow keeps.

## Consequences

- Code handles GitHub's events at once, so an older head's event handled after a newer one's can leave the older head kept, as the Preview already could (from milestone 4a's first slice); the next push puts it right.
- Every push to a root's pull request now sends Flow an event, which Flow ignores for a root that doesn't showcase.
- Milestone 4b's Accept, which stands for one head (ADR 0087), can read the head Showcase judged from what Flow keeps.
- Validate, which has no Runs, joins a Project's Flow in milestone 4b, when it first does something; until then a root waits for its pull request's merge in Showcase.
