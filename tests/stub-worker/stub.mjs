import { lookup } from "node:dns/promises";
import { connect } from "node:net";
import { request as httpsRequest } from "node:https";

export const print = (line) => process.stdout.write(`${JSON.stringify(line)}\n`);

export const mcpClient = (url, headers) => {
  let jsonRpcId = 0;
  return async (method, params) => {
    const response = await fetch(url, {
      method: "POST",
      headers: { ...headers, "content-type": "application/json", accept: "application/json, text/event-stream" },
      body: JSON.stringify({ jsonrpc: "2.0", id: ++jsonRpcId, method, params }),
    });
    const body = await response.text();
    if (!response.ok) return { error: `${response.status} ${body}` };
    const json = response.headers.get("content-type")?.includes("text/event-stream")
      ? body.split("\n").filter((line) => line.startsWith("data:")).map((line) => JSON.parse(line.slice(5))).find((m) => m.id === jsonRpcId)
      : JSON.parse(body);
    return json.error ? { error: JSON.stringify(json.error) } : { result: json.result };
  };
};

const reach = (host, port) => new Promise((resolve) => {
  const socket = connect({ host, port, timeout: 3000 });
  socket.on("connect", () => { socket.destroy(); resolve("reached"); });
  socket.on("timeout", () => { socket.destroy(); resolve("failed (timeout)"); });
  socket.on("error", (error) => resolve(`failed (${error.code})`));
});

const throughTheRelay = (name) => new Promise(async (resolve) => {
  const relay = (await lookup("github.com").catch(() => null))?.address;
  if (!relay) return resolve("failed (no relay)");
  const request = httpsRequest({ host: name, method: "HEAD", path: "/", timeout: 10000,
    lookup: (_host, options, callback) => options?.all ? callback(null, [{ address: relay, family: 4 }]) : callback(null, relay, 4) });
  request.on("response", (response) => { response.resume(); resolve(`reached (${response.statusCode})`); });
  request.on("timeout", () => { request.destroy(); resolve("failed (timeout)"); });
  request.on("error", (error) => resolve(`failed (${error.code ?? error.name})`));
  request.end();
});

export const probe = async (target) => {
  if (target.startsWith("relay:")) return throughTheRelay(target.slice("relay:".length));
  if (target.startsWith("https://")) {
    try {
      const response = await fetch(target, { method: "HEAD", signal: AbortSignal.timeout(10000) });
      return `reached (${response.status})`;
    } catch (error) {
      return `failed (${error.cause?.code ?? error.name})`;
    }
  }
  const [, name, port] = /^tcp:(.+):(\d+)$/.exec(target) ?? [];
  if (!name) return "failed (not a target)";
  const host = name.startsWith("@") ? (await lookup(name.slice(1)).catch(() => ({ address: name.slice(1) }))).address : name;
  return reach(host, Number(port));
};

export const probesIn = (brief) => /STUB: probe ([^\n]+)/.exec(brief)?.[1].trim().split(/\s+/) ?? [];
