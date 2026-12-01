# How tests are laid out

- **Unit tests** sit at `tests/Sofa.UnitTests/<Service>/<Feature>/<Type>Tests.cs`, mirroring `src`, with the namespace of their folder. A class tests one production type; one named for a behaviour, such as `SplitFlowTests`, still exercises one type. Fakes shared by several classes live once in `tests/Sofa.UnitTests/Fakes/`: one answering `HttpMessageHandler`, and `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing` for time.
- **Integration tests** wait through one shared `EventuallyAsync`, never a fixed `Task.Delay`, and read Postgres directly only through one `SofaDatabase` helper, for state no endpoint shows. They share the one `SofaApp` host; `PostgresVolumeTests` builds its own, as it tests the volume the host starts on.
- **Web tests** render through `renderWithQueries` and answer through `fakeGateway`.

ArchUnitNET checks the mirroring, that no integration test outside the helpers uses `Task.Delay` or `NpgsqlConnection`, and that no unit test class defines its own `HttpMessageHandler` or `TimeProvider`.

## Considered Options

- **A mocking library**: fakes for free, but tests that know which calls a module makes, which is what the interface is there to hide.
