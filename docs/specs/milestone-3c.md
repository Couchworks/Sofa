# Milestone 3c: Architecture pass

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 3b; the evidence is `docs/research/architecture-audit.md`.

## Goal

Sofa's architecture has been kept by copying: the services stay apart, decisions sit in pure `…Rules` types and handlers follow one shape, because each slice copied the last. Nothing checks it, and the audit found where copying failed: a handler's writes and its messages aren't committed together, internal endpoints write over HTTP with no ADR behind them, the App Gateway decides things, the same plumbing differs per service, and the web client refreshes after a mutation three ways.

This milestone writes the rules down as ADRs 0067 to 0079, makes each a test that runs in CI and fails on a planted violation, and makes the code match them, before milestone 4 adds Validate. Nothing changes for a User; milestone 3d's UI pass comes next.

## The rules

| ADR | Rule | Checked by |
|---|---|---|
| 0067 | Architecture rules are tests, each with a planted violation; no baselines | the planted tests |
| 0068 | Services reference only Contracts, ServiceDefaults and shared libraries; each reads only its schema; HTTP between services reads, and its writes are an allow-list of ADRs | csproj test, ArchUnitNET, allow-list test |
| 0069 | A handler's or endpoint's writes and its messages commit together | ArchUnitNET |
| 0070 | Decisions live in pure `…Rules` types and entities; handlers and endpoints load, call and save | ArchUnitNET (purity), review (thinness) |
| 0071 | What Contracts holds, where each type sits, how messages are named | ArchUnitNET, review (tense) |
| 0072 | The gateways check access, forward and compose, and decide nothing | ArchUnitNET |
| 0073 | A service's shape: feature folders, suffixes, diagnostics only in Development | ArchUnitNET |
| 0074 | Shared plumbing set once in ServiceDefaults; GitHub's in `Sofa.GitHub` | ArchUnitNET, review |
| 0075 | The web client: query modules, React Hook Form, folders, `strict` | dependency-cruiser, `tsc`, review (forms) |
| 0076 | Test layout | ArchUnitNET, review (web) |
| 0077 | No comments, Conventional Commits and branch names, checked in CI | the Conventions job |
| 0078 | Each piece of knowledge has one home; no interface without two implementations | jscpd in the Conventions job, ArchUnitNET, review |
| 0079 | One type per file; files over 250, 500 and 1000 lines noticed, warned and failed | the Conventions job, oxlint |

## What it builds

Each slice lands its rules' tests, their planted violations and the fixes that make them pass together, so `main` stays green. Where a rule is kept by review, the slice fixes what the audit names.

### 1. The harness and the seams between services

- `tests/Sofa.ArchitectureTests`, on ArchUnitNET, referencing every project under `src/`, and `tests/Sofa.ArchitectureTests.Planted`, an assembly with one violation per rule; a test runs each rule over it and asserts it reports exactly its planted violation (ADR 0067).
- The rules on references and data (ADR 0068): a test reading every csproj allows a service only `Sofa.Contracts`, `Sofa.ServiceDefaults` and `Sofa.GitHub`; raw SQL names its schema through the DbContext, so the literal `flow.`, `identity.` and `connections.` in Flow, Identity and Connections go, and Flow's project-counter SQL is written once.
- The rules on Contracts (ADR 0071): every type is used by two assemblies or more, so `IntegrationBranches.Of` moves into Flow; every published event has its exchange in `SofaEvents`; a folder's commands and events belong to its service, so `FileFollowUp` and `FollowUpFiled` move to `Contracts/Intake`. The renames: `QuestionAnsweredInSofa` to a command's name, `TeamMember`, `WorkspaceMember` and `TeamMemberToAdd` to `…User`, `RepositoryTokenRequest` and `InstallationTokenRequest` to `…TokenAsked`; replies named `…Answer`. `IntegrationBranchMade` and `PullRequestMergeRefused` become replies to `MakeIntegrationBranch` and `QueueForMerge`. `RunTools` takes the tools' names from `SofaTools`. Renamed messages land with none of the old name in flight, which the integration suite's fresh database and an empty queue on the trial installation give.
- The plumbing (ADR 0074): `AddSofaMessaging` sets the same retry policies and service location everywhere; `AddSofaDb<TDb>` replaces each service's DbContext setup, Connections' included, whose `Persistence/` becomes `Data/` with `UseSnakeCaseNamingConvention()` (its migration renames nothing, as the names come out the same); problem details in Notices, the Agent Gateway and Knowledge; the standard resilience handler stops retrying non-idempotent requests. `Sofa.GitHub` takes GitHub's client setup, `GitHubApiOptions` and the webhook payloads from Code and Intake. Copies inside one service, `KeptAsJson` and `PublicAddressOptions`, move to ServiceDefaults. These clear the clones jscpd finds across projects (ADR 0078).
- One type per file in `Sofa.Contracts` (ADR 0079), as its folders move anyway: `Flow/WorkItems.cs`'s 29 types and the rest each get a file named after them.

