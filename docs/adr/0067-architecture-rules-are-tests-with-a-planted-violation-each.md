# Architecture rules are tests, each with a planted violation

Sofa's architecture rules (ADRs 0068 to 0077) are checked in CI, not only written down: the .NET rules by ArchUnitNET tests in `tests/Sofa.ArchitectureTests`, which references every project under `src/`, and the web client's by dependency-cruiser (`npm run lint:deps`) beside oxlint. The rule on project references reads the csproj files themselves, so it doesn't depend on which assemblies happen to be loaded.

Each rule has a planted violation that proves it still bites: `tests/Sofa.ArchitectureTests.Planted` is a small assembly with one violation per .NET rule, and a test asserts that each rule, run over it, reports exactly its planted violation and nothing else; `web/test/planted/` holds a file per web rule that `lint:deps` must reject, checked the same way. A rule added later comes with its planted violation in the same commit.

There is no baseline of tolerated violations. Code breaking a rule is fixed when the rule lands; an exception a rule allows is named in the ADR behind it and in one allow-list the test reads, never in the code that breaks it.

## Considered Options

- **NetArchTest**: simpler, but less expressive and more slowly maintained than ArchUnitNET.
- **Reflection tests by hand**: no dependency, but every rule would rebuild what ArchUnitNET already does for dependencies and naming.
- **Roslyn analyzers**: violations shown in the editor, but a rule over the whole solution, such as which assembly uses a contract, isn't one file's analysis, and analyzers cost more to write.
- **eslint-plugin-boundaries in the web client**: the usual choice, but the web client lints with oxlint, which has no boundaries rule; dependency-cruiser runs on its own.
- **A baseline file**: rules could land before the code matches them, but a baseline makes a rule optional in practice, and it grows.
- **Showing a planted violation once**, on a throwaway branch: less to keep, but nothing then notices a rule that silently stops matching anything, such as after a namespace moves.

## Consequences

- CI runs the architecture tests with every other test project; the web job gains `lint:deps`.
- Renaming a namespace or folder a rule names fails the planted test until the rule follows it.
