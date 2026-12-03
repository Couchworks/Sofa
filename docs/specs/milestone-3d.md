# Milestone 3d: UI pass

**Status:** agreed. Vocabulary follows `CONTEXT.md`; decisions are in `docs/adr/`. Builds on milestone 3c; the evidence is `docs/research/ui-audit.md` and its screenshots.

## Goal

The web client grew a page per milestone, each a column of Cards under a row of links, and it shows its age with real data: every click loads the whole app again, the Inbox is 11,200 pixels tall with four items, a Work Item at its Gate shows its plan twice, a Project's work and all its settings share one scroll, and there is no way to see Work Items across Projects, a Run on its own, what the Runners are doing or the Workspace's Users. There is no dark mode, and loading, empty and error states differ per page.

This milestone gives the web client a router, an app shell and the screens a User needs before milestone 4 adds Validation's: Work Items across Projects, a Work Item's page in tabs with its Runs at addresses of their own, an Inbox to scan, a Home that shows work, Project settings, Runners and an Admin area of their own, in light and dark, at phone width, and to WCAG 2.2 AA. Nothing changes in how work flows; two read endpoints are added for the new lists.

## Decisions

| ADR | Decision |
|---|---|
| 0080 | TanStack Router, routes in code; its route tree holds the paths, and a list's filters live in its search parameters |
| 0081 | A Work Item's address is `/work-items/<key>`, a Run's `/runs/<id>`; old addresses redirect for good |
| 0082 | Screenshots of every route in light, dark and at 390 px, from a fake API in CI, with axe on each |

ADR 0075 stands: a `queries.ts` per resource, React Hook Form with `Field`, decisions in tested `.ts` modules, feature folders, `strict`. The Conventions job's rules on comments, one component per `.tsx` and file sizes apply to everything added.

## Addresses

| Address | Page |
|---|---|
| `/` | Home |
| `/inbox`, `/inbox/<item id>` | the Inbox, with an item open |
| `/work-items`, `/work-items/<key>[/<tab>]` | Work Items across Projects; a Work Item and its tab |
| `/runs`, `/runs/<id>` | Runs across the Workspace; a Run |
| `/projects`, `/projects/<key>` | Projects; a Project's Work Items |
| `/projects/<key>/settings[/phases/<Phase>]` | a Project's settings; a Phase |
| `/runners` | Runners |
| `/admin`, `/admin/github`, `/admin/users`, `/admin/teams` | the Admins' pages |
| `/projects/<key>/work-items/<key>`, `/projects/<key>/phases/<Phase>` | redirect to their new address |

An unknown address shows a not-found page, as does a Project, Work Item or Run the Workspace doesn't have.

## What it builds

### 0. Mockups

Throwaway HTML mockups with the `prototype` skill, never merged: the shell with its sidebar, Home, the Work Items table, a Work Item's page with its tabs, the Inbox's list and open item, a Run's page, and a Project's settings with an Agent's edit sheet, filled with the shapes of WEB-7, WEB-11 and WEB-5 from the test installation, in light and dark and at 390 px. Their screenshots go in the pull request of slice 1, and the slices build to them.

**Shown when:** the User approves the mockups. *Done*: approved on 3 December 2026, a Work Item's page in tabs and the Inbox as a list grouped by kind with the chosen item beside it (variant A of each, over a single page with a section rail, an activity timeline, rows opening in place and one item at a time), every other screen as drawn. The mockups, their captured data and the verdict are on the branch `chore/prototype-milestone-3d-ui`, never merged; `npm run prototype` in `web/` serves them.

### 1. The shell and the router

- TanStack Router with routes in code (ADR 0080), in `shell/routes.tsx`; every existing page moves in as it is, at its new address, and the old addresses redirect (ADR 0081). `lib/paths.ts` keeps only what is built outside a route; `lib/navigation.ts`'s full page loads go. dependency-cruiser's rules take in the route tree. Intake's Reports link to `/work-items/<key>` (`SofaAddress`), in a commit of its own.
- The shell, from shadcn's `Sidebar`: Home, Inbox with its count, Work Items, Runs, Projects, Runners, and Admin for Admins; at its foot the User menu (name, GitHub login, theme, **Sign out**) and the *Live* state. A header with breadcrumbs (Projects › WEB › WEB-7 › Plan) and the page's actions; content up to about 1200 px wide; the sidebar a sheet on phones.
- The theme: Light, Dark or System in the User menu, kept in `localStorage`, applied before first paint, through shadcn's existing `.dark` tokens.
- The tab title names the page and, while anything waits, the Inbox's count, such as `(4) WEB-7 · Sofa`, changing live.
- Shared page states in `components/`: a skeleton per kind of page, an empty state saying what would fill it and how, an error state with what Sofa could not do and **Try again**, and the not-found page. Every page uses them.
- Accessibility: focus moves to the page's heading after navigation and the new page is announced; actions confirm through a toast announced by `aria-live` (shadcn's Sonner); every action reachable and visibly focused by keyboard.
- The shadcn components the slices need, added by its CLI: sidebar, breadcrumb, tabs, table, sheet, dialog, dropdown menu, select, tooltip, skeleton, sonner.
- The screenshots script (ADR 0082) in `web/screenshots/` with its fixtures from the test installation, run in CI on every pull request, its images kept as an artifact; axe on every route, in the script and in each page's web test.

