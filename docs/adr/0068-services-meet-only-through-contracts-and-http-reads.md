# Services meet only through Contracts, and HTTP between them reads

This sharpens ADR 0012 into rules a test holds.

- **References.** A service's project references only `Sofa.Contracts`, `Sofa.ServiceDefaults` and the shared libraries for outside systems ADR 0074 names, never another service. Only `Sofa.AppHost` and the test projects reference services.
- **Data.** A service reads and writes only its own schema, through its own DbContext; raw SQL names the schema through the DbContext, never as a literal.
- **Changes.** A service changes another's state by a command or by publishing an event (ADR 0013, 0023, 0026), never over HTTP.
- **Reads.** HTTP between services is for reading another's current state when it's needed at that moment; a read answers without writing or publishing.
- **Allowed writes.** A write over HTTP between services is allowed only where an ADR says why a message can't serve, and each is listed with its ADR in one allow-list (`tests/Sofa.ArchitectureTests/HttpWritesBetweenServices.cs`), which a test checks against every `MapPost`, `MapPut`, `MapPatch` and `MapDelete` of a service the gateways call. Today's: tokens (ADR 0025, 0027), the code trade for a GitHub sign-in (ADR 0029), API keys (ADR 0032), a Runner's sign-in from the CLI (ADR 0033), Contributions (ADR 0040) and Repository tokens (ADR 0044).

The App Gateway's writes to Identity over HTTP (adding Users, Team users and GitHub links) become commands, as the App Gateway's writes to Flow already are, and Code's read of a Work Item's pull requests no longer saves or publishes: refreshing them from GitHub is a handler's.

ADR 0012's table still names a claim protocol behind the Agent Gateway; ADR 0037 replaced it, Execution starting the containers it hosts, and the Agent Gateway owns only the MCP server agents use.

## Considered Options

- **Blessing today's writes in one ADR**: no change to the code, but the rule would then say only that whatever exists is allowed.
- **No rule for the gateways**: they could write anywhere over HTTP, but every other service would then need to treat its HTTP endpoints as commands, without the outbox and retries messages have.

## Consequences

- An internal endpoint that writes needs an ADR before it needs code.
- Services still don't authenticate one another (Known gap "Open endpoints on the box"); this rule limits what an open endpoint can do, not who calls it.
