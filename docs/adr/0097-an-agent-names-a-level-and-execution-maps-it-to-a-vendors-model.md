# An Agent names a Level, and Execution maps it to a vendor's model

An Agent named its vendor and a Claude model (`opus`, `sonnet`, `haiku` or a full `claude-…` name), and Sofa's default casts named those models. With a second vendor, a model's name means nothing to the other vendor's Agents, and a Project whose Users hold only another vendor's Runners would have to edit every Agent before a Run could start.

So an Agent names a **Level**, how demanding its work is: **Easy**, **Medium** or **Hard**. It may also pin a vendor. Execution keeps each Workspace's mapping from a Level to a model and a reasoning effort per vendor, filled with Sofa's defaults and changed by its Admins on Runners:

| Level | Anthropic | OpenAI |
|---|---|---|
| Easy | Haiku | `gpt-6.1-terra`, low effort |
| Medium | Sonnet | `gpt-6.1-sol`, medium effort |
| Hard | Opus | `gpt-6-astra`, high effort |

OpenAI's defaults are models OpenAI flags for API access (`docs/research/other-vendors-agents.md`, 1.11); a Workspace on a ChatGPT plan may raise them.

When a Run is queued, Flow sends its Level, its pinned vendor if any, and the Project's vendor order. A pinned Run spends a Runner of its vendor, or waits for one, as before (ADR 0009). An unpinned Run takes the first vendor in the Project's order for which the delegating User may spend a Runner at all, their own or their Team's, and waits there if that Runner is at its limit, rather than moving to another vendor as load changes. Execution then reads the mapping as it stands and keeps on the Run the vendor and the model it started with, which its page and Usage show. A change to the mapping touches only Runs started after it.

Sofa's own words name no vendor's models: `CONTEXT.md`, the web client, the default instructions and the Brief speak of Levels, and only a Runner's vendor, the mapping and a Run's page name a vendor or a model. A Conventions check fails on a model family's or vendor's name in `web/src` outside those components.

## Considered Options

- **A vendor and a model per Agent**, as before: exact, but every Agent changes when a vendor ships a model, and an Agent of one vendor is useless to a User holding another's Runners.
- **A Level alone**, the vendor taken from whichever Runner is free: no lock-in at all, but a Panel could never be made to mix vendors, and a Run would hop between vendors as their load changed.
- **An explicit model beside the Level**, for an Agent that needs one: exact where wanted, but it brings back the model names the mapping exists to keep in one place.
- **The mapping per Runner**: an API key and a subscription may reach different models, but every Runner would repeat the same table, and an Agent's Level would mean something else on each.

## Consequences

- Existing Agents move to Levels: Haiku to Easy, Sonnet to Medium, Opus to Hard, and an Agent naming a full model to the Level of its family. They become unpinned, as Anthropic was the only vendor anyone could choose.
- A Project's settings gain its vendor order, by default Anthropic and then the vendors added after it.
- A Runner whose vendor can't reach a mapped model, such as an API key without access to it, fails its Runs with the vendor's own error until an Admin changes the mapping.
