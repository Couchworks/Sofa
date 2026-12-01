# Code is kept simple and says each thing once

**Don't repeat yourself.** Each piece of knowledge, such as a rule, a format, a name or a setup, has one home. Within a service, the web client or a test project nothing is copied; across services, what must agree lives in `Sofa.Contracts` or a shared library (ADR 0071, 0074), and what merely looks alike stays apart, as each service's narrow client of another does. Code that differs in words but decides the same thing is repetition too, which review catches.

jscpd, pinned as a development dependency, runs in the Conventions job (ADR 0077) over `src/`, `tests/` and `web/src`, skipping migrations and generated files. A clone of 50 tokens or more within one project fails the job; a clone across projects is reported, not failed, as it may be deliberate.

**Keep it simple.** The simplest code that does the job, with no layer, option or abstraction until something needs it. What a check can hold of it:

- An `interface` in `src/` has at least two implementations across `src/` and `tests/`, such as an adapter and a fake: an interface with one is a seam nothing varies across, and is inlined. ArchUnitNET checks it.
- Files stay small (ADR 0079).

Both lines are in `AGENTS.md`'s conventions, beside "no comments", so every agent writing Sofa reads them.

## Considered Options

- **DRY as identical code everywhere**, a clone across services failing too: one rule, but it would push services' narrow clients and look-alike entities into shared types, coupling services that change for different reasons.
- **No clone check**, review only: nothing to configure, but copies are what review misses most easily, as the 70 found before milestone 3c show.

## Consequences

- An interface written for a fake that doesn't exist yet waits for that fake.
