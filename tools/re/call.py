"""Chama uma ferramenta do REA via proxy MCP e salva a resposta.
Uso: python -I call.py <tool> '<json args>' <arquivo_saida.json>
Imprime isError e o começo do texto da resposta."""
import json, sys, urllib.request
tool, args, out = sys.argv[1], json.loads(sys.argv[2]), sys.argv[3]
req = urllib.request.Request("http://127.0.0.1:8765/call", data=json.dumps({"name": tool, "arguments": args}).encode(),
                             headers={"content-type": "application/json"})
with urllib.request.urlopen(req, timeout=7200) as r:
    body = json.loads(r.read())
open(out, "w", encoding="utf-8").write(json.dumps(body, ensure_ascii=False, indent=1))
res = body.get("result") or {}
text = "".join(c.get("text", "") for c in res.get("content", []) if isinstance(c, dict))
print("isError:", res.get("isError"), "| error:", body.get("error"))
print(text[: int(sys.argv[4]) if len(sys.argv) > 4 else 1500])
