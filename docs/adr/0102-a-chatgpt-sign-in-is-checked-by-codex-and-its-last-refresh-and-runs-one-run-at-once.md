# A ChatGPT sign-in is checked by Codex and its last refresh, and its Runner runs one Run at once

An OpenAI subscription Runner signs in as Claude Code's does (ADR 0033): `sofa runner login` starts a throwaway container of Codex's Worker image on the Runner's volume, mounted as `CODEX_HOME`, outside the Worker network, running `codex login --device-auth` attached to the terminal. Codex shows a link and a one-time code, which the User enters at OpenAI. A ChatGPT account allows a device code only once it is turned on in its security settings, or by its workspace's admin, so the command says so before it starts and again when Codex's sign-in fails. The volume is mounted as `CODEX_HOME` in each of its Runs too, so Codex refreshes the sign-in there and writes it back (ADR 0099).

Codex has no machine-readable status. `codex login status` says `Logged in using ChatGPT`, and nothing of when the sign-in ends: Codex refreshes its tokens itself, before a Run when `last_refresh` in `auth.json` is older than about eight days, and OpenAI documents no lifetime for the refresh token. So the check, run by `sofa runner status` in a fresh container and by every subscription Run's container before its go-ahead (ADR 0037), is a few shell lines that print one line, `{"chatGpt":…,"lastRefresh":"…"}`: whether `codex login status` says ChatGPT, and the `last_refresh` timestamp, taken from `auth.json` with `sed` and nothing else of the file. Execution and the command read only that line. Sofa reckons the sign-in ends **30 days** after its last refresh, a guess Sofa makes and OpenAI doesn't, so milestone 1's warning, three days before a sign-in ends, covers an OpenAI sign-in too: a Runner left without a Run for nearly a month warns its User to run something or sign in again.

Codex rotates the refresh token as it refreshes, and a refresh token used twice signs the sign-in out ("do not share the same file across concurrent jobs"). So an OpenAI subscription Runner runs **one Run at once, fixed**: it is made with that limit, a different one is refused, and its limit can't be changed. Claude Code's subscription keeps its own limit.

The relay lets a Run on a ChatGPT plan through to `chatgpt.com`, where Codex's ChatGPT backend is, and `auth.openai.com`, where it refreshes, from that Run's address only, as it lets Implement through to the package registries (ADR 0055). A Run on an API key reaches neither.

This amends ADR 0033 for OpenAI: a command of Sofa's reads one field of the volume's `auth.json`, its timestamp, inside the container, and passes nothing else on.

## Considered Options

- **Reading `auth.json` whole, or the access token's expiry**: the access token's `exp` is an hour or so away and says nothing of the sign-in, and reading the file whole would bring its tokens out of the container.
- **No end at all for an OpenAI sign-in**: nothing guessed, but no warning ever, and a sign-in that lapsed unused shows only as a Run failing.
- **Runs at once left to the User, warning above one**: one more choice, and a second Run that signs the Runner out is the one thing to avoid.
- **Allowing `chatgpt.com` and `auth.openai.com` to every Worker**: simpler, but a Run on an API key, or on Claude Code, would reach OpenAI's ChatGPT backend for nothing.

## Consequences

- The warning's 30 days may be wrong either way; a sign-in OpenAI ends sooner still says *signed in*, as `codex login status` only reads the file, and its next Run fails rather than being refused as *sign in again*.
- Codex's configuration, which each Run writes into `CODEX_HOME`, stays on the volume between Runs: it holds no secret, the Run token reaching Codex by `bearer_token_env_var`.
- The volume's `auth.json` is readable to the Run's commands, an accepted risk of its User's own Runner (ADR 0099); Codex's rules only forbid reading it.
