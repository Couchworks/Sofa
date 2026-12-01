# A handler's writes and its messages commit together

ADR 0012 asks each service to publish through an outbox so a crash loses nothing, but Wolverine's durable outbox was never tied to EF Core's transaction: handlers called `SaveChangesAsync` themselves, some several times, and their cascaded messages reached the outbox in another transaction, while endpoints saved and then called `PublishAsync`. A crash between the two kept the change and lost its message.

Every service now uses Wolverine's EF Core integration, set once in `AddSofaMessaging`: `UseEntityFrameworkCoreTransactions()` and `AutoApplyTransactions()`. A handler returns its messages and doesn't save; Wolverine saves its DbContext and stores its messages in one transaction once `Handle` returns. An endpoint that changes state and sends messages goes through `IDbContextOutbox<TDb>` and `SaveChangesAndFlushMessagesAsync()`. Neither a `…Handler` nor an `…Endpoints` type calls `SaveChangesAsync` or `IMessageBus.PublishAsync` or `SendAsync` itself, which a test checks; `InvokeAsync`, a request and its reply, stays allowed.

Wolverine's transaction runs in its lightweight mode: it begins when the first message is stored, after `Handle` returns, and Wolverine then saves the DbContext and commits, so a handler waiting on GitHub holds no transaction or Postgres connection. A handler whose raw SQL must commit with its save, such as Flow's taking a Work Item's number when it opens one, is marked `[RequiresEagerTransaction]` and runs inside the transaction from its start. A write lost to another message's, a concurrency conflict or a unique violation, is retried by the same setup, and the retry reads what won; handlers no longer catch it at their own save.

A handler that saved several times becomes one unit of work, unless something outside Sofa must see a save first, such as a GitHub call that must not be repeated: such a handler is split into two messages, the second sent by the first. Execution's `RunChanges` keeps its scope and retries but commits through the outbox the same way.

## Considered Options

- **An explicit transaction around each save**, enlisting the outbox by hand: no change to how handlers look, but every handler and endpoint would have to remember it, which is how the gap arose.
- **Wolverine's eager mode everywhere**, a transaction from the start of each handler: raw SQL would always commit with the save, but every handler calling GitHub would hold a Postgres connection while it waits, and Sofa already runs short of connections in its tests.
- **Keeping the republish-on-start services as the remedy**: they repair what a crash lost for bindings, sign-ins and Agent registrations only.

## Consequences

- The republish-on-start services stay, as they also repair state from before this change.
- A handler's exception now rolls back its writes and its messages together, so a retry starts clean.