**Shown when:** the architecture tests pass in CI, a reference from Flow to Code's project, a literal schema in SQL, a contract used by one service and a contract in another service's folder are each reported by their rule in the planted assembly, and the integration suite passes.

### 2. The transactional outbox

- `AddSofaMessaging` turns on Wolverine's EF Core transactions and `AutoApplyTransactions()` (ADR 0069). Handlers stop saving: each returns its messages and Wolverine commits its DbContext and outbox together. Endpoints that write and send go through `IDbContextOutbox<TDb>`.
- Handlers that saved several times (Flow's `ProjectHandler`, Code's `GitHubEventHandler` and `MergeQueueHandler`, among others the test finds) become one unit of work, or, where a save must land before a call to GitHub, two messages; the slice's pull request lists each such split.
- Execution's `RunChanges` commits through the outbox; `RunHandler` publishes one way.
- The rule: no `…Handler` or `…Endpoints` type calls `SaveChangesAsync`, `PublishAsync` or `SendAsync`.

**Shown when:** the rule test passes and fails on a planted handler that saves itself and a planted endpoint that publishes after saving; a handler failing after its writes, as a concurrency conflict does, leaves neither its writes nor its messages, shown by Flow's existing retry on a conflict sending each message once; and the integration suite passes three times in a row.

### 3. HTTP between services and the gateways

- `tests/Sofa.ArchitectureTests/HttpWritesBetweenServices.cs` lists each allowed write with its ADR (ADR 0068); a test fails on any other `MapPost`, `MapPut`, `MapPatch` or `MapDelete` outside the gateways and `Diagnostics/`.
- The App Gateway's writes to Identity (adding a User, a Team's Users, a GitHub link) become commands with replies; Code's read of a Work Item's pull requests answers from what Code keeps, and refreshing them from GitHub moves to a handler sent by that read.
- The App Gateway decides nothing (ADR 0072): picking the Team behind a Project's Agents and a team Runner moves to Flow and Execution; a team Runner is made by one `CreateTeamRunner` command to Execution, carrying the id of the key the App Gateway saved in Connections first (ADR 0032); no internal call carries `admin`, `userId` or `teamId` as authority in its query; inline Admin checks become groups. `IdentityAnswer` folds into `ServiceAnswer`; the App Gateway's `InboxItem` uses Notices' contract. YARP's routes, Identity's and the webhooks', are declared together in code.
- The Agent Gateway: what a child Run reads of its root (`RunTools.RootOfAsync`) moves to Flow, which answers it with the Work Item.
- Diagnostics (ADR 0073): every service's are in `Diagnostics/`, mapped by one `MapDiagnostics` in Development only, including Execution's Run-token issuing and Intake's handler invocations; the integration suite runs in Development.

**Shown when:** the rule tests pass and each fails on its planted violation (an unlisted write, a gateway using a `…Rules` type, an App Gateway endpoint with no access policy, diagnostics mapped outside `Diagnostics/`), a service started in Production answers 404 on its diagnostics, and the integration suite passes.

### 4. A service's shape and its decisions

- The rules of ADR 0073 and ADR 0070: folders and namespaces, suffixes, one DbContext in `Data/`, options in their own files, handlers and endpoints never calling one another, `…Rules` and entities pure.
- The moves they need: root files (`ConnectionsSetup`, `PublicAddress`, `IdentityStartup`, `IntakeOptions`) into feature folders; Intake's `RequestIntake` and `AnswersOnTheIssue` into its handlers; the Agent Gateway's `ServiceReads` into one file per client; Execution's `RunTokenClient` named as a client of Identity; Notices' `InboxRules` into its own file; Flow's `OlderProjects` and Identity's setup code as `…OnStart`.
- Code's `MergeQueue` module takes `ConcludeAsync`, `MergeNextAsync` and the judging of pushes from its handlers, behind a small interface; `PullRequestEndpoints.Seen` moves into `PullRequestRules`.
- Decisions out of the endpoints and handlers the audit names: Code's `RepositoryTokenEndpoints`, Identity's `GitHubSignInEndpoints`, Connections' `ConnectionEndpoints`, Notices' `InboxHandler`, Execution's `RunHandler`; each into a `…Rules` type or an entity, with unit tests.

