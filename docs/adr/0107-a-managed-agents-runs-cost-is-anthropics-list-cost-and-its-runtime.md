# A Managed Agents Run's cost is Anthropic's list cost and its runtime

A Run's figures come from its agent (ADR 0095), or from Sofa's price table where the agent reports no cost (ADR 0100). A Managed Agents session is billed at the model's standard token prices plus **$0.08 per session-hour** while it is `running`, metered to the millisecond (`docs/research/managed-agents.md`, B), and its `usage` carries input, output, cache-read and cache-written tokens, `active_seconds` and `list_cost`.

So before deleting a Run's session, Execution reads its `usage` and keeps on the Run:

- **Tokens** of each kind, under the model it started with (ADR 0097).
- **Duration**: `active_seconds`, the runtime Anthropic bills, shown beside the tokens on the Run's page and in Usage.
- **Turns**: the model requests the session made (`span.model_request_end`).
- **Cost**: `list_cost` plus `active_seconds` at $0.08 an hour (`Prices:Anthropic:ManagedAgentsSessionHour` in Execution's configuration), shown "≈ $X" and counted toward the Runner's budget (ADR 0096). Whether `list_cost` already holds the runtime isn't documented; the first slice checks it against a real session and the Console, and if it does, Sofa takes `list_cost` alone.

No session is given a `budget.max_list_cost`, as a Runner's budget only warns (ADR 0096).

## Considered Options

- **Sofa's price table for Anthropic's models too**: one way of pricing for two vendors, but a table to keep for a vendor that reports its own price.
- **Tokens alone, runtime left out**: simpler, but each Run's cost low by its runtime, which a long Implement makes noticeable.
- **A cap per session from the Runner's budget**: spending held back, which ADR 0096 chose not to do.

## Consequences

- A session deleted before its usage is read, or gone, leaves its Run with no figures, as a Claude Code Run with no `result`.
- The runtime's price is configuration, changed when Anthropic's changes.
