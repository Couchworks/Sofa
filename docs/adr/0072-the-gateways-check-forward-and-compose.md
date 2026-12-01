# The gateways check access, forward and compose, and decide nothing

The App Gateway checks a User's access, forwards commands, reads, and composes reads, such as a Work Item with the names of its Users. It decides nothing and runs no sagas: which Team owns a Project's Agents or a team Runner is decided by Flow and Execution, and a team Runner is made by one `CreateTeamRunner` command to Execution, which checks that its User is an Admin and picks the Workspace's Team. Its API key reaches Connections first, over HTTP from the App Gateway, which keeps it off the broker (ADR 0032); the command carries only the key's id. Every endpoint group is mapped through `MapAdminsOnly` or `MapUsersOfTheWorkspaceOnly`, GitHub's returns through a group checking that an Admin started them in this browser, and a single endpoint otherwise states its policy (`RequireAuthorization` for the signed-in User's own profile, `AllowAnonymous` for the status); no endpoint checks access inline. No internal call carries a User's authority, such as `admin`, in its query: the command or read names the User, and the service owning the rule decides.

YARP forwards only what isn't Sofa's API, Identity's OAuth and account endpoints (ADR 0025) and GitHub's webhooks, declared in one place in code.

The Agent Gateway does the same for Runs: it checks the Run's token and that the Run still runs, forwards `finish` and `ask` as commands, and turns what it reads into the text an agent reads. What a Run may read, such as a child's root's Spec and Plan, is decided by Flow.

Tests check that neither gateway has a DbContext of its own or uses a `…Rules` type, and that every App Gateway endpoint carries an access policy.

## Considered Options

- **A backend-for-frontend with logic of its own**: the web client's needs met in one place, but every rule there would be a second copy of a service's.
- **The API key in `CreateTeamRunner`**, saved in Connections by Execution: one command for the whole team Runner, but the plaintext key would rest in the App Gateway's outbox and Execution's inbox, which ADR 0032 refuses.

## Consequences

- A team Runner Execution refuses, such as one asked for by a User who is no longer an Admin, leaves its sealed key in Connections unused, as ADR 0032 already allows.
