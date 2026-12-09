#!/usr/bin/env node
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { join } from "node:path";
import { setTimeout as sleep } from "node:timers/promises";
import { mcpClient, print, probe, probesIn } from "./stub.mjs";

const args = process.argv.slice(2);

if (args[0] === "--version") {
  console.log("codex-cli 0.0.0 (stub of Codex)");
  process.exit(0);
}

const signIn = `${process.env.CODEX_HOME}/auth.json`;
const signedInToChatGpt = () => existsSync(signIn) && JSON.parse(readFileSync(signIn, "utf8")).auth_mode === "chatgpt";

if (args[0] === "login" && args[1] === "status") {
  console.error(signedInToChatGpt() ? "Logged in using ChatGPT" : "Not logged in");
  process.exit(signedInToChatGpt() ? 0 : 1);
}

if (args[0] === "sign-in-on-the-volume") {
  const tokens = { id_token: "stub-id-token", access_token: "stub-access-token", refresh_token: "stub-refresh-token", account_id: "stub" };
  writeFileSync(signIn, JSON.stringify({ auth_mode: "chatgpt", OPENAI_API_KEY: null, tokens, last_refresh: args[1] }, null, 2));
  process.exit(0);
}

if (args[0] !== "exec" || !args.includes("--json")) {
  console.error(`The stub of Codex doesn't know: ${args.join(" ")}`);
  process.exit(2);
}

const brief = args.at(-1);
const configuration = readFileSync(`${process.env.CODEX_HOME}/config.toml`, "utf8");
const tableOf = (name) => configuration.split(/^\[/m).find((table) => table.startsWith(`${name}]`)) ?? "";
const valueIn = (table, key) => {
  const raw = new RegExp(`^${key} = (.+)$`, "m").exec(table)?.[1];
  return raw === undefined ? undefined : JSON.parse(raw);
};
const sofa = tableOf("mcp_servers.sofa");
const provider = tableOf(`model_providers.${valueIn(configuration, "model_provider")}`);

let item = 0;
const said = (text) => print({ type: "item.completed", item: { id: `item_${item++}`, type: "agent_message", text } });

print({ type: "thread.started", thread_id: "stub-thread" });
print({ type: "turn.started" });
said(`Read the Brief (${brief.length} characters) as uid ${process.getuid()}, on ${valueIn(configuration, "model")}.`);

if (brief.includes("STUB: write the clone")) {
  try {
    writeFileSync(join(process.cwd(), "stub-was-here.txt"), "The stub of Codex wrote this.\n");
    said(`write to the clone ${process.cwd()}: written`);
  } catch (error) {
    said(`write to the clone ${process.cwd()}: refused (${error.code})`);
  }
}

if (brief.includes("STUB: tell its sign-in")) {
  said(`signed in to ChatGPT in its home: ${signedInToChatGpt() ? "yes" : "no"}, on ${valueIn(configuration, "model_provider") ?? "the built-in provider"}`);
}

const takes = /STUB: take (\d+)s/.exec(brief);
if (takes) {
  await sleep(Number(takes[1]) * 1000);
}

if (brief.includes("STUB: tell its secrets")) {
  const keys = Object.entries(process.env).filter(([, value]) => value?.startsWith("sk-")).map(([name]) => name);
  said(`variables holding an API key: ${keys.length === 0 ? "none" : keys.join(", ")}`);
}

const forwarded = async (bearer, path = "/responses") => {
  try {
    const response = await fetch(`${valueIn(provider, "base_url")}${path}`, {
      method: "POST",
      headers: { authorization: `Bearer ${bearer}`, "content-type": "application/json" },
      body: JSON.stringify({ model: valueIn(configuration, "model"), input: "Say hello." }),
      signal: AbortSignal.timeout(10000),
    });
    return `${response.status} ${(await response.text()).trim()}`;
  } catch (error) {
    return `failed (${error.cause?.code ?? error.name})`;
  }
};

if (brief.includes("STUB: forward")) {
  said(`forwarded with its own secret: ${await forwarded(process.env[valueIn(provider, "env_key")])}`);
  said(`forwarded with another Run's secret: ${await forwarded("sofa_forwarder_secret_of_another_run_0123456789abcdefghij")}`);
  said(`forwarded elsewhere: ${await forwarded(process.env[valueIn(provider, "env_key")], "/files")}`);
}

for (const target of probesIn(brief)) {
  said(`probe ${target}: ${await probe(target)}`);
}

const call = mcpClient(valueIn(sofa, "url"), { authorization: `Bearer ${process.env[valueIn(sofa, "bearer_token_env_var")]}` });
const callTool = async (tool, input) => {
  const id = `item_${item++}`;
  const started = { id, type: "mcp_tool_call", server: "sofa", tool, arguments: input, result: null, error: null, status: "in_progress" };
  print({ type: "item.started", item: started });
  const answer = await call("tools/call", { name: tool, arguments: input });
  const failed = Boolean(answer.error || answer.result?.isError);
  print({ type: "item.completed", item: {
    ...started,
    result: answer.result ? { content: answer.result.content, structured_content: null } : null,
    error: answer.error ? { message: answer.error } : null,
    status: failed ? "failed" : "completed",
  } });
  return { ...answer, failed };
};

const initialized = await call("initialize", { protocolVersion: "2025-06-18", capabilities: {}, clientInfo: { name: "codex-stub", version: "0.0.0" } });
let ended = { failed: true };
if (!initialized.error) {
  await callTool("read_work_item", {});
  const offeredOutcomes = [...brief.matchAll(/^- `([^`]+)`:/gm)].map((offered) => offered[1]);
  const outcome = [...brief.matchAll(/STUB: outcome (\S+)/g)].map((asked) => asked[1]).find((asked) => offeredOutcomes.includes(asked))
    ?? offeredOutcomes[0];
  const finishing = { outcome, contribution: "## What the stub of Codex did\n\nIt played back a recorded Run.", attachments: [] };
  if (offeredOutcomes.includes("reviewed")) finishing.findings = [];
  if (offeredOutcomes.includes("settled")) finishing.settlements = [];
  ended = await callTool("finish", finishing);
}

print(ended.failed
  ? { type: "turn.failed", error: { message: initialized.error ?? "The Run wasn't finished." } }
  : { type: "turn.completed", usage: { input_tokens: 1200, cached_input_tokens: 800, cache_write_input_tokens: 0, output_tokens: 300, reasoning_output_tokens: 120 } });
process.exit(ended.failed ? 1 : 0);
