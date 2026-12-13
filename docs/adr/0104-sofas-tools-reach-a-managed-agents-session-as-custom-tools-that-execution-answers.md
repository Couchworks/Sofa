# Sofa's tools reach a Managed Agents session as custom tools that Execution answers

A Run on a Worker reaches Sofa's tools, `finish`, `read_work_item`, the Knowledge tools and the rest, as the Agent Gateway's MCP server, with its Run token (ADRs 0025, 0039). A Managed Agents session reaches MCP servers only from Anthropic's side, over the internet, with credentials from a vault; the Agent Gateway isn't public, as only the App Gateway is (README).

So Sofa's tools reach a session as **custom tools**. The agent of each Sandbox (ADR 0103) declares them, with the names and input schemas the Agent Gateway lists. When the session emits `agent.custom_tool_use`, Execution, which reads the session's events (ADR 0106), calls the Agent Gateway's MCP server with the Run's token, as a Worker would, and sends the answer back as `user.custom_tool_result`. The Agent Gateway still checks the token and asks Execution whether the Run is running (ADR 0039), and decides nothing more than before (ADR 0072).

## Considered Options

- **The Agent Gateway as a remote MCP server**, published through a route of the App Gateway, with each Run's token as a `static_bearer` in a vault Sofa makes per Run: the same path as a Worker's, but the Agent Gateway on the internet, a vault per Run, and every installation using Managed Agents needing a public address.
- **Execution answering the tools itself**: no Agent Gateway in the path, but a second home for every tool's rules, against ADR 0078.

## Consequences

- The Run token never leaves the box, and no vault, public address or OAuth is needed for Managed Agents.
- Execution is an MCP client of the Agent Gateway for its Managed Agents Runs, and their calls take one more hop.
- Every tool call arrives as an event Execution reads, which keeps a Run seen as alive (ADR 0106).
- A tool the Agent Gateway adds reaches a session once its Sandbox's agent is updated; Execution updates an agent whose tools differ from the Gateway's list when it next uses it.
