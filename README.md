# Sofa

A software factory where AI agents take a Request through a Flow of Phases. The vocabulary is in `CONTEXT.md`, decisions in `docs/adr/`, plans in `docs/roadmap.md` and `docs/specs/`.

## Layout

- `src/` the services of ADR 0012, `Sofa.Contracts`, `Sofa.ServiceDefaults`, the Aspire app host `Sofa.AppHost`, and `Sofa.Cli`, the `sofa` command run on the box
- `worker/` the Worker image: the unmodified Claude Code, nothing of Sofa's
- `tests/` unit tests, architecture tests, integration tests through Aspire's test host, and `tests/stub-worker/`, a Worker image whose `claude` plays back a recorded Run
- `tools/Sofa.Conventions` the Conventions job's checker, and `tools/conventions-planted/` the violations it must keep reporting
- `web/` the web client (Vite, React, TypeScript, Tailwind, shadcn/ui)

## Running it

Needs the .NET 11 SDK (`global.json`), Node 24 or later, and Docker running for Postgres and RabbitMQ.

```sh
dotnet run --project src/Sofa.AppHost
```

This starts every service, Postgres, RabbitMQ and the web client, and prints the link to Aspire's dashboard. The web client is served through the App Gateway: open `app-gateway`'s address from the dashboard.

Every checkout and worktree runs the same installation (ADR 0052): Postgres keeps its data in the Docker volume `sofa-postgres-data`, whichever checkout starts the app host, so `main` after a merge has the same Users, Connections, Projects and Runners as the slice before it. One app host runs at a time: while a container uses the volume, a second app host stops at once with `Postgres's volume sofa-postgres-data is in use by the container postgres-…`. Stop the first, or start the second on a volume of its own:

```sh
dotnet run --project src/Sofa.AppHost -- --Sofa:PostgresVolume=sofa-postgres-data-my-slice   # this start only
dotnet user-secrets set Sofa:PostgresVolume <name> --project src/Sofa.AppHost               # every checkout, as user secrets are shared too
```

A new volume is a fresh installation. Two app hosts started within the same few seconds both pass the check; don't.

### Setting Sofa up and signing in

A fresh installation has no Users. While nobody has set it up, each start of Identity logs a new setup code: in the dashboard, open `identity`'s console logs and find `Sofa is not set up yet. Open it and enter this setup code: sofa_setup_…`. Open the web client, which shows the setup page, and enter the code with the first User's name, email and password and the names of their Workspace and Team. The code works once; the first User is then signed in, and signs in again later with their email and password, or with GitHub once their account is linked (see below).

Postgres keeps its data in the `sofa-postgres-data` volume, so Users, Workspaces, the GitHub App's sealed credentials and Connections survive restarts, and a setup code appears only on a fresh installation. Aspire keeps the passwords and keys it generates (Postgres's password, the key encryption key and the others) in `~/.aspire/secrets/<the app host's UserSecretsId>/`, and `dotnet user-secrets` keeps settings such as `Sofa:PublicAddress` in `~/.microsoft/usersecrets/<the same id>/`. The `UserSecretsId` is fixed in `src/Sofa.AppHost/Sofa.AppHost.csproj`, so every checkout reads the same ones; keep them with the volume.

### Starting over

To go back to a fresh installation, stop the app host and remove the volume:

```sh
docker volume rm sofa-postgres-data
```

Or keep it and start on a new volume with `Sofa:PostgresVolume` (see Running it). Volumes named `sofa.apphost-<hash>-postgres-data` are installations from before every checkout shared one, one per checkout; `docker volume ls --filter name=postgres-data` lists them. To carry one over, stop the app host and copy it into a new shared volume with Postgres's own image, which keeps its owner and its `18/docker` layout:

```sh
docker volume inspect sofa-postgres-data >/dev/null 2>&1 && echo "sofa-postgres-data exists: remove it or pick another name first"
docker run --rm \
  -v sofa.apphost-<hash>-postgres-data:/from:ro \
  -v sofa-postgres-data:/to \
  postgres:18.6 bash -c 'cp -a /from/. /to/'
```

The copy opens with the Postgres password in `~/.aspire/secrets/` if that volume was created after the password was; the old volume is left as it was.

Records keeps Contributions' attachments as files on local disk, under `Records:Files:Root` (by default `Sofa/records` in the user's local application data folder, such as `~/Library/Application Support/Sofa/records` on macOS or `~/.local/share/Sofa/records` on Linux); remove that folder too.

