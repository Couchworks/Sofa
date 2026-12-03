# UI audit before milestone 3d

What the web client shows today, screen by screen, on the test installation (`sofa-postgres-data-couchworks`, served at `https://sofa.tnrd.net`) with the Work Items of earlier demos: WEB-1 to WEB-11, among them WEB-7's split into WEB-8 to WEB-10 and WEB-11 waiting at its Plan Gate, and DOTNET-1 to DOTNET-3. Taken on 3 December 2026 from `main` at `5907bb0`, signed in as the Workspace's Admin, by a Playwright script at 1440 × 900 (light and a dark preference) and 390 × 844. Screenshots are in `ui-audit/`, desktop ones scaled to 1000 px wide.

## Across every screen

- **Every link reloads the whole app.** There is no router: `App.tsx` switches on `routeOf(window.location)`, links are plain `<a href>` and `lib/navigation.ts` calls `window.location.assign`. Each click loads the bundle again, checks the session again, reconnects SignalR (the *Live* badge goes back to *Connecting…*) and reads the Workspace, the Inbox and the page's own data from nothing: about one second and 4 to 9 API calls a page, though TanStack Query already holds most of it. A click from WEB's page to WEB-7 took 1.06 s.
- **One narrow column.** Every page is `max-w-3xl` (768 px) under a row of five text links, on a 1440 px screen; Home alone is centred differently (`Centered`, 384 px wide). There is no sidebar, no breadcrumbs and no page header beyond an `h1`; where a User is (Project → Work Item → Run) is told only by a "Project WEB" link in a line of text.
- **Long pages instead of structure.** Everything a resource has is stacked as Cards on one page and nothing is collapsed, tabbed or paged: the Inbox is 11,200 px tall with four items (19,100 px on a phone), WEB-11's page 10,400 px (18,200 px on a phone), WEB's Project page 5,300 px, two thirds of it Agent forms.
- **No dark mode.** `index.css` has shadcn's `.dark` tokens but nothing sets the class, so a dark preference shows the light page (`work-item-web-7-split-root-dark.jpg`).
- **Loading, empty and error states differ per screen.** A `Loading…` badge in seven places and nothing in others, a red sentence for errors (`work-item-missing-desktop.jpg`, `project-missing-desktop.jpg`) with no way back but the navigation, and an unknown path (`/work-items`) silently shows Home (`unknown-path-desktop.jpg`). Nothing on screen is a skeleton; nothing is announced to a screen reader (no `aria-live` anywhere).
- **The tab title is always "Sofa"**, whatever the page or how many items wait.
- **Lists are hand-written** `<ul>`s and one `<table>`, with no sorting, filtering, paging or column choice. TanStack Table, settled in the roadmap, isn't used yet.
- **Only six shadcn components** are installed (alert, badge, button, card, input, label); selects are native, the Track's and the Phase page's included, and there are no tabs, dialogs, dropdown menus, tooltips, sheets or toasts. A mutation's success shows as nothing or as a line of text.
- **Phones** don't overflow sideways, but the navigation wraps, the Children table squeezes its title column to a word a line (`work-item-web-7-split-root-phone.jpg`) and the Agent forms of a Project run to 7,100 px.

## Screen by screen

### Home (`/`, `home-desktop.jpg`, `home-phone.jpg`)

The signed-in User's card (name, email, Workspace, GitHub login, **Sign out**), then, for an Admin, the GitHub App, its Connections and **Add a User**, then a "Sofa · Up · Development" card about the App Gateway. Nothing about work: no Work Items under way, nothing waiting, no Runs. It's the Admin area and the account page in one, and a non-Admin sees only their own card.

### Inbox (`/inbox`, `inbox-desktop.jpg`)

Four items, each a Card holding everything needed to act: WEB-11's and WEB-6's Gates show the whole plan in full (the plan alone is several screens), then **Approve** and **Send back**. Nothing is collapsed, so the second item starts thousands of pixels down; there's no list to scan first, no grouping by kind or Project, no filter, no count by kind.

### Projects (`/projects`, `projects-desktop.jpg`)

Two lines of text (key, name, "issues in … labelled sofa") and the New Project form always open below them for an Admin. Nothing says how many Work Items each Project has or how many wait.

