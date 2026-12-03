# The web client's screenshots come from a fake API in CI

A committed Playwright script, `web/screenshots/`, builds the web client and serves it against a fake API answering from fixtures, and takes every route in light, in dark and at 390 pixels wide. The fixtures are the shapes of real Work Items of the test installation (a split root and its children, a Work Item at its Plan Gate, a reviewed Full Track, a Small Track, one waiting for a User), with their text kept, and the web tests read the same fixtures. CI runs it on every pull request and keeps the images as an artifact; a pull request changing a screen embeds its before and after. The script also runs axe on each route and fails on a WCAG 2.2 AA violation, and tabs through each page to check focus is visible and reaches every action.

The images are evidence for review, not a test that fails on a changed pixel.

## Considered Options

- **Screenshots by hand from a running Sofa**: real, but not repeatable, and each needs Sofa running on an installation with the right Work Items.
- **Visual regression tests comparing pixels**: they catch an unmeant change, but fail on every meant one too, and the UI is changing throughout milestone 3d.
- **Storybook**: each component on its own, but the questions here are about whole pages and how they hang together.

## Consequences

- A change to the API's shape needs its fixtures changed with it, which the generated types (ADR 0022) point out.
- A slice is still looked at by hand on the test installation before it merges, as fixtures can't show what live updates and real timing do.