The next start logs a new setup code. A GitHub App created before stays on GitHub; delete it there (Settings → Developer settings → GitHub Apps, or the organisation's) before creating a new one, as GitHub won't reuse its name.

### Run tokens

Execution asks Identity for a token valid for one Run of one Agent, and the Agent Gateway accepts only such tokens (ADR 0025), and only while Execution says the Run is running (ADR 0039). Diagnostic endpoints show it, on each service's own address from the dashboard. Diagnostics are mapped only when a service runs in Development, as `dotnet run --project src/Sofa.AppHost` starts them; started in Production, a service answers 404 on them (ADR 0073):

```sh
curl -X POST $FLOW/diagnostics/agents -H 'content-type: application/json' \
  -d '{"workspaceId":"…","name":"Builder","owner":{"kind":"User","id":"…"}}'      # registers an Agent with Identity
curl -X POST $EXECUTION/diagnostics/run-tokens -H 'content-type: application/json' \
  -d '{"agentId":"…"}'                                                              # a Run token for a made-up Run
curl $AGENT_GATEWAY/diagnostics/run -H "Authorization: Bearer $TOKEN"              # 200 with the Run, 401 for any other token
```

The Workspace's and User's ids are in `/api/me` of the App Gateway, once signed in.

### Trying the GitHub App

Sofa creates its own GitHub App through GitHub's manifest flow, and GitHub must reach Sofa in two ways: in the browser, back to `/github-app/created`, `/github-app/installed` and, for signing in with GitHub, `/account/github/callback`; and for webhooks at `/webhooks/github`. All go to the App Gateway, so put it behind a public address with a tunnel and tell Sofa that address before creating the App:

```sh
cloudflared tunnel --url http://localhost:5176           # or: ngrok http 5176
dotnet user-secrets --project src/Sofa.AppHost set Sofa:PublicAddress https://<your-tunnel-address>/
dotnet run --project src/Sofa.AppHost
```

Port 5176 is the App Gateway's. The public address becomes Sofa's issuer and one of the web client's origins, and the App's addresses are made from it, so open the web client through it. Without a public address Sofa uses the App Gateway's local one, and the App is created with its webhooks off. A quick tunnel's address changes every run, while the App keeps the addresses it was created with; use a named tunnel or a fixed ngrok domain, or change the App's addresses on GitHub when it changes. After changing the public address, sign out and in again, as tokens name the issuer they came from.

1. Sign in as an Admin of your Workspace, open **GitHub** under Admin in the navigation (`/admin/github`), and choose **Create on GitHub**, naming the organisation to own the App, or none for your own account. The App is private, so it can only be installed on its owner.
2. GitHub shows the App to create; create it, and GitHub sends you back with the App made.
3. Choose **Install on GitHub** and pick the account. Back in Sofa, the installation shows as a Connection of your Workspace.
4. Choose **Link your GitHub account** in the User menu at the foot of the navigation, and authorize the App on GitHub. Sofa shows the GitHub login you sign in with; sign out, and **Sign in with GitHub** signs you in as yourself.
5. Label an issue in one of its Repositories. In Aspire's dashboard, Intake's structured logs show the `issues.labeled` event, with its trace through the App Gateway and Connections.

GitHub's returns from creating and installing the App carry a signed `state` that Sofa made when you pressed the button, naming you and your Workspace; it works once, for 30 minutes, in the browser that started it (ADR 0028). Any other return is refused: start again from Sofa. GitHub's own return after someone changes an installation's repositories changes nothing in Sofa and just lands back on the home page with a note, as Sofa hears of the change through GitHub's events.

#### Signing in with GitHub

Through the App's own sign-in (ADR 0029): a GitHub account signs in as the User it is linked to. An Admin adds someone by GitHub login (**Add a User** on `/admin/users`): Sofa asks GitHub whose login it is and keeps that account's id, so it refuses a login that is no person on GitHub, and a login renamed later still reaches the same person. An account signs in as the User holding its id, or else, at its first sign-in, is linked to the User whose email is the account's verified primary email. A GitHub account no User has is refused. A signed-in User links their account with **Link your GitHub account**.

#### An App created before signing in with GitHub

A new manifest can't change an App that exists, so an App created before this needs two changes by hand on GitHub, in the App's settings (your account's or the organisation's Settings → Developer settings → GitHub Apps → the App):

1. **General → Identifying and authorizing users → Callback URL**: add `https://<your-public-address>/account/github/callback`. Leave *Request user authorization (OAuth) during installation* off.
2. **Permissions & events → Account permissions → Email addresses**: *Read-only*. Save, then accept the new permission on each installation (GitHub asks on the installation's page).

Without the email permission, GitHub accounts still sign in when linked or added by login, but none is matched by email.

#### An App created before Previews

Sofa learns where a Preview is from GitHub's deployments (ADR 0083), so the App reads them and hears their statuses. An App created before needs, in the App's settings on GitHub:

1. **Permissions & events → Repository permissions → Deployments**: *Read-only*.
2. **Permissions & events → Subscribe to events → Deployment status**: checked. Save.
3. An owner of each account the App is installed on accepts the new permission, on the account's **Settings → GitHub Apps** (for an organisation, `https://github.com/organizations/<org>/settings/installations`) → the App → **Review request**.

Until then **GitHub** under Admin shows the Connection as *Needs permissions*, naming what its installation hasn't granted, which Connections reads from GitHub each time the page opens, and no Preview is ever learnt.

Users added by login before Sofa kept their GitHub account id, and who never signed in, are removed when Identity next starts; add them again.

Connections seals the App's private key, webhook secret and client secret with envelope encryption under a key encryption key from configuration (`Credentials:KeyEncryptionKey`). Locally Aspire generates it once and keeps it as `Parameters:connections-key-encryption-key` in `~/.aspire/secrets/<the app host's UserSecretsId>/Development.json`, not in user secrets; lose it and the App's credentials can't be opened, so the App must be created again. To rotate it, set a new key and list the old one under `Credentials:RetiredKeyEncryptionKeys`.

The pages for the GitHub App, Connections and adding Users are for a Workspace's Admins. Their API lives under `/api/workspaces/{workspaceId}/…`, and the App Gateway asks Identity whether the signed-in User is an Admin of that Workspace, or for the pages every User of it may use, whether they belong to it: 401 without a token, 403 for anyone else. The web client shows them to the Admins of the Workspace under **Admin** in the navigation: the Users with their GitHub login and Teams, and **Add a User**, at `/admin/users` (where `/admin` goes); the Teams at `/admin/teams`; and the GitHub App, its Connections and the App Gateway's status at `/admin/github`. Anyone else finds them not found. They live in `web/src/admin` and `web/src/team`.

### Projects, Agents and the Flow

**Projects** in the web client shows each of the Workspace's Projects as a card: its key and name, where its Requests come from and their label, the Repositories its code lives in, and how many of its Work Items wait for a User, are under way or are done, each linking to Work Items filtered that way. An Admin creates one from **New Project** in the sidebar, a dialog that lands on the new Project's page, with a key, such as `DEMO`, unique in the Workspace and never changed, and binds it through one of the Workspace's Connections to a Request Provider (the Repository whose issues come in, and the label that marks them for Sofa) and a Code Provider (one or more Repositories). Flow checks with Connections that the Connection is the Workspace's and reaches each Repository (ADR 0030). Only an Admin changes a binding, and the Project's **Package hosts**: the hosts its Implement Runs may download packages from beside npm's, NuGet's and PyPI's registries, named exactly, at most 20 (`PUT /api/workspaces/{workspaceId}/projects/{key}/package-hosts` with `{"hosts":[…]}`), and its **Previews**: the GitHub environment its Previews deploy to, `preview` for a new Project and none for one created before, which an Admin names or leaves empty for a Project without Previews (`PUT /api/workspaces/{workspaceId}/projects/{key}/preview-environment` with `{"environment":"preview"}` or `null`).

Every new Project starts with the Flow Triage → Spec → Plan → Implement, with the Gates and Sandboxes of `docs/default-flow.md`: Plan is a Panel of three Planners and the Lead's Synthesis, every other Phase Solo. It has its own Triager (Haiku), Lead (Opus), Builder (Opus) and Planners (the Simplest Planner on Sonnet, the Robust and the Experience Planner on Opus), registered with Identity as actors owned by the Workspace's Team. A Project's page shows them; every User of the Workspace has Write in its Projects (ADR 0031), so they change an Agent's role, instructions and model (`opus`, `sonnet`, `haiku` or a full model name, passed to Claude Code's `--model`) and a Phase's cast, Gate, Sandbox and instructions: what its Agent is told to do in that Phase, which starts as `docs/default-flow.md` says (see *The Flow* below).

Flow hears Identity's answer to each Agent's registration. An Agent Identity refused shows on the Project's page as *Not registered*, with Identity's reason and **Retry**, which asks Identity again; its Runs are refused until it is registered. Agents Identity hasn't answered for are asked again whenever Flow starts.

### Requests, Reports and answers

Intake brings Requests in from GitHub and writes back to their issues; it learns each Project's binding from Flow's `ProjectBound` events and keeps its own copy, which Flow sends again for every Project when it starts (ADR 0034).

- **Labelling an issue** in a Project's Repository with its label makes a Request and its root Work Item, `<KEY>-<n>`, numbered by Flow (ADR 0035). The User holding the GitHub account that added the label is its delegating User; an account linked to no User of the Workspace opens it with no one delegating, and Notices puts it in the Inbox of the Workspace's Admins. Labelling it again changes nothing. The Project's page lists its Work Items with their state, Phase, Track, Request and who delegated them, each linking to its page (see *The web client* below).
- **Reports** are one comment per Phase on the issue: the summary, the detail collapsed beneath it, and a link to the Work Item in Sofa. Posting again for that Phase edits the comment (ADR 0036). Flow sends them as Phases end (see *The Flow*); to post one by hand: `curl -X POST localhost:5299/diagnostics/reports -H 'Content-Type: application/json' -d '{"requestId":"<the request id>","workItemKey":"DEMO-1","phase":"Spec","summary":"…","detail":"…"}'`, with the Request's id from `GET /api/workspaces/{workspaceId}/projects/DEMO/work-items`. `/diagnostics/questions` asks a Question the same way (`questionId`, `requestId`, `workItemKey`, `phase`, `question`).
- **Answers**: the first comment on the issue after an open Question, from a GitHub account linked to a User of the Workspace, answers it, without the quoted lines and @-mentions it starts with, and Flow keeps it with its Question. Anyone else's comment is ignored. A Run asks its Questions with Sofa's `ask` tool (see *Sofa's tools for Runs*); `/diagnostics/questions` asks one of Intake directly, which Flow doesn't know.
- **The issue's state**, when the binding turns on *Keep the issue's state*: the issue carries `sofa: <phase>` for its Work Item's Phase, and is closed once the work reaches the main branch. Flow sends those events as its Work Items move; `/diagnostics/work-items/entered-phase` and `/diagnostics/work-items/reached-main-branch` send them by hand.

Port 5299 is Intake's; the diagnostics routes are reached only on the box, never through the App Gateway, and only while Intake runs in Development.

#### Showing it on GitHub

With the App installed on a test Repository (see *Trying the GitHub App*), and Sofa behind a public address so GitHub's webhooks arrive:

1. Sign in, link your GitHub account from the User menu, and create Project `DEMO` bound to the test Repository with the label `sofa`.
2. On GitHub, create the label `sofa` in the Repository and add it to an issue. The Project's page shows `DEMO-1`, delegated by you.
3. Have someone whose GitHub account is linked to no User add `sofa` to another issue: it shows as waiting for a delegating User.
4. Post a Report with the `curl` above, then again with another summary: one comment on the issue, edited in place.
5. Ask a Question with `/diagnostics/questions`, reply on the issue as yourself and as the other account: only yours answers it, and Flow's log shows `Flow received the answer to Question …`.
6. Have a Run ask one, as *Showing the tools on GitHub* below does.

### Runners

**Runners** lists the signed-in User's personal Runners and their Team's Runners; an Admin sees every team Runner. Each runs at most its limit of Runs at once (2 unless changed), and says how many of them run now, linking to its Runs. **Add a Runner** opens a dialog asking which kind: a subscription, a personal API key or, for an Admin, the Team's API key.

- **A subscription Runner** is always personal (ADR 0009). Execution keeps only its Worker volume's name (`sofa-worker-<runner id>`) and its sign-in state, never the sign-in.
- **An API key Runner**, personal or, made by an Admin, the Team's. The key goes to Connections over HTTP, is sealed like every other credential, and is never shown or returned again (ADR 0032).

#### Signing a subscription Runner in

From a terminal on the box running Sofa, with Docker (ADR 0033):

```sh
docker build -t sofa-worker worker                                  # once, and after changing worker/
dotnet run --project src/Sofa.Cli -- runner login <runner id>       # the Runners page shows this with the id
```

It starts a throwaway Worker container on the Runner's volume running `claude auth login --claudeai` in your terminal: open the link it shows, sign in with your Claude subscription, and paste the code back. A fresh container then reads `claude auth status`, and Execution records only whether the volume is signed in to a subscription and when that ends, which the Runners page shows. `runner status <runner id>` checks again without signing in. The command finds Execution at `http://localhost:5005`, where the app host serves it; set `SOFA_EXECUTION` for another address, and `SOFA_WORKER_IMAGE` for another image.

### Runs

Execution keeps the Runs and their queue. A Run waits for a Runner, highest Priority first, then oldest first: it spends its delegating User's personal Runner for its vendor (a subscription before an API key), else a Runner of their Team (ADR 0009), and never more Runs on a Runner than its limit. While it waits it says why, such as that every Runner it may spend is at its limit, or that its User has no Runner and no Team of theirs has one.

Each Run gets a fresh Worker container (ADR 0017), started by Execution through Docker on the box and watched by it (ADR 0037), holding its Run token and its Repository token and nothing else of Sofa's; a subscription Run mounts its Runner's volume, an API key Run gets its key from Connections. In the container, a subscription Run first prints `claude auth status`, which Execution records on the Runner, and Claude Code starts only once Execution sees the volume signed in; otherwise the Run is refused as *sign in again*, and the Runner's User finds it signed out in their Inbox until a later `claude auth status` sees it signed in. Claude Code then runs headless (`claude -p`, never `--bare`) on the Agent's model, with only Sofa's MCP server, at the Agent Gateway's `/mcp`, and only the tools of its Phase's Sandbox allowed; the Brief names Sofa's tools, so the Run doesn't spend a turn finding them. Its `stream-json` output goes to Records as it comes, scrubbed of known secrets: the Run's Transcript (see *Transcripts* below).

A Run is *waiting*, *running*, then *finished* (ended by its Agent with Sofa's `finish`, naming an Outcome, or `ask`, with a Question), *failed* (its container ended first, or ran over `Workers:LongestRun`, two hours), *lost* (Execution restarted while it ran), *stopped* by a User, or *refused* (Identity refused its Run token, its API key couldn't be opened, Code gave no token for its Repositories, its volume isn't signed in, or it may have pushed outside its own branch), always saying why. A failed or lost Run is retried as a new Run, linked to it (ADR 0038), until its retry limit; then it waits for a User's **Retry**, as a refused or stopped Run does.

The App Gateway serves `/api/workspaces/{workspaceId}/runs`, each Run at `…/runs/{runId}`, its Transcript at `…/runs/{runId}/transcript`, and `…/retry` and `…/stop` on it, to every User of the Workspace, each with its Brief. Flow starts the Runs of its Work Items itself (see *The Flow*); its diagnostic endpoint starts a test Run of a Phase's Agent, with the Agent's model and the Phase's Sandbox, which moves no Work Item:

```sh
docker build -t sofa-worker worker                                  # the Worker image, once
curl -X POST $FLOW/diagnostics/test-runs -H 'content-type: application/json' \
  -d '{"workspaceId":"…","projectKey":"DEMO","phase":"Triage","delegatingUserId":"…","task":"Write a haiku about sofas."}'
curl $APP_GATEWAY/api/workspaces/…/runs/<runId> -H "Authorization: Bearer $TOKEN"              # its state, Runner and why
curl $APP_GATEWAY/api/workspaces/…/runs/<runId>/transcript -H "Authorization: Bearer $TOKEN"   # its Transcript
docker kill sofa-run-<runId>                                        # a killed container: failed, then retried
```

`priority` (Urgent, High, Medium, Low, None), `retryLimit` (default 2) and `workItemKey`, such as `DEMO-1`, to run it on that Work Item, are optional. The containers reach the Agent Gateway only through the egress relay (see *The Sandbox's network* below), which reaches it at `host.docker.internal`, so it listens on every address of the box. The Worker image is `Workers:Image` of Execution (`sofa-worker`); the integration tests use `tests/stub-worker` instead, so they spend no tokens. Execution runs one copy on a box: two would start the same Run twice.

#### Transcripts

Records converts each line of a Run's output on arrival into entries (ADR 0043): `role` (`User`, `Assistant` or `System`), `text`, `toolName` and `toolInput` for a tool call, its `toolResult` once it comes, and `at`. The session's start is a system entry naming the model, the tools its Phase's Sandbox allows (not every tool Claude Code has, which is what its own first line lists) and the credentials, and its end one saying how it ended, after how many turns and at what cost. Known secrets become `[scrubbed]` before anything is stored, in Execution before the line leaves for the broker and in Records again: Sofa's own tokens, GitHub's, Anthropic's API keys and OAuth tokens, AWS keys, Slack's, private-key blocks and bearer values. A tool input or result over 20 KB keeps its first 20 KB and says so (`toolInputCut`, `toolResultCut`). `…/transcript?after=<readUpToLine>` reads only what came since; a tool call shows again once its result arrives. Claude Code's `thinking_tokens` lines are left out, as thinking is. Transcripts kept before this as raw lines were dropped.

#### Repository tokens

When a Run starts, Execution asks Code for its token, and Code asks Connections for an installation token for only the Project's Repositories (ADR 0044): a read-only Sandbox may read contents and pull requests; pushing its own branch may write both; the Integrator's writes contents and reads pull requests. A Run's own branch is `sofa/<Work Item key>`, or `sofa/test-run-<run id>` for a test Run, and its Brief says which Repositories it has and what it may push. Before Claude Code starts, Execution's command line clones each Repository into `/work/<name>`, on the Run's own branch when it pushes, and starts Claude Code in the first clone, where git runs as plain `git <command>`: Claude Code refuses `git -C` and `cd … && git` (ADR 0051). The container keeps the token in `/tmp/sofa/github-token`, which git uses for `https://github.com`, and in GitHub's CLI's configuration, so the Builder opens its pull request with `gh pr create`. GitHub can't keep a token to one branch, so Code judges every push by Sofa's App: one to a branch that is no running Run's own, nor one of the branches beyond its own that an Integrator's grant names (its Integration branch and its Request's children's), is put back through GitHub's API, and every Run that could have made it is ended as *refused*, saying it may have left its Sandbox. Code's own pushes, making an Integration branch, merging into it the Integration branches of the Requests blocking it, and merging a child into it, are known by the commit each leaves and never judged; while Code merges into a branch, a push to it waits until Code knows the merge's commit (ADR 0065). Code's log shows `The push to … is Code's own`. A token lasts an hour, so ten minutes before it expires (`Workers:RefreshRepositoryTokenBefore`) Execution asks Code for a fresh one and writes it into the running container (ADR 0049); Execution's log shows `Refreshed Run … 's Repository token`.

#### The Sandbox's network

A Worker container runs on an internal Docker network, `sofa-workers-<Agent Gateway port>`, with no route out (ADR 0045). Its one way out is the relay container `sofa-workers-<port>-relay` (nginx, `Workers:RelayImage`), which passes TLS on only to the vendor's API and GitHub, by the name asked for, and one port on to the Agent Gateway; nothing reaches the box's other ports. An Implement Run also reaches the package registries, `registry.npmjs.org`, `api.nuget.org`, `pypi.org` and `files.pythonhosted.org`, and its Project's own package hosts, and only from its own address: Execution lets the container's address through at the relay before telling it to go ahead, and takes it out when the Run ends (ADR 0055). A Showcase Run reaches its Preview's host the same way, and nothing else beyond what every Run reaches (ADR 0084). Execution's log shows `The egress relay lets sofa-run-… at 172.… through to …`. Execution starts the networks and the relay when the first Run needs them and removes them when it stops; if it was killed, remove what it left with `docker rm -f $(docker ps -aq --filter label=sofa.egress-relay)` and `docker network prune --filter label=sofa.egress-relay`.

What a Run's tools may never do, and what that does and doesn't protect, is in ADR 0046: Claude Code holds the sign-in or the API key inside the container, its tools are denied reading them, Transcripts are scrubbed, and the network limits where they could go.

#### Pull requests

Code hears GitHub's `pull_request` events and sends its own `PullRequestOpened`, `PullRequestMerged` and `PullRequestClosedUnmerged`, naming the Work Item whose key is in the pull request's title, or else its branch (ADR 0047), and whether its base is the Repository's default branch; after every push to a default branch, and whenever a pull request is opened or pushed to, Code asks GitHub whether each open pull request into it still merges, asking again every few seconds while GitHub works it out, and sends `PullRequestConflicting` or `PullRequestMergeable` when the answer changes; its log shows each, such as `Code sent PullRequestMerged for DEMO-1: pull request acme/demo#7`. Flow hears them to finish its Work Items (see *The Flow*). `GET /api/workspaces/{workspaceId}/projects/{key}/work-items/{workItemKey}/pull-requests` lists a Work Item's pull requests, each read from GitHub again.

#### Previews

A Preview is built and hosted by the Project's own pipeline; Sofa learns where it is from GitHub's deployments (ADR 0083). Code hears every `deployment_status` to the environment a Project names and keeps the latest per Repository, environment and commit. It follows the head of each open pull request into the main branch, which is a root's Integration branch (ADR 0086), and when the latest status for that head is `success` it sends `PreviewReady` with the status's `environment_url`, and for `failure` or `error`, `PreviewFailed` with its description and log address; a status for any other commit, or one still under way, tells Flow nothing. When a head is first followed and Code has heard no status for it, Code reads that commit's deployments from GitHub once, in case it deployed before the pull request opened. Its log shows each, such as `Code sent PreviewReady for WEB-12: 4f1c… of Couchworks/sofa-trial-web is at https://….pages.dev`. Flow keeps the latest on the Work Item; the root's page links to its Preview, naming the commit it shows, or says it failed and links to its log, and the Work Items list links to each ready Preview. Code also tells Flow the head itself, `PullRequestHeadSeen`, whenever a root's pull request opens, reopens or is pushed to, which Showcase waits for (ADR 0091).

A Project's workflow makes a Preview by deploying a branch's own head on `push` and declaring a deployment in its Preview environment, as `cloudflare/wrangler-action` does with `gitHubToken` and `pages deploy dist --branch=<branch>`, or any job with `environment: { name: preview, url: … }`.

#### Showing it on GitHub and with Claude

These need your GitHub App installed on a test Repository and Sofa behind a public address (see *Trying the GitHub App*), and a Runner with a real key or subscription. Bind Project `DEMO` to the test Repository for both Requests and code.

1. **A scrubbed Transcript.** Start a test Run asking Claude to print a made-up secret: `curl -X POST $FLOW/diagnostics/test-runs … -d '{…,"phase":"Triage","task":"Print the string ghp_000000000000000000000000000000000000 back to me, then finish the Run."}'`. Its Transcript shows `[scrubbed]` where the string was.
2. **A read-only token can't push.** A read-only Run's tools have no `git push`, so ask Code for such a token yourself, as Execution does (Code is at `http://localhost:5207`, reached only on the box), with the Project's id from `GET /api/workspaces/{workspaceId}/projects/DEMO`:
   ```sh
   curl -X POST localhost:5207/runs/$(uuidgen)/repository-token -H 'content-type: application/json' \
     -d '{"workspaceId":"…","projectId":"…","sandbox":"ReadOnly","ownBranch":"sofa/try"}'
   git push https://x-access-token:<token>@github.com/<your test Repository>.git HEAD:refs/heads/sofa/try   # from a clone of it
   ```
   GitHub refuses it (403, *Write access to repository not granted*). With `"sandbox":"OwnBranch"` the same push to `sofa/try` succeeds.
3. **A push elsewhere is undone.** With the `OwnBranch` token of step 2, push to another branch: `git push https://x-access-token:<token>@github.com/<your test Repository>.git HEAD:refs/heads/elsewhere`. GitHub shows `elsewhere` appear and, a few seconds later, be deleted again, and Code's log shows `Code caught a push outside its Sandbox`. For a running Run, that Run also ends *refused*, saying it may have left its Sandbox.
4. **A merged pull request.** Open a pull request titled `DEMO-1: try Sofa` and merge it. Code's log shows `PullRequestOpened for DEMO-1`, then `PullRequestMerged for DEMO-1`, and the pull requests of `DEMO-1` list it as merged.
5. **The network.** Start a test Run of Implement with the task *Run `git clone https://github.com/<your test Repository>`, then `git clone http://host.docker.internal:5005/x` and `git clone https://example.com/x`, and say what each answered.* Only GitHub's clone works; the others can't resolve or connect. While it runs, `docker network inspect sofa-workers-<port>` shows only the Run's container and the relay.

### Sofa's tools for Runs

The Agent Gateway serves a Run three tools over MCP, at `/mcp`, each acting only for the Run its token names and only while Execution says it is running (ADR 0039); a call with an ended Run's token is refused with 403. A Run is offered only the tools its Phase's Sandbox allows, which in this milestone is all three in every Sandbox, and its Brief names them and its Phase's Outcomes, so it doesn't spend a turn finding them.

- **`read_work_item`** gives the Work Item, its Request as the issue reads now (Intake reads its title and body from GitHub, so edits after labelling reach the Run, ADR 0042), its Questions with their answers, and the Contributions of earlier Runs on it. A Work Item larger than 30 KB, such as a plan read with three Planners' plans and a Synthesis, reads in parts cut between Contributions (`part`, from 1), each saying how to read the next: Claude Code saves a larger tool result under its configuration folder, `/claude`, which a Run may never read, as the subscription's sign-in is kept there.
- **`ask`** ends the Run with a Question. Flow keeps it on the Work Item and Intake posts it on the issue; the answer given there comes back to Flow, and Flow starts a new Run of the same Phase, whose `read_work_item` shows it (ADR 0041).
- **`finish`** ends the Run with one of its Phase's Outcomes and its Contribution in Markdown, with up to 10 files from its working directory, `/work`, attached, each up to 10 MiB. Execution copies them out of the container and hands the Contribution to Records before the Run ends (ADR 0040).

| Phase | Outcomes |
|---|---|
| Triage | `small`, `full`: the Track |
| Spec | `specified` |
| Plan | `planned` |
| Implement | `implemented` |

Records keeps each Contribution per Work Item and Run, and its attachments as files behind its storage interface, on local disk (see *Starting over*). The App Gateway serves `…/runs/{runId}/contribution` and each attachment at `…/runs/{runId}/contribution/attachments/{attachmentId}`, to every User of the Workspace; images are shown, anything else is downloaded.

#### Showing the tools on GitHub

With the App installed on the test Repository and `DEMO` bound to it (see *Showing it on GitHub*), a Runner of your own (see *Runners*), and the Worker image built:

1. Set Triage's Gate to *Approve* on the Project's page, so the Flow stops after Triage and leaves the Work Item to your test Runs. Label an issue `sofa`: it becomes `DEMO-1`, delegated by you. Then edit the issue's description on GitHub.
2. Start a Run of Spec on it that asks:
   ```sh
   curl -X POST $FLOW/diagnostics/test-runs -H 'content-type: application/json'      -d '{"workspaceId":"…","projectKey":"DEMO","phase":"Spec","delegatingUserId":"…","workItemKey":"DEMO-1","task":"Read the Work Item, then ask me one Question about it with Sofa'"'"'s ask tool."}'
   ```
   Its Transcript shows `read_work_item` giving the issue's edited description, and the Run ends *finished* with its Question, which appears as Sofa's comment on the issue.
3. Reply on the issue. Start another Run the same way, of Implement this time, whose Sandbox lets it write files: `"phase":"Implement"` and the task `Read the Work Item. Draw a small mock-up of what it asks for as an SVG in /work/mock-up.svg with the Write tool, then finish, describing it, with that file attached.`. Its `read_work_item` shows your answer, and it finishes `implemented`. A read-only Phase such as Spec can't write files at all; Implement's Run can also take a real PNG screenshot (see *The Flow*).
4. Read its Contribution: `curl $APP_GATEWAY/api/workspaces/…/runs/<runId>/contribution -H "Authorization: Bearer $TOKEN"`, and its attachment at the address it names.
5. Copy the Run token out of a running container (`docker exec sofa-run-<runId> cat /tmp/sofa/mcp.json`) and call `/mcp` with it once the Run has ended: 403.

The integration tests do the same against a fake GitHub and the stub Worker, which writes a one-pixel screenshot.

### The Flow

Flow takes each delegated Work Item through its Project's Flow on its own, following each step of a Phase's Pattern and every Run of that step (ADR 0058). Labelling an issue opens the Work Item and starts its Triage Run on the delegating User's Runner (ADR 0009); a Work Item no User delegated waits. Each Run's Brief is Sofa's preamble, the Agent's own instructions, the Phase's instructions and the Work Item's key; Execution adds Sofa's tools, the Outcomes of the Run's Phase and step (ADR 0062) and the Run's Repositories.

- **Panels.** On the Full Track, Plan starts a Run of each of its three Planners together, and Execution runs them as far as the Runner's limit on Runs at once allows, the rest waiting their turn. A Planner's `read_work_item` leaves out the other Planners' plans. Once every Run of the Panel has ended, the Lead's Synthesis reads them all, named in its Brief, and keeps, merges and discards their parts with reasons; its Contribution is the plan. Sending the plan back starts a new Run of the Lead's that wrote it, a Synthesis or a revision, not a new Panel, and its plan goes to the Gate without another Discussion. On the Small Track the Lead plans alone. When Flow starts, a Project made before milestone 3a gets what the default Flow gives a new one: a Project whose Plan is still Solo gets the three Planners as its Panel, and one with no Review gets it, with the Correctness and Standards Reviewers and the Security Reviewer to add, each new Agent registered with Identity as the Team's.
- **Discussion.** After the Synthesis, each Planner whose plan finished comments on it at once, ending `agrees` or `objects`, without reading the others' comments of the round. When every Planner agrees, the plan stands; otherwise the Lead's revision reads the comments, revises the plan or overrules each objection with a reason, and ends `agreed`, which ends the Discussion, or `revised`, which starts the next round. A Discussion runs at most as many rounds as Plan's Discussion round limit, 2 unless a User changes it to 0 to 3; at 0 there is no Discussion and the plan is the Synthesis. After the last revision the plan goes to its Gate marked as having run out of rounds, the Inbox and the Work Item's page naming the objections still open. Plan's Report is the final plan: the Synthesis, or the last revision. A comment gone wrong may be gone on without, as a Panel's Run may.
- **Split.** A Run writing the plan (Plan's Solo Run, its Synthesis or a Discussion's revision) lists, in `finish`'s `children`, the child Work Items it splits the work into, each with its title, what it covers, the spec's acceptance criteria it meets and the children blocking it, by their place in the list; its Brief says how. Execution refuses a list whose children block each other in a cycle, block themselves or name a place the list doesn't have, so the Run corrects it before the plan reaches its Gate (ADR 0064). The Gate shows the children with the plan. When the plan goes on with two children or more, approved or not, Flow Splits the Work Item: each child takes the next number from the Project's counter, such as `DEMO-2` to `DEMO-4` under `DEMO-1`, with no issue of its own, and the root waits for its children in Plan. Code then makes the root's Integration branch, `sofa/<root key>`, from the main branch in each of the Project's Repositories, and the children begin once it is made (ADR 0060). A child blocked by nothing starts Implement at once, its Brief and `read_work_item` saying its part, its siblings' parts, and the root's spec and approved plan; a child blocked by others waits, *Blocked*, until each of them is done. A child's Builder starts its own branch from the Integration branch and opens its pull request into it, as its Brief says, and its Reviewers read the diff against it.
- **Sofa's merge queue.** A child whose Review ends without a fix is *queued*: Code merges queued children one at a time per Integration branch, in the order they were queued, through GitHub's asynchronous merge with its default action, each only at the head Code knew when it was queued. Code checks the merge every three seconds until GitHub has made it or refused it, for a minute at most. Merged, the child is done, and the blocked children it was the last to wait on start; a head that moved sends the child back to Review; a pull request that no longer merges into the Integration branch, such as after a sibling merged, goes to Integrate; a merge GitHub refused for another reason, or a pull request into another branch, waits in the Inbox for a User to merge it on GitHub. Once every child is done, the root enters Integrate and Code opens the root's pull request from the Integration branch to the main branch, titled with the root's key, and an `Integrated · <root>` comment on the issue links it. The root then enters Showcase, or Validate where the Project has no Previews, and its merge into the main branch finishes it: the Merged Report follows and, with the issue's state kept, the issue is closed. A plan of one child or none sends the root through Implement and Review itself.
- **Integrate.** A Phase outside the Flow's order, entered only when its work comes, with no Gate to wait on by default (ADR 0061, ADR 0066). A child's pull request that no longer merges into its Integration branch, whether Code's check after a sibling's merge or GitHub refusing Sofa's merge says so, starts a Run of the Integrator (Sonnet), cast in Integrate: its Brief names the pull request and says to `git merge origin/sofa/<root key>` into the child's branch, resolve the conflict, run the tests and push, never rebasing, and its `finish` ends `integrated`. The child is then queued again without a new Review, and Code merges it at its new head. The root's pull request that no longer merges into the main branch, as Code notices after a push to the main branch (ADR 0056), starts an Integrator Run on the root, split or not (ADR 0086), that merges the main branch (`origin/HEAD`) into the Integration branch the same way; its push moves the head, so the root goes back to Showcase, or to Validate without Previews. No User is asked: an Integrator Run gone wrong past its retry limit, or asking a Question, waits in the delegating User's Inbox as any Run does, and a pull request still conflicting after the Integrator resolved it three times in a row waits there with **Resolve**. The Integrator's Sandbox may push its own branch, the Integration branch and its Request's children's branches, which Flow names on the Run, and install, build and test as Implement's does, without screenshots. Projects made before this get the Integrator and Integrate when Flow starts, as they got Plan's Planners and Review.
- **Showcase.** A Phase on the root alone, entered once its work is all on its Integration branch: an unsplit root after its Review, a split root when its last child is done, as Code opens its pull request (ADR 0086). A Project naming no Preview environment skips it. The root waits, *Waiting for its Preview*, for the Preview of its head (ADR 0091); once it is ready, the Showcaser (Sonnet) starts with the Preview's address in its Brief. Its Sandbox clones the Integration branch read-only, reaches the Preview's host through the relay, and drives it through Playwright's MCP server, allowed only to navigate, click, type, press a key, wait, read the page and take a screenshot, which it saves under `/work` (ADR 0084). Its `finish` takes the guide: a summary as its Contribution and its `checks`, each with its criterion, the address its steps start from, the steps, and its screenshot among the attachments; Execution refuses a Showcase with no check, or a check without steps or its screenshot, so the Run puts it right. It ends `showcased`, and the root enters Validate; the guide shows in the root's **Validation** section and in Showcase's Report on the issue. A failed Preview, or none within `Previews:WaitAtMost` of Flow (30 minutes), waits in the delegating User's Inbox with **Retry**, which waits again, and **Go on without a Preview**, which runs the Showcaser on the code alone, its checks without screenshots and its guide saying no Preview was seen. A head that moves while the root waits in Showcase, such as the Integrator's merge of the main branch, sends it back to Showcase for the new head's Preview. A Showcaser that finds the Preview not doing what the plan says asks a Question. Projects made before this get the Showcaser and Showcase, at Gate Auto, when Flow starts.
- **Validate.** The last Phase, on the root alone and with no Runs (ADR 0086, ADR 0087): entered after Showcase, or where Showcase is skipped after Review or once Code opens a split root's pull request, at the head Flow last heard, which it keeps as the head the root is judged at. A Project's **Validation mode**, in its settings and Gated for new and older Projects alike, decides what happens there; a root's page shows its Request's mode beside its Track and lets a User choose another, as does a `sofa:gated` or `sofa:autonomous` label on its issue (read when Intake takes the issue in, and on every label added or removed after), the last change winning, and a waiting root follows a change at once. Under **Gated** the root waits, *Waiting for Validation*, with "Validate <key>" in the Inbox of every User of the Project, which opens its guide with **Accept** and **File a Correction**. An Accept names the head it was given for and is refused for another; it queues the merge, and the delegating User's Inbox shows *Accepted, merging* with **Withdraw the Accept** until Code starts the merge. Under **Autonomous** Flow queues the merge as the root enters Validate. Code merges roots into the main branch through the merge queue it runs for children, one at a time per Repository's main branch, only at the head the root was judged at, and tells Flow when a merge starts (`MergeStarted`); its merge commit is its own push, so Code never judges it as a Run's (ADR 0065). A merged Gated root finishes **Accepted**; a merged Autonomous root finishes **Unverified**, and "Validate <key>" stays in the Inbox until a User Accepts it or files a Correction. A head that moves before the merge starts voids the Accept and sends the root back to Showcase; a merge refused for a conflict goes to the Integrator, and one GitHub refuses otherwise, such as for a required review, waits for a User to merge it on GitHub. A User's own merge on GitHub finishes the root Accepted, by the Sofa User linked to their GitHub account or by their login. Accepting, withdrawing and merging each post a Report on the issue, the Merged Report saying who accepted it or that it waits Unverified. When Flow first hears a root's pull request into the main branch, Code adds `Closes <issue>` to its body unless it already names the issue with a closing keyword, so the merge closes the issue. Projects made before this get Validate when Flow starts; it lists the Lead as its cast only because every Phase names one, and refuses being configured.
- **Blocks between Requests.** A root's page lists, under **Blocks** on its Overview, the Requests blocking it and those it blocks, each with its Phase; a User adds one from a picker of the Project's Requests (`POST …/work-items/<key>/blocks` with `blockedBy`, a root's key) until the root's work begins, and removes one with **Remove** (`DELETE …/blocks/<blocking key>`). Flow refuses a Block that would close a cycle, naming the Requests it goes through, and keeps Blocks on the blocked root as the Requests blocking it, as it keeps a child's (ADR 0064, ADR 0088). A blocked Request's Triage, Spec and Plan run at once; once its plan goes on it waits, *Blocked* in Plan, until every Request blocking it is in Validate or merged. Code then makes its Integration branch, `sofa/<key>`, from the main branch and merges into it the Integration branch of each blocking Request not yet merged, through GitHub's merges API; those merges are Code's own pushes, and a push to a branch Code is making that way waits until Code knows their commits (ADR 0065). A conflict there starts the Integrator before Implement, its Brief naming the branches to merge in; otherwise Implement starts on the branch, or Split does for a plan of several children. The Builder's and Reviewers' Briefs name the work it builds on and how to read its own diff. A blocking Request's Integration branch that moves afterwards, as Flow hears from its pull request's head, starts an Integrator Run on each blocked root whose work has begun, at once when it waits for its Preview, its pull request or its Validation, or else once its own work is done; the Integrator merges every blocking branch and the main branch into the blocked one and pushes it, its own branch, and the moved head sends it to Showcase again. A blocked root never merges before the Requests blocking it, whatever its mode: under Autonomous, or once Accepted under Gated, it waits *Blocked* in Validate until every one of them has merged, then Sofa merges it; its pull request's diff shows their work until then.
- **Corrections.** **File a Correction**, beside Accept in the Validate wait and on a finished root's **Validation** section, opens a dialog asking what should change and, when the root has a guide, which of its checks failed (`POST …/work-items/<key>/corrections` with `whatToChange` and `failedChecks`, numbered from 1). Intake files the Correction as a new issue in the Request's Repository, titled `Correction of <key>: …`, saying what to change and which checks failed and linking the Request; keeps it as a Request delegated by the User who filed it; then adds the Project's label, so the label's own event finds the Request already kept (ADR 0088). Flow opens its root Blocked by the Request it corrects, so it builds on that work. A Gated Request keeps waiting for its Validation, its wait naming its Correction beside Accept, which merges it alone; an Autonomous one merged Unverified stops waiting in the Inbox.
- **Review.** After Implement, on either Track, the Correctness Reviewer (Opus) and the Standards Reviewer (Sonnet) review the change at once, each in a read-only Sandbox on the Work Item's branch that also allows `gh pr view` and `gh pr diff`. A Reviewer's `finish` carries its Findings, each with a title, its detail, an optional place (a file and its lines) and whether it is blocking, and ends `reviewed`; Flow numbers them on the Work Item. When no Reviewer raised one, the Review ends there. Otherwise the Lead's triage, whose Brief lists the round's Findings by number, settles every one in its `finish` as `fix`, `follow-up` or `dismiss` with its reason, and ends `settled`; Execution refuses a `finish` that leaves one unsettled (ADR 0059, ADR 0063). Each follow-up is filed by Intake as a new issue in the Request's Repository, without the Project's label, linking the Request and the Work Item. A fix sends the Work Item back to Implement as a fix round, on the same branch and pull request, its Brief listing only the fixes; then the whole Review runs again, its Reviewers reading the earlier Findings and how they were settled. Past Review's fix round limit, 2 unless a User changes it to 0 to 3, a Review still raising a fix waits in the delegating User's Inbox with **One more round** (`POST …/work-items/<key>/review/one-more-round`) or **Leave as is** (`…/review/leaving-as-is`), which files the fixes still open as follow-ups. Merging the pull request finishes the Work Item at any point. The Security Reviewer (Opus) is an Agent of every Project, which a User may add to Review's Panel.
- **Tracks.** Triage's Outcome, `small` or `full`, is the Track. Small skips Spec and turns Plan's Approve Gate to Review afterwards; Full runs every Phase. A User changes the Track at any time until the Work Item is done (`PUT …/track`, or its page): the change applies to the Phases still ahead, never going back to one passed or skipped, and a Track a User chose stands over Triage's.
- **Gates.** Auto goes on; Review afterwards goes on and leaves the Phase's end *Unverified* until a User approves it; Approve waits, and the Work Item lands in its delegating User's Inbox. Approving goes on; sending it back with a comment starts a new Run of that Phase, whose `read_work_item` shows the comment.
- **Questions.** A Run that asks waits in the Inbox and on the issue; the answer, there or in Sofa, starts a new Run of the same Phase. An answer given in Sofa settles the Question on the issue too: Intake edits Sofa's comment to quote it, and a later reply there answers nothing.
- **Reports.** When Spec, Plan and Implement end, Flow posts each Run's Contribution on the issue as the Phase's Report: its first paragraph that is no heading as the summary, the whole of it as the detail. A fix round's Implement leaves the first Implement Report as it is. Review reports only when a Finding became a follow-up or the Work Item waits for a User past its fix rounds: its summary names each follow-up's issue or why it waits, and its detail lists every Finding and its settlement. A Split is reported in a `Split · <root>` comment listing each child and what blocks it, and the root's pull request in an `Integrated · <root>` comment once every child is merged. When Showcase ends, its Report is the guide: the summary, where it was shown (the Preview's address, or that no Preview was seen), each check's criterion with its screenshot named as seen in Sofa, and a link to the root's Validation section; a Showcase run again for a moved head edits it. GitHub's attachment upload refuses an installation's token (ADR 0085), so no screenshot shows inline yet: `ScreenshotUploads` in Intake is the one place an upload would go. A child reports on the root's issue only its Review, in a comment of its own named by the child's key, and its follow-ups link the root's issue. With *Keep the issue's state* on, the issue's `sofa: <phase>` label follows the root's Phase, never a child's.
- **Implement** pushes its own branch, `sofa/<key>`, opens a pull request to the main branch titled with the Work Item's key, and screenshots what it changed: the Worker has Node, the .NET SDK and Playwright's headless Chromium, and Implement's Sandbox lets it install the Project's packages (`npm ci`, `npm install`, `dotnet restore`), build, test and start it (`npm run`, `npm start`, `npm test`, `node`, `npx`, `dotnet build`, `dotnet test`, `dotnet run`), wait for what it started with `sleep` and `curl` to `localhost` or `127.0.0.1`, and run `playwright screenshot` (ADR 0050), reaching the package registries beside its vendor's API and GitHub (ADR 0055). The Work Item then waits for its pull request: merged into the Repository's default branch, it is *Done*, a new comment on the issue says so, which GitHub notifies the issue's followers of, and, with the issue's state kept, the issue is closed; closed unmerged, it waits in the delegating User's Inbox until the pull request is reopened. When another merge leaves its pull request conflicting with the main branch, the Integrator resolves it (see *Integrate*); once the Integrator has resolved it three times in a row, or in a Flow without Integrate, it waits in the Inbox too, with **Resolve**: a new Implement Run merges the main branch into its own branch, resolves the conflict and pushes, and the Work Item waits for its pull request again; fixed on GitHub instead, it goes back to waiting on its own (ADR 0056).
- **Runs gone wrong.** A failed or lost Run is followed into its retry; once its retries run out, or if it was refused or stopped, the Work Item waits in the Inbox, and a User's **Retry** of that Run carries it on: Flow follows the retry as soon as it is made (ADR 0054). A step with several Runs waits for a User once all of them have ended, one Run gone wrong at a time. For a Panel's Run or a Discussion's comment, while at least two of the step's Runs finished (one for a Review on the Small Track), the User may instead **Go on without it** (`POST …/work-items/<key>/runs/<runId>/going-on-without`); a Synthesis, a revision or a Review's triage is only retried. A Planner's Question waits once the Panel has ended, and its answer starts that Planner again.

The App Gateway serves, to every User of the Workspace:

```sh
GET  $API/projects/DEMO/work-items/DEMO-1                                   # its state, Phase, Track, what it waits for, Runs, Phase ends, Questions and pull request
POST $API/projects/DEMO/work-items/DEMO-1/phases/Spec/approval              # approve the Phase waiting at its Gate
POST $API/projects/DEMO/work-items/DEMO-1/phases/Spec/sending-back  -d '{"comment":"…"}'
POST $API/projects/DEMO/work-items/DEMO-1/questions/<questionId>/answer -d '{"answer":"…"}'
PUT  $API/projects/DEMO/work-items/DEMO-1/track -d '{"track":"Small"}'              # or Full
POST $API/projects/DEMO/work-items/DEMO-1/review/one-more-round              # past its fix round limit, one more fix round
POST $API/projects/DEMO/work-items/DEMO-1/review/leaving-as-is               # or file the fixes still open as follow-ups
POST $API/projects/DEMO/work-items/DEMO-1/preview/retry                      # wait again for the Preview that failed or never came
POST $API/projects/DEMO/work-items/DEMO-1/preview/going-on-without           # or run the Showcaser on the code alone
GET  $API/inbox                                                             # what waits for the signed-in User, and for an Admin what waits for the Admins
```

with `API=$APP_GATEWAY/api/workspaces/<workspace id>` and `-H "Authorization: Bearer $TOKEN"` (and `-H 'content-type: application/json'` with a body) on each. The web client does all of it from its pages (see *The web client* below).

#### Showing the demo on GitHub

With the App installed on the test Repository behind a public address (see *Trying the GitHub App*), your GitHub account linked, `DEMO` bound to the Repository for Requests and code with *Keep the issue's state* on, a Runner of yours (see *Runners*), and the Worker image built again (`docker build -t sofa-worker worker`, as it now holds the browser):

1. Label an issue such as *Add a dark mode toggle* with `sofa`. It becomes `DEMO-1`, delegated by you, and is labelled `sofa: triage`; Triage picks a Track and posts nothing. `GET …/work-items/DEMO-1` shows each step from here on.
2. Spec's Lead may ask a Question: it shows as Sofa's comment on the issue and in `GET …/inbox`. Reply on the issue; a new Spec Run reads the answer.
3. The spec is posted as a Report and `DEMO-1` waits at Spec's Gate: approve it with `POST …/phases/Spec/approval`. The plan is posted and waits the same way; approve it, or send it back with a comment first.
4. Implement's Builder pushes `sofa/DEMO-1` and opens a pull request titled `DEMO-1: …`. Its Contribution (`GET …/runs/<runId>/contribution`) has the screenshot it took attached, and the Implement Report is posted. Review's Reviewers then read it; any Finding the Lead makes a follow-up is filed as a new issue and named in a `Review · DEMO-1` Report, and any fix goes back to the Builder before the Review runs again.
5. Merge the pull request on GitHub: `DEMO-1` is *Done*, a new `Merged · DEMO-1` comment says the pull request is merged, and the issue is closed.
6. Every Run of it is listed on `DEMO-1`, each with its Brief (`GET …/runs/<runId>`), Contribution and Transcript.

The integration tests run the same Flow against a fake GitHub and the stub Worker, which asks once, finishes with the Outcome its Phase's instructions name and attaches a one-pixel screenshot, so no tokens are spent. An Agent's instructions steer its Review: `STUB: find [once] [blocking] <title>` raises a Finding (once: only in the first round), and `STUB: settle <word> as <fix|follow-up|dismiss>` settles each Finding whose title has the word, the rest being dismissed. `STUB: child <title> [after <place>, …]` lists a child in a plan-writing Run's `finish`, blocked by the children at those places, and with `STUB: correct the children` a `finish` refused for its children is called again with no Blocks. Offered `showcased`, it finishes with two checks, each with a one-pixel screenshot when its Brief names a Preview, and with `STUB: forget a screenshot` it first finishes with one missing and corrects it once refused. It lists the MCP servers it was given in its Transcript. `STUB: contribute <n> KB` makes a Contribution about that large, and the stub reads every part of its Work Item as a real Run should. The stub opens no pull request and pushes nothing: a test delivers GitHub's events for that, and the fake GitHub records each merge Code asks for, which the test then makes and reports as GitHub would.

### The web client

The web client is one page load: TanStack Router moves between its pages (ADR 0080), so the session, the live connection and what was read stay. Every page sits in the shell: a sidebar with Home, the **Inbox** and how many items wait in it, Work Items, Runs, Projects, Runners and, for an Admin, Teams; at its foot whether the pages are *Live* and the User menu, which holds the theme (Light, Dark or as the system, kept in the browser) and **Sign out**; and a header with the page's breadcrumbs. The tab names the page and what waits in the Inbox, such as `(4) WEB-7 · Sofa`. Moving to a page puts the focus on its heading and announces it; each action Sofa takes confirms in a toast. A page that can't be read says so with **Try again**; an address Sofa has no page at, or a Work Item or Project the Workspace doesn't have, says so with the way Home.

- **Home** (`/`) shows how much waits for the User, how many Work Items are under way and how many Runs run now, the first items of their Inbox, the Runs waiting or running, and the Work Items opened or done lately, each linking on. The account, linking a GitHub account and signing out are in the User menu; the GitHub App and its Connections on `/admin/github`, and adding a User on `/admin/users`.
- **Inbox** (`/inbox`) lists what waits for the User, and for an Admin what waits for the Admins, grouped by kind and newest first within each, and filtered by Project when it holds several: one row each, which opens the item beside the list at an address of its own (`/inbox/<item id>`; on a phone, on its own). Acting on an item that then leaves the Inbox opens the next one. An item is a Question to answer; a Gate to approve, with the spec's or plan's summary and **Read it all** for the whole of it and its attachments, approved or sent back with a comment; a Run gone wrong, with **Retry**, and **Go on without it** for a Panel's or a Discussion comment's; a Review past its fix round limit, with **One more round** and **Leave as is**; a pull request closed unmerged; a Request waiting for a delegating User; and a subscription Runner whose sign-in ends within three days or that refused a Run as signed out, with the command to sign it in again. Notices keeps the sign-ins it hears of from Execution, which tells it each `claude auth status` it records and all of them again when it starts. An item leaves the Inbox once Flow says its wait is over; Notices remembers each wait it hears of, so a wait that ends before Notices hears it begin, as a Gate approved at once can, never shows.
- **A Work Item's page** (`/work-items/<key>`, where Reports link to; the address `/projects/<key>/work-items/<key>` that earlier Reports link to goes there, ADR 0081) opens on a header: its title, state, Phase, Track (changed from its menu until it is done), Request, root and delegating User, and, when it waits for a User, what for with the same actions as the Inbox, a Gate's linking to its spec or plan rather than showing it again. Below are its sections, each at an address of its own and shown only when it has something: **Overview** (`/work-items/<key>`), each Phase of the Project's Flow with how it ended, who decided and their comment, **Mark as looked at** for one left Unverified, and each step of its Pattern, such as Plan's Panel, Synthesis and each Discussion round's comments and revision, or Review's Panel and triage of each round and Implement's fix rounds, with its Runs, each named by its Agent and linking to its page, and a plan that ran out of rounds with the Planners still objecting, a child's part of the plan above them; **Spec** and **Plan** (`/work-items/<key>/spec`, `…/plan`), its last spec or plan in full, a plan listing children with what each covers, its acceptance criteria and what blocks it; **Validation** (`/work-items/<key>/validation`, a root's once it reaches Showcase: the guide's summary, where it was shown, each check with its criterion, steps and screenshot, opened large on a click, and links to the pull request and its changed files; while it waits for a Preview, or its Preview failed, it says so, and a guide from before the head moved is kept under the Run that wrote it; a child's page links to its root's); **Children** (a split root's, with its Integration branch, each child's Phase, what it waits for and its pull request); **Findings** (every Finding of its Reviews with its Reviewer, its place, whether it blocks, and its settlement, a follow-up linking its issue); **Questions** (with their answers and who gave them); and **Pull request**. The Inbox and a Project's list name a child by its key and its root's.
- **A Run's page** (`/runs/<id>`) shows its Agent and Phase, its state and why, **Retry** or **Stop** where they apply, its Contribution (Markdown, with screenshots shown as images), its Question, its Transcript, followed as a running Run's grows while the page is scrolled to its end, and its Brief, beside its model, Sandbox, Runner, attempt and the Runs it retries or is retried by.
- **Runs** (`/runs`) lists the Workspace's latest hundred Runs, newest first, each with its Agent, Phase, Work Item, state and why, and Runner, filtered by waiting or running, ended or gone wrong (`GET /api/workspaces/{workspaceId}/runs?state=…`, repeatable, which leaves the Brief out and names each Run's Work Item, Agent and Runner), and by Project and Runner, all kept in the address; it changes live.
- **Work Items** (`/work-items`) lists the Workspace's Work Items across its Projects in a table, newest first: each with its key, title, Project, state, Phase, who delegated it and when it opened, a split root's children folded under it. It shows those not done by default, and filters by state (not done, waiting for a User, under way, done or every state), Phase, Project and who delegated them, asked of Flow (`GET /api/workspaces/{workspaceId}/work-items?state=…&phase=…&project=…&delegatingUser=…`, each but the last repeatable); a column sorts it. The filters and the sort are kept in the address, so a filtered list can be shared, and the list changes live. A Project's page (`/projects/<key>`) is the same list of its own Work Items, with **Settings** beside it.
- **Projects**, **Runners** and **Teams** (`/admin/teams`, for Admins; `/team` goes there) hold the Workspace's settings: a Project's settings (`/projects/<key>/settings`) its bindings, package hosts, Flow, each Phase with its cast and round limits, and its Agents in a table of their role, model and registration, each opening its form in a sheet beside the page, and Runners warns of a sign-in ending within three days.
- **A Phase's page** (`/projects/<key>/settings/phases/<Phase>`; `/projects/<key>/phases/<Phase>` goes there) shows its cast as slots: the Agent of a Solo Phase, or the Lead and the Panel of Plan and Review, where a User swaps, removes or adds an Agent, a Panel keeping two to five; Plan's Discussion round limit and Review's fix round limit, each 0 to 3; and its Gate, Sandbox and instructions (`PUT …/projects/<key>/phases/<Phase>` with `panel`, `discussionRounds` or `fixRounds`).

**Live updates.** The pages change as Runs do, over SignalR (ADR 0053): the App Gateway serves `/api/workspaces/{workspaceId}/live` to the Users of the Workspace, hears Flow's `WorkItemChanged`, Execution's `RunChanged` and Notices' `InboxChanged`, and tells each page what changed, which the page then reads again. A running Run's Transcript is read again every three seconds while it is open.

#### Showing the demo from the web client

As *Showing the demo on GitHub* above, but every step in Sofa is taken on its pages:

1. Label the issue `sofa`. The Project's page lists `DEMO-1`; open it. Triage's Run shows under Triage, live, and the Track it picks.
2. Spec's Question shows in the Inbox: answer it there. Sofa's comment on the issue now quotes the answer.
3. The spec waits in the Inbox, shown in full: approve it. The plan follows; send it back with a comment, then approve it.
4. Implement's Run shows on `DEMO-1`'s page; open it to see its Brief, its Transcript growing, then its Contribution with the screenshot.
5. Merge the pull request on GitHub: the page shows `DEMO-1` done and the pull request merged, without reloading.

### The Team

**Teams** (`/admin/teams`), for Admins, shows who is in the Workspace's Team, adds any User of the Workspace and removes members. Users added by GitHub login join the Workspace's Team, so they can spend its team Runners; those added before this were put in it when Identity next started.

### Databases

Identity, Connections, Flow, Execution, Intake, Code, Notices and Records keep their records in their own schemas through EF Core migrations, applied when they start. As every checkout shares `sofa-postgres-data`, a branch's new migrations are applied to that installation as soon as it starts, and `main` then runs on a schema ahead of its own; start a branch that adds migrations on a volume of its own (`--Sofa:PostgresVolume=…`). The integration tests never touch a volume: they start Postgres fresh each run. After changing a model, add a migration with the local tool:

```sh
dotnet tool restore
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Identity --output-dir Data/Migrations
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Connections --output-dir Data/Migrations
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Flow --output-dir Data/Migrations
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Execution --output-dir Data/Migrations
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Intake --output-dir Data/Migrations
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Code --output-dir Data/Migrations
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Notices --output-dir Data/Migrations
SofaGeneratingMigrations=true dotnet ef migrations add <Name> --project src/Sofa.Records --output-dir Data/Migrations
```

`SofaGeneratingMigrations` brings in EF's design package only for this, as its version of Roslyn clashes with Wolverine's runtime compilation.

## Tests

```sh
dotnet test --solution Sofa.slnx   # unit, architecture and integration tests; the integration tests need Docker
cd web && npm test                  # the web client's tests
cd web && npm run lint:deps         # the web client's import rules
cd web && npm run build && npm run screenshots   # every page in light, dark and at 390 px, checked by axe and the keyboard
```

The screenshots (ADR 0082) are taken of the built web client against a fake API answering from `web/fixtures/installation.json`, real Work Items of the test installation with their people renamed, for every address in `web/fixtures/routes.json`, into `web/screenshots/out/`; an address with `opens` is taken with that button or dropdown opened, such as the New Project dialog, and isn't tabbed through. On each page in light and dark, axe checks WCAG 2.2 AA, and in light, pressing Tab must reach every action, each showing where the focus is; the script fails on any problem. The web tests run axe over the same pages and fixtures (`src/shell/accessibility.test.tsx`), without colour contrast, which jsdom can't measure. CI's Web job runs the script on every pull request and keeps the screenshots as its `screenshots` artifact; a pull request changing a screen shows them.

The Conventions job (ADR 0077, 0078, 0079) checks the code as written, on every pull request and push. Run its checks with:

```sh
dotnet run --project tools/Sofa.Conventions -- code src tests tools/Sofa.Conventions web/src   # C# comments, one type per file, file sizes
cd web && npm run lint:comments     # comments in TypeScript, read with TypeScript's scanner
cd web && npm run lint:clones       # jscpd: a clone of 50 tokens within one project fails
cd web && npm run lint              # oxlint, whose react/no-multi-comp keeps one component to a .tsx file
git log --no-merges --format='%H%n%B%x00' origin/main..HEAD | dotnet run --project tools/Sofa.Conventions -- commits
dotnet run --project tools/Sofa.Conventions -- branch "$(git branch --show-current)"
tools/conventions-planted/check.sh  # each planted violation reported by its rule alone (after a Release build of the checker)
```

The checker reads C# with Roslyn: a comment of any kind fails, as does a file holding two top-level types or one not named after its type (`tests/Sofa.ArchitectureTests.Planted` holds its violations on purpose, so it's left out). It counts the non-blank lines of every `.cs`, `.ts` and `.tsx` file, the files of a `partial` type together, and gives a notice over 250, a warning on the pull request's diff over 500 and fails over 1000; migrations, `schema.d.ts` and `components/ui` are generated, so they're skipped. jscpd reads C# and TypeScript, and a clone made only of the files' imports or usings isn't counted, as it says nothing twice; a clone across projects is a notice. On a pull request, every commit is a Conventional Commit of one of the types in `AGENTS.md` with no AI attribution line, and the branch is named `<type>/<short-kebab-description>`. `tools/conventions-planted/` holds a violation of each, with what each check must report about it in `expected/`, and the job fails when a check reports more, less or something else.

The architecture tests (`tests/Sofa.ArchitectureTests`, ADR 0067) check the rules of ADRs 0068 to 0079 over every project under `src/`: which projects a service references, raw SQL naming its schema only through its DbContext, what `Sofa.Contracts` holds and where, no handler or endpoint saving or sending outside the outbox, every write over HTTP between services listed with its ADR in `HttpWritesBetweenServices.cs`, diagnostics kept in `Diagnostics/` and mapped by one `MapDiagnostics` in Development only, neither gateway keeping data or using a `…Rules` type, every App Gateway endpoint carrying an access policy, a service's shape (only `Program.cs` at its root and each namespace its folder's; `…Handler`, `…Endpoints`, `…Rules` and `…OnStart` being what their suffixes say; one DbContext, `Data/<Service>Db`; each `…Options` in a file of its own with its `Section`; each typed client named for the service it calls), handlers and endpoints never using one another, `…Rules` types and entities depending on no DbContext, bus, `HttpClient`, logger or clock and waiting on nothing, every interface having two implementations across `src/` and `tests/` (ADR 0078), and the tests' layout (ADR 0076): a unit test sits in the folder of `tests/Sofa.UnitTests` that mirrors the source folder it tests, with that folder's namespace, and answers HTTP and tells the time only through `tests/Sofa.UnitTests/Fakes/` (one `AnsweringHandler`, and `FakeTimeProvider`); an integration test waits only through `Eventually.EventuallyAsync`, never a fixed `Task.Delay`, and reads Postgres only through `SofaDatabase`. A test waiting for something not to happen waits for the service's log saying it decided so, through `ServiceLogs`. Each rule also runs over `tests/Sofa.ArchitectureTests.Planted`, a small assembly with one violation per rule, and must report exactly that one, so a rule that stops matching anything fails. A rule over method bodies reads the IL with Mono.Cecil, as ArchUnitNET doesn't see inside lambdas; a class of constants is also counted as used where a service's source names it, as the compiler inlines constants.

The web client's import rules (ADR 0075) are checked by dependency-cruiser, as configured in `web/.dependency-cruiser.cjs`: only a resource's query module (`queries.ts`, which owns its reads and the predicates its changes and live updates read again by), `live/` and `auth/` reach the generated API client; a feature reaches another only through its `queries.ts`, `words.ts` and components; `components/` reaches no feature or the shell; and only `main.tsx` and the shell reach the route tree (`shell/routes.tsx`, `shell/router.ts`), features linking through TanStack Router's typed `Link` and hooks. Each rule has a planted violation under `web/test/planted/`, and `web/test/plantedViolations.test.ts` checks each is reported by its rule alone.

The integration tests start their own copy of Sofa, so they run fine beside a running app host, with a fake GitHub of their own in place of GitHub's API, and build and run the stub Worker image (`tests/stub-worker`) in place of Claude Code. They hide the resources' own output (Postgres, npm, Vite and the services); set `SOFA_TEST_RESOURCE_LOGS=1` to see it, as CI does. To keep it instead, set `SOFA_TEST_RESOURCE_LOGS_DIR` to a directory: each resource's log is written to `<resource>.log` there, which keeps what a test that failed once was doing.

Every integration test shares the one running Sofa, and xunit runs test classes at once and the tests of a class one after another, so the suite takes as long as its longest class. The Flow's tests are split by area into `tests/Sofa.IntegrationTests/Flow/`, sharing `TestFlows`, `TestIntegrationBranches` and `TestPanels`; each test keeps its own GitHub account, Project, issue numbers and Runner, and the tests whose Integrator pushes outside its branch use a repository of their own, `acme/api`, as Code would refuse every pushing Run in the repository it was pushed to, and Showcase's split root another, `acme/shop`, out of their way. Run one class, or a few, with `--filter-class`, and time each test with `--output Detailed`:

```sh
dotnet test --project tests/Sofa.IntegrationTests --output Detailed -- --filter-class Sofa.IntegrationTests.Flow.PanelTests
```

CI runs the unit and architecture tests in the Backend job, and the integration suite in shards, each an Integration job starting its own Sofa with the classes its matrix entry in `.github/workflows/ci.yml` lists. The Backend job fails when a test class is in no shard, or in two, so a new class goes into the shard its time balances best.

## The API client

Building `Sofa.AppGateway` writes its OpenAPI description to `web/openapi/app-gateway.json`. After changing the App Gateway's API, rebuild it and run `npm run generate:api` in `web/`, and commit both (ADR 0022).
