# Architecture audit before milestone 3c

The evidence for milestone 3c's rules: what Sofa's code already does by an unwritten rule, where it breaks one, and where two parts do the same thing two ways. Read on `main` at `da39764`. Module, interface, seam, adapter, depth, leverage and locality are used as in the `codebase-design` skill. Paths are relative to the repository; line numbers are as of that commit.

Each finding is marked **Follows** (a rule the code keeps without being told), **Breaks** (code against a rule the rest keeps, or against an ADR), or **Two ways** (one concern done differently in different places).

## Summary

The project graph already keeps the services apart: every service references only `Sofa.ServiceDefaults` (and through it `Sofa.Contracts`), and no service reads another's schema. Inside a service, `*Rules` types are pure and static, every Wolverine handler is a static `…Handler` class, endpoints are static `…Endpoints` classes, "now" always comes from an injected `TimeProvider`, and the namespace always matches the folder. Nothing checks any of this; it holds because it was copied.

What doesn't hold:

1. **A handler's writes and its messages are not committed together.** Wolverine's durable outbox is on, but not tied to EF Core's transaction, so the promise of ADR 0012 ("each publishing through an outbox so a crash loses nothing") holds for neither handlers nor endpoints.
2. **Internal endpoints are open, including ones that change state and diagnostics ones**, among them one in Execution that issues a Run token for any Agent.
3. **HTTP writes between services that no ADR covers**: the App Gateway changes Identity's Users and Teams over HTTP, and Code's read of pull requests writes and publishes.
4. **The App Gateway carries domain logic** (which Team owns a Runner, a two-service saga for team Runners).
5. **The same small modules exist in several copies**: three `RecordsContributions` clients, two `ConnectionsTokens`, two `GitHubApiOptions`, two `GitHubPayloads`, two `KeptAsJson`, and retry policies differing per service for no visible reason.
6. **The web client refreshes after a mutation in three ways**, writes forms in two, and has no import boundaries and no TypeScript `strict`.
7. **Nothing enforces any of it**: no architecture tests, no analyzers beyond warnings-as-errors, and the comment and commit rules are checked by a hook outside the repository.

## 1. Between services

### Project references and data

- **Follows.** Every service's csproj references only `Sofa.ServiceDefaults` (`src/*/Sofa.*.csproj`); `ServiceDefaults` references `Contracts`; only `Sofa.AppHost` references the services, and `Sofa.Cli` references `Contracts`.
- **Follows.** Every DbContext sets `HasDefaultSchema(SofaServices.SchemaOf(...))`, and no service opens another's DbContext or schema.
- **Breaks.** Raw SQL names its schema literally instead of through the DbContext's schema: `src/Sofa.Flow/WorkItems/WorkItemHandler.cs:65` and `src/Sofa.Flow/WorkItems/WorkItemMoves.cs:112` (the same `update flow.projects …` twice), `src/Sofa.Identity/Setup/FirstUserSetup.cs:36`, `src/Sofa.Connections/GitHub/GitHubReturns.cs:21`.
- **Two ways.** Integration tests read Postgres directly across schemas in 9 files (such as `tests/Sofa.IntegrationTests/RunTests.cs:242`), where the rest go through HTTP.

### Messages