**Shown when:** the rule tests pass and each fails on its planted violation (a root file, a namespace off its folder, a `Handle` method outside a `…Handler`, a handler calling an endpoint, a `…Rules` type taking a `TimeProvider`), and the integration suite passes.

### 5. The web client

- A `queries.ts` per resource (ADR 0075), owning its hooks and invalidation predicates; mutations and `live/` invalidate through them, so the `onChanged={() => refetch()}` props and the predicates imported from `live/` go. `useWorkspace` moves to a query module; `HomePage` reads `/api/me` once.
- Every form on React Hook Form with `Field`: Projects, a Project's binding, a Phase, a Wait's actions, a Work Item's Track, Team and Runners.
- Pure decisions out of components into `.ts` modules with tests: `WorkItemPage`'s `stepsOf`, `waitOf`, `placeOf`, `settlementOf`, `issueOf` and the rest, `ProjectPage`'s `castOf` and `limitsOf`, `PhasePage`'s `roundsOf`, `RunCard`'s `mayBeRetried`; one `gates`, one date format.
- `lib/paths.ts` builds and parses every path; `App.tsx` uses its parser.
- `shell/` takes `SignedIn`, `Page` and `Navigation`, and `pages/`'s Home, Setup and Sign-in move to `shell/` and `auth/`; `lib/utils.ts` goes.
- `strict: true` in `tsconfig.app.json`.
- dependency-cruiser as `npm run lint:deps` in the web job, with planted files under `web/test/planted/` that each break one rule.

**Shown when:** `lint:deps`, `typecheck` and the web tests pass in CI, `lint:deps` rejects each planted file (a page importing `@/api/client`, a feature importing another's internals, `components/` importing a feature), and every page works as before against the integration suite's gateway.

### 6. Tests and conventions

- Unit tests move to `<Service>/<Feature>/<Type>Tests.cs`; `tests/Sofa.UnitTests/Fakes/` holds one answering `HttpMessageHandler`, and `FakeTimeProvider` replaces the hand-written clocks (ADR 0076).
- Integration tests: one `EventuallyAsync`, no fixed delays (`FlowTests.Integration.cs`, `IntakeTests.cs`), Postgres read only through `SofaDatabase`.
- Web tests: `App.test.tsx` and `session.test.ts` through `renderWithQueries` and `fakeGateway`.
- The Conventions job (ADR 0077): a small checker of comments, reading C# with Roslyn and TypeScript with its scanner; commit messages and branch name checked on pull requests.
- One type per file everywhere else (ADR 0079): the checker reads C# with Roslyn, oxlint's `react/no-multi-comp` or the checker reads components; the rest of the 107 C# files holding several types are split, and `WorkItemPage.tsx`'s twelve components become files of their own.
- File sizes (ADR 0079): notices over 250 non-blank lines, warnings over 500, a failure over 1000. The files over 500 come under it by splitting what they hold: `WorkItemFlowTests.cs` (1012), Flow's `WorkItem.cs` (937) into modules such as its Split and its Findings rather than `partial` files, `FlowTests.cs` (834), `FakeGitHub.cs` (588) and `WorkItemPage.tsx` (571).
- Saying each thing once (ADR 0078): jscpd as a pinned development dependency, failing on a clone of 50 tokens within one project and reporting one across projects; the clones within a project go, most of them shared fixtures in Flow's unit tests and the integration tests' waits. An interface in `src/` with fewer than two implementations across `src/` and `tests/` is inlined, which ArchUnitNET checks.

**Shown when:** the test-layout and interface rules pass and fail on their planted violations, and the Conventions job fails on a pull request with a planted comment, a planted file of two types, one over 1000 lines, a planted clone within a project, a commit of no Conventional type, a commit with an AI attribution line, and a branch named outside the convention, and passes on this milestone's own.

## Out of scope

Services authenticating one another (Known gap "Open endpoints on the box"), which this milestone narrows by removing authority from query strings and diagnostics from Production but doesn't close; a router library and TanStack Table in the web client, with the rest of the UI (milestone 3d); live updates for Projects, Runners and Teams; Knowledge's own work (milestone 5), which only gets the shared setup; the Known gaps that aren't architecture, such as Postgres connections in the integration tests beyond the shared retry policy.

## Shown when

Every architecture test passes in CI and each planted violation is reported by exactly its rule, on .NET and web alike; the Conventions job passes on the milestone's pull requests; the integration suite passes three times in a row on `main`; and, as the outbox and the new commands touch every service, milestone 3b's demo runs once more on `Couchworks/sofa-trial-web` on a subscription Runner, end to end.
