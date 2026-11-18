// Mantém UMA sessão MCP do REA viva (stdio) e expõe as ferramentas em HTTP local,
// para que o Program do Ghidra importado uma vez sirva todas as consultas.
//   GET  /tools                 -> tools/list
//   POST /call {name,arguments} -> tools/call (resposta JSON crua do MCP)
// Uso: node rea-mcp-proxy.mjs <porta>   (só escuta em 127.0.0.1)
import { spawn } from "node:child_process";
import http from "node:http";
import readline from "node:readline";

const PORT = Number(process.argv[2] ?? 8765);
const REA = "C:/tools/rea/node_modules/rea-agents/scripts/rea.mjs";

const child = spawn(process.execPath, [REA, "mcp"], {
  env: {
    ...process.env,
    GHIDRA_INSTALL_DIR: "C:\\tools\\ghidra_12.1.4_PUBLIC",
    JAVA_HOME: "C:\\Program Files\\Eclipse Adoptium\\jdk-21.0.11.10-hotspot",
    REA_ANALYSIS_PROVIDER: "ghidra",
    REA_GHIDRA_STARTUP_TIMEOUT_MS: "3600000",
    GHIDRA_HEADLESS_MAXMEM: "8G",
    REA_GHIDRA_DECOMPILE_TIMEOUT_SECONDS: "120",
  },
  stdio: ["pipe", "pipe", "pipe"],
});
child.stderr.on("data", (d) => process.stderr.write(`[rea] ${d}`));
child.on("exit", (code) => {
  console.error(`[proxy] rea mcp saiu com código ${code}`);
  process.exit(1);
});

let nextId = 1;
const pending = new Map();
readline.createInterface({ input: child.stdout }).on("line", (line) => {
  let msg;
  try {
    msg = JSON.parse(line);
  } catch {
    return;
  }
  if (msg.id != null && pending.has(msg.id)) {
    pending.get(msg.id)(msg);
    pending.delete(msg.id);
  }
});

function rpc(method, params) {
  const id = nextId++;
  child.stdin.write(JSON.stringify({ jsonrpc: "2.0", id, method, params }) + "\n");
  return new Promise((resolve) => pending.set(id, resolve));
}
const notify = (method, params) => child.stdin.write(JSON.stringify({ jsonrpc: "2.0", method, params }) + "\n");

const init = await rpc("initialize", {
  protocolVersion: "2025-06-18",
  capabilities: {},
  clientInfo: { name: "cs2-analysis-proxy", version: "1.0.0" },
});
if (init.error) {
  console.error("[proxy] initialize falhou", JSON.stringify(init.error));
  process.exit(1);
}
notify("notifications/initialized", {});
console.error(`[proxy] REA ${init.result?.serverInfo?.version ?? "?"} pronto; HTTP em 127.0.0.1:${PORT}`);

const readBody = (req) =>
  new Promise((resolve) => {
    let b = "";
    req.on("data", (c) => (b += c));
    req.on("end", () => resolve(b));
  });

http
  .createServer(async (req, res) => {
    try {
      let out;
      if (req.method === "GET" && req.url === "/tools") out = await rpc("tools/list", {});
      else if (req.method === "POST" && req.url === "/call") {
        const { name, arguments: args } = JSON.parse(await readBody(req));
        const t0 = Date.now();
        out = await rpc("tools/call", { name, arguments: args ?? {} });
        console.error(`[proxy] ${name} ${Date.now() - t0}ms`);
      } else {
        res.writeHead(404).end();
        return;
      }
      res.writeHead(200, { "content-type": "application/json" }).end(JSON.stringify(out));
    } catch (e) {
      res.writeHead(500, { "content-type": "application/json" }).end(JSON.stringify({ error: String(e) }));
    }
  })
  .listen(PORT, "127.0.0.1");
