# Decisions live in pure types; handlers and endpoints load, call and save

A service's decisions, such as what a Work Item does next, whether a push is allowed or what a Report says, live in pure types: a `…Rules` static class, or an entity's own methods, as Flow's `WorkItem` and Execution's `Run` already have. A pure type depends on no EF Core, Wolverine, `HttpClient`, `IMessageBus`, `ILogger` or `TimeProvider`, and has no `async` method; the time it needs is a parameter. A test checks this for every `…Rules` type and every type in a service's `Data/` entities.

Handlers and endpoints load what a decision needs, call the pure type, and save or answer with what it returns. That they hold no branching of their own is kept by review rather than a test; milestone 3c moves the decisions out of those the audit names (`docs/research/architecture-audit.md`), such as Code's `RepositoryTokenEndpoints` and Notices' `InboxHandler`.

Unit tests test the pure types; handlers and endpoints are covered by the integration suite.

## Considered Options

- **Decisions only in `…Rules`**, entities as plain data: one place to look, but Flow's `WorkItem` and Execution's `Run` are among Sofa's deepest modules, and taking their methods out would leave callers holding their invariants.
- **A complexity ceiling on handlers and endpoints** by an analyzer: a number a test could hold, but one that flags long, plain orchestration and misses short, branching decisions.
