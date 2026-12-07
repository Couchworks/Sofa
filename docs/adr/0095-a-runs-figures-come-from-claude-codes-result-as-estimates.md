# A Run's figures come from Claude Code's result, as estimates

Claude Code's last line in `stream-json`, its `result`, carries `num_turns`, `duration_ms`, `total_cost_usd` and `modelUsage`: for each model its input, output, cache-read and cache-written tokens and its cost, subagents included. Execution, which already reads each line of a Run's output, reads that one and keeps its figures on the Run: the turns, the duration, the tokens per model and the cost. `RunEnded` carries them, with the number of screenshots in the Run's checks. A Run that ends with no `result`, stopped, crashed or cut off, keeps no figures and says so.

Anthropic's documentation calls `total_cost_usd` and `costUSD` "client-side estimates, not authoritative billing data", computed from a price table in Claude Code, and the subscription covers a subscription Runner's Runs whatever the figure. Sofa shows every cost as an estimate: "≈ $X" on an API key Runner, "≈ $X at API prices" on a subscription's. Whether Claude Code fills in the cost when signed in with a subscription isn't documented; 5b's first slice checked it: on Claude Code 2.1.332 a subscription Run's `result` has `total_cost_usd` and `modelUsage` with each model's `costUSD`, as an API key Run's does, and every subscription Run of the earlier demos ended "costing $X" in its Transcript.

## Considered Options

- **Anthropic's Admin Usage and Cost API**: exact figures, filterable by API key, but it needs an organisation's admin key, which no Runner holds and a Team plan or a lone Console account can't make, reports cost daily, and says nothing of subscriptions.
- **Claude Code's OpenTelemetry metrics**: the same estimates, per request, but a Worker would need a collector it can reach, which its Sandbox doesn't allow, and the figures would need matching to Runs.
- **Adding up each assistant message's `usage`**: finer, but its output tokens are a placeholder and a turn's messages repeat one id; the result already adds them up.

## Consequences

- The `result` comes after the Agent's `finish`, so a Run its Agent ends is announced in `RunEnded` once its output ends, at most the grace a container is given after its Run ends (30 seconds), and Flow goes on that much later; a Run Execution restarts under is announced then, with no figures.
- Runs before this keep no figures: their cost was written into the transcript as text only, and isn't read back.
- A subscription's remaining limit isn't counted: Claude Code's `rate_limit_event` is documented for the SDK only, and its `/usage` report needs a sign-in with the `user:profile` scope, which a Worker's `setup-token` sign-in lacks.
- Another vendor's Runner fills the same figures from what its own agent reports.