- **Follows.** Every queue name comes from `SofaServices`, every exchange from `SofaEvents` (ADR 0023, 0026), except two local queues in Flow and Code. Every event is published once, to its own fanout exchange.
- **Follows.** Contracts are `sealed record`s with `IReadOnlyList` fields; a command sits in the folder of the service that receives it, an event in the folder of the one that publishes it.
- **Breaks.** `FileFollowUp` and `FollowUpFiled` sit in `src/Sofa.Contracts/Flow/Findings.cs:81,84` though Intake receives and answers them. `IntegrationBranches.Of` (`src/Sofa.Contracts/Code/IntegrationBranches.cs:12`) is used by Flow alone.
- **Breaks.** `QuestionAnsweredInSofa` (`src/Sofa.Contracts/Intake/Requests.cs:33`) is named as an event but sent as a command to Intake's queue.
- **Breaks (vocabulary).** `TeamMember`, `WorkspaceMember` (`src/Sofa.Contracts/Identity/Teams.cs`) use "member", which `CONTEXT.md` avoids for User; `RepositoryTokenRequest` and `InstallationTokenRequest` reuse "Request".
- **Two ways (replies).** A command is answered by Wolverine's reply to sender (the gateways to Flow, Execution, Connections), by a reply routed by hand to the sender's queue (`src/Sofa.Identity/Program.cs:25`, `src/Sofa.Intake/Program.cs:21`), or by a fanout event only the sender listens to (`IntegrationBranchMade`, `PullRequestMergeRefused`, `src/Sofa.Code/Program.cs:26`). Reply names are `*Answer`, a past-tense event, or a noun (`AgentRegistration`).
- **Two ways (HTTP bodies).** `*Request`, `*ToSave`, `*ToKeep`, `*ToAdd`, `ApiKeyForARun`; reads as `*Summary`, `*Details`, `RequestNow`. `ProjectBound`, an event, is also an HTTP body (`src/Sofa.Code/Bindings/FlowBindings.cs:20`). The App Gateway's `InboxItem` (`src/Sofa.AppGateway/Notices/NoticesClient.cs:5`) copies Notices' `InboxItemSummary` by hand.
- **Two ways (logic in Contracts).** `SecretScrubbing` runs in both Execution (`src/Sofa.Execution/Runs/TranscriptToRecords.cs:27`) and Records, where ADR 0043 places it in Records. Flow's rules checked by Execution at `finish` (`PlannedChildren.ProblemWith`, `PhaseOutcomes`, `Settlements.Named`; ADR 0063, 0064), `SofaTools.AllowedIn`, and `ClaudeAuthStatus.Read` are logic in Contracts on purpose. The tool names in `SofaTools.cs:15-25` are repeated as literals in `src/Sofa.AgentGateway/Mcp/RunTools.cs:19,52,66`. Shared enums (`Sandbox`, `Vendor`) sit in `Contracts/Flow`, so Connections' types depend on Flow's namespace.

### The outbox

- **Breaks ADR 0012.** `src/Sofa.ServiceDefaults/Messaging.cs:31-56` turns on durable inboxes and outboxes in each schema, but no service uses Wolverine's EF Core integration (`UseEntityFrameworkCoreTransactions`, `AutoApplyTransactions`, `IDbContextOutbox`). Handlers call `SaveChangesAsync` themselves, up to six times in one (`src/Sofa.Flow/Projects/ProjectHandler.cs`), and their cascaded messages go to the outbox in another transaction. Endpoints save and then `PublishAsync` (`src/Sofa.Code/PullRequests/PullRequestEndpoints.cs:60-64`, `src/Sofa.Execution/Runners/RunnerEndpoints.cs:66-69`, `src/Sofa.Connections/GitHub/WebhookEndpoints.cs:64`), so a crash between the two loses the event. Flow and Execution make up for some of it with "republish on start" services (`RepublishBindingsOnStart`, `RepublishSignInsOnStart`, `PendingRegistrationsOnStart`).
- **Two ways.** Execution publishes a Run's change by returning it (`src/Sofa.Execution/Runs/RunHandler.cs:31`) and also through `RunChanges`, which publishes from a scope of its own (`src/Sofa.Execution/Runs/RunChanges.cs:48-57`).

### HTTP between services

