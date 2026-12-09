# A vendor whose agent reports no cost is priced from Sofa's own table

Claude Code's `result` carries a Run's turns, duration, tokens per model and cost (ADR 0095). Codex's `--json` output carries only tokens: `turn.completed` adds up input, cached input, cache written, output and reasoning tokens, with no cost, duration, turn count or model (`docs/research/other-vendors-agents.md`, 1.2).

So Execution fills in what a vendor's agent leaves out, keeping ADR 0095's figures the same for every Run:

- **Duration**: from the agent's start to the end of its output, timed by Execution.
- **Turns**: the steps its agent took, each item Codex completed other than its reasoning, its to-do list and its errors. `codex exec` runs one turn and prints `turn.completed` once, as it shuts down (Codex 0.175.0's `event_processor_with_jsonl_output.rs`), so counting those would give every Run one turn.
- **Model**: the one Execution started it with (ADR 0097).
- **Tokens**: from that `turn.completed`, which carries the thread's total. Its `input_tokens` holds the cached and the cache-written input, and its `output_tokens` the reasoning, as OpenAI's own responses do, so Sofa keeps the input less the cached and the written as Input, the cached as Cache read, the written as Cache written and the output as Output. A Run whose turn failed has no `turn.completed` and keeps no figures, as a Claude Code Run with no `result`.
- **Cost**: the tokens of each kind times a price per million tokens for that model, from a **price table** in Execution's configuration (`Prices:OpenAI:<model>:Input`, `CacheRead`, `CacheWritten` and `Output`, in dollars), one row per vendor's model and kind of token. A model missing from the table keeps its tokens and no cost, and the Run says so; Usage counts it as a Run without a price.

The table was filled on 9 December 2026 from OpenAI's Standard prices (`https://developers.openai.com/api/docs/pricing`, where `platform.openai.com/docs/pricing` leads) for the models of the default mapping, `gpt-6.2-astra`, and `gpt-6-luna`, the only one a ChatGPT Free plan runs in Codex:

| Model | Input | Cached input | Cache written | Output |
|---|---|---|---|---|
| `gpt-6.1-terra` | $1.00 | $0.05 | $1.25 | $5.00 |
| `gpt-6.1-sol` | $2.00 | $0.10 | $2.50 | $10.00 |
| `gpt-6-astra` | $10.00 | $1.00 | $12.50 | $50.00 |
| `gpt-6.2-astra` | $8.00 | $0.40 | $10.00 | $40.00 |
| `gpt-6-luna` | $0.10 | $0.01 | $0.125 | $0.50 |

OpenAI prices a request of more than 272K input tokens higher, and a cache write kept 12 hours at twice one kept 30 minutes. Codex reports only the thread's total, not each request's, nor how long a write is kept, so Sofa prices every token at the short-context price and a cache write at the 30-minute one. The page lists no price for reasoning, which is billed as output.

The cost is an estimate like Claude Code's, shown "≈ $X" on an API key and "≈ $X at API prices" on a subscription, and counts toward a Runner's budget (ADR 0096). Prices are read from the vendor's own price list and changed in configuration when it changes; the table isn't edited in the web client.

## Considered Options

- **Tokens alone for such vendors**: nothing to keep up, but no cost on their Runs, a budget that can't count them, and a Usage page adding dollars for one vendor and tokens for another.
- **The vendor's usage or billing API**: exact, but an organisation's admin key that no Runner holds, daily figures that can't be matched to Runs, and nothing for a subscription.
- **A table edited by Admins in the web client**: no deploy to change a price, but a screen and permissions for something that changes a few times a year.

## Consequences

- When a vendor changes its prices, figures are estimated at the old price until the configuration changes; past Runs keep the cost they were given.
- A Run whose requests went past 272K input tokens is estimated low, at the short-context price.
- A vendor whose agent reports its own cost, as Claude Code does, is never priced from the table.
