# Shared plumbing is set once, and GitHub's lives in its own library

What every service needs is set in `Sofa.ServiceDefaults`, behind one call per concern, rather than repeated in each `Program.cs`:

- `AddSofaMessaging` sets Wolverine, its transactions (ADR 0069), service location for the service's DbContext and the same retry policies for every service: Postgres refusing for too many clients, a concurrency conflict, an `HttpRequestException`.
- `AddSofaDb<TDb>` registers the DbContext on the shared data source with snake-case names and migrates it at start.
- Problem details and the exception handler, and `TimeProvider`.

GitHub's client setup, `GitHubApiOptions` and its webhook payloads, copied today between Code and Intake, move into `Sofa.GitHub`, a library either may reference: the shared client library ADR 0012 promised. A library holds no handlers, endpoints or DbContext, and references no service.

A typed client of another service stays in the service that uses it, reading only what it needs, so three services may each have their own `RecordsContributions`; a narrow interface for each caller is what keeps the services apart.

## Considered Options

- **Shared typed clients** in one library: one copy, but each service would see every read of every other, and changing one service's client would change them all.
- **Policies per service**: each set to what it needs, but today's differences were accidents, such as Intake calling GitHub with no retry.

## Consequences

- Connections' own DbContext setup and its `Persistence/` folder go, for `AddSofaDb` and `Data/`.
- The standard resilience handler doesn't retry non-idempotent requests between services.