- **Follows.** Every internal client is a concrete typed `HttpClient` named `<TargetService><Thing>` (`ConnectionsRepositories`, `FlowBindings`, `IdentityTeams`…), with a `static Uri Address` built from `SofaServices` and registered with `AddHttpClient<T>`. The app host's `WithReference` graph matches them (`src/Sofa.AppHost/AppHost.cs:58-112`).
- **Breaks ADR 0012 (writes over HTTP with no ADR).** The App Gateway changes Identity over HTTP: GitHub links, adding Users, adding and removing Team users (`src/Sofa.AppGateway/Identity/IdentityUsers.cs:34,41,56,63`). Code's `GET …/pull-requests` saves and publishes while answering a read (`src/Sofa.Code/PullRequests/PullRequestEndpoints.cs:13-64`). Writes covered by ADRs: tokens (0025, 0027), Identity's code trade with Connections (0029), API keys (0032), the CLI's sign-in (0033), Contributions (0040), Repository tokens (0044).
- **Breaks (protection).** Internal services authenticate no caller (the Known gap "Open endpoints on the box"). Execution takes `userId`, `admin` and `teamId` from the query (`src/Sofa.AppGateway/Execution/ExecutionClient.cs:16`) and `LimitRunsAtOnce` carries `IsAdmin`, so any caller on the box can claim to be an Admin. Only Connections' `opened-for-a-run` checks a shared secret.
- **Breaks (diagnostics).** Mapped in every environment: `src/Sofa.Execution/Runs/RunTokenEndpoints.cs:7` issues a real Run token for any Agent id; `src/Sofa.Intake/Diagnostics/DiagnosticsEndpoints.cs:12-15` invokes `PostReport` and `AskOnRequest`, which post to GitHub; `src/Sofa.Flow/Runs/TestRunEndpoints.cs:16` sends `StartRun`; `src/Sofa.Flow/Agents/AgentDiagnosticsEndpoints.cs:12`. Their mapping methods are named five ways (`MapDiagnostics`, `MapAgentDiagnostics`, `MapRunTokenDiagnostics`, `MapRoundTrips`, `MapTestRuns`).
- **Two ways (copies).** Three `RecordsContributions` clients (Flow, Execution with its own timeout and no resilience handler, the Agent Gateway's `ServiceReads.cs:61`); two `ConnectionsTokens` (Code returns the problem, Intake throws); `GitHubApiOptions`, `GitHubPayloads`, `BindingRules` and `ProjectBoundHandler` in both Code and Intake; `PublicAddressOptions` and its validation in both Intake and Connections; `KeptAsJson` in Flow and Execution. The GitHub client header setup is copied verbatim (`src/Sofa.Code/GitHub/GitHubRepositories.cs:16-22`, `src/Sofa.Intake/GitHub/GitHubIssues.cs:14-20`). ADR 0012's "shared client library" for outside systems doesn't exist.
- **Two ways (errors).** Clients answer a failure with null on 404, a problem in the result (MVC `ProblemDetails`, or a private `Problem` record), an exception, or a log line. The App Gateway has both `ServiceAnswer<T>` and `IdentityAnswer<T>` for the same thing.
- **Risk.** `AddStandardResilienceHandler` (`src/Sofa.ServiceDefaults/Extensions.cs:28`) retries POSTs too; only Execution's client for Records turns it off.

## 2. The gateways

### App Gateway

- **Follows.** Access is checked by `MapAdminsOnly` and `MapUsersOfTheWorkspaceOnly` groups with the `UseWorkspaceAccess` middleware (`src/Sofa.AppGateway/Access/WorkspaceAccess.cs:18-51`); the Workspace id always comes from the checked route. It keeps no data beyond Wolverine's own tables.
- **Two ways (access).** An inline Admin check in `src/Sofa.AppGateway/Execution/RunnerEndpoints.cs:61-63`, and another through `WorkspaceAdmins` in `src/Sofa.AppGateway/Connections/GitHubAppEndpoints.cs:183`.
- **Two ways (fronting).** YARP routes in code for Identity (`src/Sofa.AppGateway/IdentityRoutes.cs:30`, a hard-coded `http://identity`) and in `appsettings.json` for webhooks to Connections; everything else is a hand-written endpoint over a `*Client` or `InvokeAsync`.
- **Breaks (logic in the gateway).** It picks the Team that owns a Project's Agents or a team Runner (`src/Sofa.AppGateway/Flow/ProjectEndpoints.cs:82`, `src/Sofa.AppGateway/Execution/RunnerEndpoints.cs:66`), and runs a saga across two services: save the key in Connections, then `CreateRunner` in Execution (`RunnerEndpoints.cs:78-87`). Joining Flow's Work Items with Identity's names (`WorkItemEndpoints.cs`) is composition, which a gateway may do.
- **Two ways (OpenAPI).** Some endpoints return bare lists, others `Results<Ok, ProblemHttpResult>`; 404 and 409 are declared unevenly. `GetTranscript` checks the Run's Workspace through Execution, `GetContribution` doesn't.

### Agent Gateway

- **Follows.** It checks the Run token and that the Run still runs before every tool (`src/Sofa.AgentGateway/Mcp/OnlyWhileTheRunRuns.cs`, ADR 0039); `finish` and `ask` change state only by commands.
- **Breaks.** `RunTools.RootOfAsync` (`src/Sofa.AgentGateway/Mcp/RunTools.cs:37-50`) decides which Contributions a child Run reads, and `WorkItemText.cs` (293 lines) writes agent-facing text while Briefs are written in Flow: the text an agent reads is composed in two services. No `AddProblemDetails`. ADR 0012's table still lists a claim protocol, which ADR 0037 replaced.

## 3. Inside a service

### Domain rules

- **Follows.** Every `*Rules` type is a pure `public static class`: no DbContext, bus, HttpClient, clock or `async` (time is a parameter, such as `PushRules.Judge(pushed, grants, now)`). Code's handlers are a thin shell over its Rules (`src/Sofa.Code/MergeQueue/MergeQueueHandler.cs`).
- **Two ways.** Pure decisions also live in types not named Rules (`SandboxAccess`, `DefaultFlow`, `RedeliveryPlan`, `WebhookSignature`, `InstallationLifecycle`), and in rich entities: Flow's `WorkItem` (21 methods, private setters) and Execution's `Run`. Other entities are bags of public setters (Code's `QueuedMerge`, `KeptPullRequest`; Intake's `Request`; Notices' `InboxItem`; Records; Connections' `Persistence/Entities.cs`). Some Rules are constants only (`QuestionRules`, `RequestRules`).
- **Breaks.** Branching domain logic in endpoints and handlers with no Rules behind it: `src/Sofa.Code/Repositories/RepositoryTokenEndpoints.cs:17-101` (12 branches), `src/Sofa.Identity/GitHub/GitHubSignInEndpoints.cs`, `src/Sofa.Connections/GitHub/ConnectionEndpoints.cs`, `src/Sofa.Notices/Inbox/InboxHandler.cs:13-48` (Notices has no Rules; `InboxRules` sits at the bottom of the handler file), and `src/Sofa.Execution/Runs/RunHandler.cs:73-84,155-157`.

### Handlers and endpoints

- **Follows.** Every handler is a `public static class …Handler` with static `Handle` methods taking the DbContext as a parameter; no instance handlers, no sagas. Endpoints are `public static class …Endpoints` with `Map<Plural>(this IEndpointRouteBuilder)`, using the DbContext directly.
- **Breaks.** Handler logic in classes not named Handler, taking eight parameters: `src/Sofa.Intake/Requests/RequestIntake.cs:15`, `src/Sofa.Intake/Questions/AnswersOnTheIssue.cs:13`.
- **Breaks (shallow seams).** Handlers and endpoints call one another's public statics: `GitHubEventHandler` → `MergeQueueHandler.ConcludeAsync`, `WhetherItMergesHandler.First`; `MergeQueueHandler` → `PullRequestEndpoints.Seen`; `RepositoryTokenEndpoints` → `ProjectBoundHandler.KeepAsync`. Code's merge-queue helpers thread 8 to 11 parameters (`MergeQueueHandler.cs:99,142`): a missing `MergeQueue` module shows through.
- **Two ways.** One message per handler class in Intake, six in `ProjectHandler` and `GateHandler`. Startup work as `BackgroundService`s (Flow, Execution), a static called from startup (Identity), or inline in `Program.cs` (Flow's `OlderProjects`). Writes from Users arrive as commands (gateway → Flow), but Identity, Records, Connections and Code also take writes as plain HTTP.

### Program.cs and shared setup

- **Follows.** `AddServiceDefaults` → `AddSofaMessaging` → problem details → `TimeProvider` → DbContext → migrate → `Map…`.
- **Two ways (looks accidental).** Retry policies differ per service: Postgres "too many clients" only in Code, `HttpRequestException` only in Flow and Code (Intake calls GitHub with none), concurrency only in Flow, unique violation only in Notices (which also catches it in the handler). Identity lacks `ServiceLocationPolicy.AlwaysAllowed`, Connections lacks `AlwaysUseServiceLocationFor<ConnectionsDb>`. Notices, the Agent Gateway and Knowledge lack `AddProblemDetails`. Connections registers and migrates its DbContext its own way (`Persistence/PersistenceSetup.cs`), names the folder `Persistence/` instead of `Data/`, and hand-rolls snake case instead of `UseSnakeCaseNamingConvention()`. `src/Sofa.Flow/Program.cs:85` passes `TimeProvider.System` past the registered one. Identity forwards `X-Forwarded-Host`, the App Gateway doesn't.
- **Breaks (ServiceDefaults).** `Messaging.IsGeneratingOpenApiDocument` matters to the App Gateway only; `MapDefaultEndpoints` maps `/health` in Development only while the app host always checks it.
- **Follows.** "Now" is always `TimeProvider.GetUtcNow()`; ids are `Guid.CreateVersion7()` (except `Guid.NewGuid` in three places); options are `sealed class XOptions` with a `Section` constant. **Two ways:** ids made in entities, handlers or endpoints; options classes inside endpoint and adapter files.
- **Breaks (folders).** Files at a project's root that belong in a feature folder (Connections' `ConnectionsSetup.cs` and `PublicAddress.cs`, Identity's `IdentityStartup.cs`, Intake's `IntakeOptions.cs` holding two options and `SofaAddress`); `src/Sofa.AgentGateway/WorkItems/ServiceReads.cs` holds three clients.
- Knowledge is an empty service (`src/Sofa.Knowledge/Program.cs`, 12 lines).

### Deep modules worth copying

`RunChanges.ChangeAsync(runId, change)` (scope, concurrency retry, auto-retry and publishing behind one call); `WorkItemMoves`; Intake's `GitHubIssues` behind three role interfaces (ADR 0018); `ICredentialVault`; `IWorkerContainers` and `IWorkerNetwork` in front of Docker; Records' `IFileStore`; `AddSofaMessaging`. Shallow: `IdentityGitHubAccounts.HolderWithAccessToTheWorkspacesProjectsAsync` (a forward), the single-`GetAsync` client copies, constant-only Rules.

## 4. The web client

- **Follows.** Every App Gateway call goes through the generated client (`web/src/api/client.ts`), except `/account/*` (`web/src/auth/account.ts`, ADR 0025) and one blob read in `workItems/Contribution.tsx:47-58`. Live updates map each message to an invalidation predicate (`web/src/live/liveConnection.ts`, ADR 0053). Pure helpers sit in `words.ts`, `binding.ts`, `lib/retries.ts`, `admin/readReturnFromGitHub.ts`. `components/ui` is only ever added to, never edited.
- **Two ways (refreshing after a mutation).** Invalidating with a predicate imported from `live/` (`WaitActions.tsx:18-21`, `WorkItemPage.tsx:132,280`), an `onChanged={() => query.refetch()}` prop (`ProjectPage.tsx`, `PhasePage.tsx`, `TeamPage.tsx`, `RunnersPage.tsx`), or nothing, waiting for the live message (`RunCard.tsx:92`). The live predicate parses openapi-react-query's key shape (`liveConnection.ts:11-17`). There is no per-resource query module owning its hooks and invalidation.
- **Two ways (where queries live).** A `useX.ts` file (`inbox/useInbox.ts`), a private hook in a page (`RunnersPage.tsx:37`), a shared hook in `components/workspace.ts`, or inline in a page (most). `HomePage` reads `/api/me` twice.
- **Two ways (forms).** React Hook Form in four forms (`SignInPage`, `SetupPage`, `AddUserCard`, `GitHubAppCard`); `useState` in the rest, such as `PhasePage.tsx:74-80` with seven fields. `Field` is used only by the two RHF pages.
- **Breaks (roadmap).** TanStack Table isn't installed; the one table is hand-written (`WorkItemPage.tsx:404-437`).
- **Breaks (layering).** `components/SignedIn.tsx` is the app shell (`Page`, `Navigation`) and imports `inbox` and `live`; `components/workspace.ts` holds a data hook. Feature imports: `inbox → workItems`, `projects → workItems/words`, `workItems → live`, `pages/HomePage → admin`; no cycles.
- **Breaks (logic in components).** Pure functions inside pages: `WorkItemPage.tsx` (`stepsOf`, `nameOfStep`, `stillObjecting`, `waitOf`, `placeOf`, `settlementOf`, `issueOf`), `ProjectPage.tsx` (`castOf`, `limitsOf`), `PhasePage.tsx` (`roundsOf`), `RunCard.tsx` (`mayBeRetried`). Duplicates: `gates` in both `projects/words.ts:7` and `workItems/words.ts:43`, one date format built three times, `stillObjecting` redoing `together`. The biggest mixed pages: `WorkItemPage.tsx` (571 lines, 12 components), `ProjectPage.tsx` (444), `PhasePage.tsx`, `RunnersPage.tsx`, `WaitActions.tsx` (8 mutations).
- **Two ways (paths).** No router: `App.tsx:19-50` splits `location.pathname`; path builders exist (`projectPath`, `phasePath`, `workItemPath`) but paths are also built inline (`ProjectsPage.tsx:38,56`, unencoded), and parsing is a separate copy of the scheme.
- **Lint and types.** oxlint with two explicit rules and no import-boundary rule; `tsconfig.app.json` has no `strict`. `lib/utils.ts` re-exports `cn` and nothing imports it.

## 5. Tests

- **Follows.** xUnit v3 with plain `Assert`, no mocking library; test names are snake_case sentences in domain terms; classes `<Type>Tests` in a folder and namespace per service. Unit tests target pure statics (Rules, parsers, statics pulled out of handlers); no DbContext is faked and no unit test needs Docker. Integration tests share one Aspire host (`SofaApp`), with `FakeGitHub` and the stub Worker as seams. Web tests are colocated, go through `test/fakeGateway.tsx` (a `fetch` stub keyed `"METHOD /path"`), never mock the API hooks.
- **Two ways.** Hand-written fakes reinvented per file (five `HttpMessageHandler` fakes, two clock fakes); `EventuallyAsync` copied into four integration classes; fixed delays in `FlowTests.Integration.cs:35` and `IntakeTests.cs:40,53`; `PostgresVolumeTests` builds its own host; `App.test.tsx` and `session.test.ts` skip the shared helpers. Unit test folders are flat while `src` has feature folders.
- **Gaps.** No unit tests for Knowledge, ServiceDefaults, the app host, `web/src/live`, `pages` or `components`.

## 6. Enforcement today

- `Directory.Build.props`: nullable, implicit usings, `TreatWarningsAsErrors`, central package management. No analyzers, `AnalysisLevel` or `EnforceCodeStyleInBuild`; `.editorconfig` covers whitespace only.
- CI (`.github/workflows/ci.yml`): build, the committed OpenAPI description and generated client must match, `dotnet test`, oxlint, typecheck, vitest, build. No architecture tests, no format check, no commit or branch-name check.
- The commit hook refusing AI attribution lives in the user's global git hooks, not in the repository. No check keeps code free of comments.
- The only tests close to architecture tests are `tests/Sofa.UnitTests/Contracts/SofaServicesTests.cs` and `SofaToolsTests`.
