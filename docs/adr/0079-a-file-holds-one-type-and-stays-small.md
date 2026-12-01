# A file holds one type and stays small

**One type per file.** Every top-level `class`, `record`, `struct`, `interface` and `enum` in C# has a file of its own, named after it, Contracts' messages included. Nested types stay with the type they belong to, such as a closed set of outcome records or a test's private fake. In the web client a `.tsx` file holds one React component, exported or not; `.ts` modules of functions and types, such as `words.ts` or `queries.ts`, are not limited.

**Sizes.** The Conventions job (ADR 0077) counts the non-blank lines of every hand-written file, tests included, and the files of a `partial` type together:

- over 250: a notice in the job's summary;
- over 500: a warning on the pull request's diff;
- over 1000: the job fails.

A large file is split by what it holds, into modules of their own, not into `partial` files.

The Conventions job's checker reads C# with Roslyn for both rules, and oxlint's `react/no-multi-comp` checks components where oxlint has it, the checker otherwise.

## Considered Options

- **Several small types per file**, such as a command and its reply: fewer files, but a type in a 29-type file is easy to miss, and its file's name says nothing of it.
- **A hard limit at 500 lines**: simpler, but a test class of many cases can rightly pass it; the warning asks for a look, the error for a split.
