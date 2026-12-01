# The gateways check access, forward and compose, and decide nothing

The App Gateway checks a User's access, forwards commands, reads, and composes reads, such as a Work Item with the names of its Users. It decides nothing and runs no sagas: which Team owns a Project's Agents or a team Runner is decided by Flow and Execution, and a team Runner with its API key is made by one `CreateTeamRunner` command to Execution, which saves the key in Connections itself. Every endpoint group is mapped through `MapAdminsOnly` or `MapUsersOfTheWorkspaceOnly` (or, for the signed-in User's own profile, `RequireAuthorization`); no endpoint checks access inline. No internal call carries a User's authority, such as `admin`, in its query: the command or read names the User, and the service owning the rule decides.

YARP forwards only what isn't Sofa's API, Identity's OAuth and account endpoints (ADR 0025) and GitHub's webhooks, declared in one place in code.

The Agent Gateway does the same for Runs: it checks the Run's token and that the Run still runs, forwards `finish` and `ask` as commands, and turns what it reads into the text an agent reads. What a Run may read, such as a child's root's Spec and Plan, is decided by Flow.

Tests check that neither gateway has a DbContext of its own or uses a `…Rules` type, and that every App Gateway endpoint carries an access policy.

## Considered Options

- **A backend-for-frontend with logic of its own**: the web client's needs met in one place, but every rule there would be a second copy of a service's.
