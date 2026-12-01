# Conventions are checked in CI

A Conventions job in CI checks, on every pull request:

- that `src/`, `tests/` and `web/src` carry no comments, reading C# and TypeScript as syntax rather than text, so a `//` in a URL isn't one; generated files (migrations, `schema.d.ts`, `components/ui`) are skipped;
- that every commit is a Conventional Commit of one of the eight types in `AGENTS.md`, with no AI attribution line;
- that the branch is named `<type>/<short-kebab-description>`.

A commit hook on a User's own machine may refuse the same earlier, but no longer is the only check: a clone without it, such as an agent's container, would pass anything.

## Considered Options

- **A hook in the repository** (Husky or a hooks path): caught before the commit, but skipped by anyone who doesn't install it, and by `--no-verify`.
- **A grep for comments**: simple, but wrong on strings and URLs.
