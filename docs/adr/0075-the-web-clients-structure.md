# The web client's structure: query modules, forms and folders

- **Query modules.** Each resource has a `queries.ts` in its feature folder (`projects/queries.ts`, `workItems/queries.ts`) owning its hooks over the generated client (ADR 0022) and its invalidation, as named predicates over the API's paths. Mutations and live updates (ADR 0053) both invalidate through those predicates, so a change is read again one way. Only `queries.ts` files, `live/` and `auth/` import `@/api/client`.
- **Forms** use React Hook Form with the shared `Field`.
- **Decisions** that don't render, such as working out a Work Item's wait or a Phase's rounds, live in `.ts` modules beside the components, unit-tested.
- **Folders.** Features (`projects`, `workItems`, `inbox`, `runners`, `team`, `admin`) import `components`, `lib`, `api` and another feature's public modules (`queries.ts`, `words.ts` and exported components), never its internals. `components/` holds presentational parts only; the app shell is in `shell/`. `components/ui` is only added to by the shadcn CLI, never edited. Paths are built and parsed in `lib/paths.ts`.
- **TypeScript** is `strict`.

dependency-cruiser checks the folder and import rules (ADR 0067).

## Considered Options

- **Queries written in each page**, as most were: less to name, but three ways of refreshing after a mutation grew from it.
- **eslint with eslint-plugin-boundaries**: the usual tool, but a second linter beside oxlint.

## Consequences

- A router library and TanStack Table, which a router-less client and a hand-written table still lack, come with milestone 3d's UI pass.