**Shown when:** every route's screenshots in light, dark and at 390 px are in the pull request; web tests show the redirects of both old addresses, the not-found page for an unknown address and a missing Work Item, the theme's choice surviving a reload, the tab title following the Inbox's count, and focus on the heading after navigating; axe passes on every route; and on the test installation, going from WEB's page to WEB-7 and on to WEB-8 loads no document after the first (no document request in Playwright's network log) and the *Live* state stays *Live* throughout.

### 2. Work Items

- `GET /api/workspaces/{workspaceId}/work-items` on the App Gateway, answered by Flow: every Work Item of the Workspace as a summary (key, title, Project, state, Phase, Track, what it waits for, its root, delegating User, Request, opened and done), filtered by `state`, `phase`, `project` and `delegatingUser`. A read only, with its regenerated client and integration tests.
- `/work-items`: a TanStack Table of them, sortable by key, state, Phase and when opened; filtered by state (default: not done), Phase, Project and delegating User, each kept in the address's search parameters; a child shown under its root, which folds; the rows keyboard-navigable, each linking to its Work Item.
- A Project's page (`/projects/<key>`) is that table filtered to the Project, with a link to its settings.
- Live: a `WorkItemChanged` reads the list again through `workItems/queries.ts`.

**Shown when:** the endpoint's integration tests pass with each filter; web tests show filtering, sorting and folding a root's children, a filter surviving a reload from the address, the empty state with and without filters, and the list changing on a live message; the screenshots show the list on desktop, phone and dark.

### 3. A Work Item and its Runs

- A Work Item's page: a header with its key, title, state, Phase, Track (changed from a menu), Request, root, delegating User and, when it waits, what for and its actions; below it tabs: **Overview** (where it is in the Flow, each Phase as a row with how it ended and its Runs as rows linking to their page), **Spec** and **Plan** (the Contribution in full, once, with a plan's children), **Children** (a split root), **Findings**, **Questions** and **Pull requests**, each tab only when it has something. A child shows its part and its root at the top of Overview.
- A Run's page (`/runs/<id>`): its Agent, Phase and step, state, Runner, why it waits or ended, attempt and retries, with **Retry** and **Stop** where they apply; tabs for its Contribution, its Brief and its Transcript, the Transcript following a running Run as it grows (read again every three seconds, as now, ADR 0053) and staying where the User scrolled to.
- `GET /api/workspaces/{workspaceId}/runs` takes `state` and answers summaries without the Brief; `/runs` lists them in a TanStack Table: what runs now, what waits for a Runner and why, and what ended lately, filtered by state, Project and Runner.
- Live: `RunChanged` and `WorkItemChanged` read each page again through their queries.

**Shown when:** web tests show each tab appearing only with its content, the plan rendered once, a Run's page from its address with its Transcript following a running Run, Retry and Stop where they apply, and the Runs list filtered by state; the endpoint's integration tests pass; the screenshots show WEB-11 at its Gate, WEB-7 and its Children, WEB-8, WEB-5's Findings and a Run's Transcript; on the test installation WEB-11's page is no taller than two screens on its Overview.

### 4. The Inbox and Home

- The Inbox as a list to scan: each item one row with its kind, Work Item and Project, and since when, grouped by kind and filterable by Project; choosing one opens it beside the list (`/inbox/<item id>`) with its actions, a plan or spec collapsed to its summary until opened. On a phone the item opens on its own page. Acting on an item moves to the next.
- Home: what waits for the User (the Inbox's first items), what runs now (from Runs), and the Work Items done or moved on lately, each linking on; the account, GitHub link and Admin cards leave Home for the User menu and `/admin`.

**Shown when:** web tests show the grouping and filter, opening an item from its address, moving to the next item after approving, the summary expanding to the full plan, and Home's three parts and their empty states; the screenshots show the Inbox with WEB-11's and WEB-6's Gates, on desktop and phone.

### 5. Settings, Runners and the Admins' pages

- A Project's settings (`/projects/<key>/settings`): Providers, Package hosts, the Flow with each Phase linking to its page, and its Agents as a table (name, role, model, registration) where choosing one opens its form in a sheet. A Phase's page keeps its form, under the breadcrumbs.
- Runners: each Runner a row with its kind, owner, sign-in, Runs at once and its Runs under way and waiting (from Runs); adding one behind **Add a Runner**, a dialog asking which kind.
- `/admin`, for Admins: the GitHub App and its Connections (`/admin/github`), the Workspace's Users with their GitHub login and Teams and **Add a User** (`/admin/users`), and Teams with adding and removing members (`/admin/teams`). Team leaves the main navigation.

**Shown when:** web tests show an Agent changed through its sheet, a Runner added through the dialog, a Runner's Runs, the Users list, and a non-Admin seeing no Admin entry and the not-found page at `/admin`; the screenshots show every settings and Admin page.

## Out of scope

Previews, Showcase, the Validation guide, Validation and Corrections (milestone 4), and a diff viewer, chosen with code review's screens; new live events, such as a Runner's sign-in or a Transcript pushed line by line (Known gaps *A sign-in warning without a push* and *A Transcript read again, not pushed*); server-side paging of Work Items and Runs; editing a Request, Blocks or Priority; a Project's deletion or a binding's removal (Known gap *Removing a binding*); desktop and mobile apps (ADR 0020); translation.

## Shown when

Every slice's pull request carries its screenshots in light, dark and at 390 px from the screenshots script, and web tests for each new behaviour; axe passes on every route; the Conventions job, `lint:deps`, `typecheck` and the web tests pass in CI; and on the test installation, going through Home, the Inbox, Work Items, WEB-7, WEB-8, a Run's Transcript, Runs, WEB's settings, Runners and `/admin` loads no document after the first, stays *Live*, and scores at least 95 for accessibility in Lighthouse on Home, Work Items and a Work Item. WEB-11 stays at its Gate: finishing it belongs to re-running milestone 3b's demo.
