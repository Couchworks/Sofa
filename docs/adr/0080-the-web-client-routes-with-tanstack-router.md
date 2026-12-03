# The web client routes with TanStack Router

The web client navigates with TanStack Router, its routes declared in code (no file-based routing, so no generated route tree to commit). The route tree is the one home of the client's paths: links and redirects go through its typed `Link` and `navigate`, a route's path parameters and search parameters are typed and validated there, and `lib/paths.ts`, which ADR 0075 made that home, keeps only the paths built outside a route, such as the sign-in return. A list's filters and sort live in its route's search parameters, so a filtered list is an address a User can share. A route's loader may fill TanStack Query's cache through its resource's `queries.ts` before the page renders, never by calling the API itself, so ADR 0075's rule that only `queries.ts`, `live/` and `auth/` reach the API client stands.

The app stays one page load: moving between pages keeps the session, the live connection (ADR 0053) and what TanStack Query already read.

## Considered Options

- **React Router 7, as a library**: the best known and the one agents write most fluently, but its search parameters are untyped strings, and filters in the address are what the new lists need most.
- **Wouter**: tiny, but no loaders and no typed parameters, so the hand-written parsing of `lib/paths.ts` would stay.
- **Keeping `routeOf` and full page loads**: nothing new, but every click loads the app again, reconnects SignalR and reads everything from nothing, about a second a page (`docs/research/ui-audit.md`).
- **TanStack Router's file-based routes**: less to write per route, but a generated file and a Vite plugin, and a folder layout that would cut across ADR 0075's feature folders.

## Consequences

- dependency-cruiser's rules (ADR 0075) gain the router's folder: the route tree lives in `shell/routes.tsx`, importing each feature's page components, and features import nothing of it but its typed hooks and `Link`.
- Web tests render a page through a memory history of the same route tree.
