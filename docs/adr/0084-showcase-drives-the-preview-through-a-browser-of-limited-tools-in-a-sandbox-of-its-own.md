# Showcase drives the Preview through a browser of limited tools, in a Sandbox of its own

ADR 0050 left Showcase to screenshot Previews through a Sandbox of its own. Showcase is a Phase run on the root Work Item only, once its work is on its Integration branch, with one Agent, the Showcaser (Sonnet), Solo. Its Sandbox, Showcase's:

- clones the Integration branch read-only, with a token that only reads, so the Run can read the spec, the plan and the diff;
- reaches, through the egress relay (ADR 0045), what every Run reaches and the Preview's host, which Flow names on the Run it starts and the relay allows for that Run's address only, as ADR 0055 does for package registries;
- gives the agent Playwright's MCP server, at a fixed version in the Worker image, allowing only its tools to navigate, click, type, press a key, wait, read the page and take a screenshot, which it saves into `/work` for `finish` to attach (ADR 0040). The tools that run code in the page or on the box are not allowed, and neither are `node`, `npm` nor `playwright` itself.

The Showcaser hands `finish` its guide: a summary of what changed, and a check per acceptance criterion of the spec, each with the criterion, where to look in the Preview (its address and the steps) and its screenshot. A Work Item without a spec, on the Small Track, has checks the Showcaser draws from the plan. Execution refuses a `finish` with no check, or with a check that lacks its screenshot or its steps, so the Run puts it right in its next turn, as ADR 0063 does for a triage. Showcase ends **showcased**.

## Considered Options

- **`playwright screenshot <url>` only**, as Implement has it: no new tool in the image, but it can't click, so a criterion such as "the switch turns the page dark" can't be shown.
- **`node` running Playwright scripts the agent writes**: it reaches any state of the page, but it runs code the agent writes, which can read the Run's credentials, as ADR 0050 accepted for Implement only.
- **Screenshots taken by Sofa from a list of addresses and steps the Run names**: no browser in the Run, but the agent couldn't see what it shot, nor recover when a step didn't do what it expected.

## Consequences

- The Worker image gains Playwright's MCP server. It drives a Chromium of its own Playwright's build, not the headless shell `playwright screenshot` uses, so the image grows by about 400 MB (checked when milestone 4a's Showcase was built, with `@playwright/mcp` 0.0.86).
- A Preview that needs a sign-in can't be shown, and a Preview's own scripts run in the browser as on any visitor's.
- A Project may adjust Showcase's Sandbox like any other, but not to allow the code-running tools.