### A Project (`/projects/WEB`, `project-web-desktop.jpg`, `project-dotnet-desktop.jpg`, `project-web-phone.jpg`)

One page holding the Project's work and all its settings: Work Items (a list of eleven, newest first, each with its state, Phase, Track and Request; no sort, filter or paging), Providers, Package hosts, the Flow (each Phase with its cast, Gate and Sandbox, linking to its page), then every Agent as an open form with role, model and instructions and its own **Save** (ten Agents on WEB). The work and the settings share one scroll; finding WEB-11 is easy at eleven Work Items and won't be at a hundred.

### A Phase (`/projects/WEB/phases/Plan`, `phase-plan-desktop.jpg`, `phase-review-desktop.jpg`, `phase-implement-desktop.jpg`)

A clean form: the cast as slots with **Remove …** buttons, round limits, Gate, Sandbox and instructions in a small textarea, one **Save**. The heading is "Plan Phase" over "Project WEB" as plain text; the way back is the browser's.

### A Work Item

- **At a Gate** (`work-item-web-11-gate-desktop.jpg`): the title and a line of facts, then "Waiting for a User" with the whole plan rendered in it, **Approve** and **Send back**; then the Track, then Phases, where Plan's Synthesis is rendered in full a second time; then Findings, Questions and the pull request. Two copies of the same plan make 10,400 px.
- **A split root** (`work-item-web-7-split-root-desktop.jpg`): its Children as a table (key, title, Phase, what it waits for, pull request); every child's title repeats "WEB-7:". The Phases card holds the plan's children in full again and then every Run of the Panel, Synthesis and two Discussion rounds as one-line cards, each opening in place (`work-item-web-7-run-opened-desktop.jpg`) into its state, Brief, Contribution and Transcript, which pushes the rest further down.
- **A child** (`work-item-web-8-child-desktop.jpg`), **a reviewed Full Track** (`work-item-web-5-full-review-desktop.jpg`), **a Small Track** (`work-item-dotnet-2-small-desktop.jpg`) and **one waiting for a User at Triage** (`work-item-web-1-awaits-desktop.jpg`) share that layout. Findings and Questions are good reading but sit below every Phase; on WEB-5 the Findings are 2,000 px below the top.
- A Run has no address of its own: it can't be linked to, from a Report, the Inbox or a teammate, and opening one re-reads it every time.
- The Track is a native select with a separate **Change the Track** button, greyed when done, still shown in full on a done Work Item.

### Runners (`/runners`, `runners-desktop.jpg`, `runners-phone.jpg`)

The User's subscription Runner as a Card (its sign-in end, the `sofa runner login` command, Runs at once), then three forms always open below it (a subscription, a personal API key and, for an Admin, the Team's API key). Nothing shows what a Runner is doing: its Runs under way, those waiting for it and why.

### Team (`/team`, `team-desktop.jpg`)

One Card per Team with its Users and **Remove**. The Users of the Workspace themselves are listed nowhere; adding one is on Home.

## Screens a User needs that don't exist

- **Work Items across Projects**: what's under way, waiting or done, filtered by state, Phase, Project, who delegated it. Today it's only per Project, in a list on its settings page.
- **A Run's own page**, with an address: its Brief, Contribution and Transcript, live while it runs.
- **Runs across the Workspace**: what runs now, what waits for a Runner and why, on which Runner.
- **Users of the Workspace**, for an Admin, beside the Team.
- **An Admin area** of its own (the GitHub App, Connections, Users, Teams), out of Home.
- **The account**: who is signed in, the GitHub link, sign out, from a menu rather than Home.
- **A not-found page** for an unknown path or a missing Project or Work Item.
- **A home that shows work**: what waits for the User, what runs, what finished lately.

## What works

- The vocabulary is consistent with `CONTEXT.md` throughout: Work Item, Phase, Gate, Track, Run, Contribution, Finding, Panel, Synthesis, Discussion.
- Live updates reach every page that shows Work Items, Runs and the Inbox (ADR 0053); the badge says when they don't.
- Markdown Contributions render well: headings, lists, code and tables.
- Findings show their Reviewer, place, settlement and reason clearly.
- Nothing overflows sideways at 390 px.
