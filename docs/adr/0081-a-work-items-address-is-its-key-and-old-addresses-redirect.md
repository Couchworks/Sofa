# A Work Item's address is its key, and old addresses redirect for good

A Work Item's key is unique in its Workspace, so its address is `/work-items/<key>`, such as `/work-items/WEB-7`, with a tab of its page after it (`/work-items/WEB-7/findings`). A Run has an address of its own, `/runs/<id>`. A Project's work is at `/projects/<key>` and its settings at `/projects/<key>/settings`, a Phase at `/projects/<key>/settings/phases/<Phase>`. The Admins' pages are under `/admin`.

Reports already posted on GitHub link to `/projects/<key>/work-items/<key>`, and links to `/projects/<key>/phases/<Phase>` may be kept elsewhere, so both redirect to their new address for as long as Sofa runs, in the web client's route tree (ADR 0080); the App Gateway already serves the web client for any path it doesn't know. Intake's Reports link to the new address from then on.

## Considered Options

- **Keeping the Project in every address**: no redirects, but a key already names its Project, and an address across Projects, such as the Work Items list's, would link into one Project's.
- **Redirecting for a while, then dropping the old addresses**: less to keep, but a Report on a closed issue is read years later.

## Consequences

- An address a User can see is never removed, only redirected; renaming one later needs the same.
- A Run is linked to from a Work Item, the Inbox and the Runs list by its own address, not by opening it inside its Work Item.
