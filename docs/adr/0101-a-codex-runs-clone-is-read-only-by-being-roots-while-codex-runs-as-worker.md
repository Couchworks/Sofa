# A Codex Run's clone is read-only by being root's while Codex runs as `worker`

ADR 0098 keeps a Codex Run's clone read-only where its Sandbox pushes nothing. The clone is made inside the Run's container, after Execution's go-ahead (ADR 0037), so there is nothing to mount read-only from outside: Docker mounts a path read-only only when the container starts, and a clone made on the box first would put the Repository token and the clone outside the container that holds them now.

So a Codex Run's container starts as root. Its script writes Codex's configuration and rules under `CODEX_HOME`, git's configuration in `/etc/gitconfig`, and clones as root. Then, by the Sandbox:

- **where nothing is pushed**, the clone stays root's and others may only read it (`chmod -R a+rX,go-w`);
- **in Implement and Integrate**, the clone is handed to `worker` (`chown -R worker`).

Then it drops to `worker` for good with `setpriv --reuid=worker --regid=worker --init-groups --no-new-privs` and starts `codex exec`. Codex and every command it runs are `worker`: they can't write a root-owned clone, can't change `/etc/gitconfig` to point git at another credential helper or remote, and can't gain root again. Git's configuration is in `/etc/gitconfig` and not `worker`'s home because `worker` may replace any file in its own home, whatever its owner. Codex's own files under `CODEX_HOME` are `worker`'s, as Codex writes its own state there.

Claude Code's Runs keep starting as `worker`, their rules refusing writes where nothing is pushed (ADR 0046).

## Considered Options

- **Cloning on the box and mounting the clone read-only**: a literal read-only mount, but Execution would clone with the Repository token outside the Worker and keep a clone per Run on the box.
- **A read-only bind mount made inside the container**: needs `CAP_SYS_ADMIN` in every Worker, which ADR 0046 refused.
- **Starting as `worker` and `chmod -R a-w` on the clone**: `worker` owns the clone and can make it writable again.

## Consequences

- A Codex Worker image needs `setpriv` (util-linux) and a `worker` user; the stub Worker's image has both, so the integration suite shows a read-only Sandbox's clone refusing a write as `worker`.
- A Codex Run in a Sandbox that pushes nothing can't make a scratch file in its clone; it writes elsewhere, such as `/tmp`.
- The container starts as root for its setup only; a script change that runs anything of the Run's before `setpriv` would run it as root.
