# A vendor whose agent reports no cost is priced from Sofa's own table

Claude Code's `result` carries a Run's turns, duration, tokens per model and cost (ADR 0095). Codex's `--json` output carries only tokens: `turn.completed` adds up input, cached input, cache written, output and reasoning tokens, with no cost, duration, turn count or model (`docs/research/other-vendors-agents.md`, 1.2).

So Execution fills in what a vendor's agent leaves out, keeping ADR 0095's figures the same for every Run:

- **Duration**: from the agent's start to the end of its output, timed by Execution.
- **Turns**: the `turn.completed` events counted.
- **Model**: the one Execution started it with (ADR 0097).
- **Cost**: the tokens of each kind times a price per million tokens for that model, from a **price table** in Execution's configuration, one row per vendor's model and kind of token. A model missing from the table keeps its tokens and no cost, and the Run says so.

The cost is an estimate like Claude Code's, shown "≈ $X" on an API key and "≈ $X at API prices" on a subscription, and counts toward a Runner's budget (ADR 0096). Prices are read from the vendor's own price list and changed in configuration when it changes; the table isn't edited in the web client.

## Considered Options

- **Tokens alone for such vendors**: nothing to keep up, but no cost on their Runs, a budget that can't count them, and a Usage page adding dollars for one vendor and tokens for another.
- **The vendor's usage or billing API**: exact, but an organisation's admin key that no Runner holds, daily figures that can't be matched to Runs, and nothing for a subscription.
- **A table edited by Admins in the web client**: no deploy to change a price, but a screen and permissions for something that changes a few times a year.

## Consequences

- When a vendor changes its prices, figures are estimated at the old price until the configuration changes; past Runs keep the cost they were given.
- A vendor whose agent reports its own cost, as Claude Code does, is never priced from the table.
