# A service's shape: feature folders and the suffixes that say what a type is

Inside a service:

- **Folders.** Code lives in feature folders named for what they hold (`WorkItems/`, `MergeQueue/`) and in `Data/` for the DbContext, its design-time factory and migrations. Only `Program.cs` sits at the project's root. A type's namespace is its folder's.
- **`…Handler`**: a static class whose static `Handle` methods are Wolverine's handlers; only `…Handler` types have them. One class may handle several messages of one aggregate.
- **`…Endpoints`**: a static class with one `Map<Plural>(this IEndpointRouteBuilder)`.
- **`…Rules`**: a pure static class (ADR 0070).
- **`Data/<Service>Db`**: the service's one DbContext.
- **`…Options`**: an options class, in a file of its own, bound from its `Section`.
- **`<Service><Thing>`**, such as `FlowBindings`: a typed client of another service, or `GitHub<Thing>`, such as `GitHubIssues`, of GitHub, the one outside system a service calls itself. One class per name in a service.
- **`…OnStart`**: a `BackgroundService` doing work once when the service starts.
- **Diagnostics** live in `Diagnostics/`, are mapped by one `MapDiagnostics` per service, and only in Development.

Handlers and endpoints never call one another; what two of them share is a module of its own, such as Code's `MergeQueue`, so its interface is what callers use rather than another handler's statics.

ArchUnitNET checks every item above.

## Considered Options

- **Layer folders** (`Handlers/`, `Endpoints/`, `Entities/`): types found by kind, but a change to one feature spreads over every folder; suffixes already say the kind.
- **One message per handler class**: easy to find, but handlers of one aggregate share loading and helpers, and splitting them leaves those to be shared some other way.
