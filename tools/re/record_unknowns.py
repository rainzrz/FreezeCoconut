"""Registra as questões em aberto no ledger de unknowns do REA (sessão MCP via proxy)."""
import json, urllib.request
def call(tool, args):
    req = urllib.request.Request("http://127.0.0.1:8765/call", data=json.dumps({"name": tool, "arguments": args}).encode(), headers={"content-type": "application/json"})
    body = json.loads(urllib.request.urlopen(req, timeout=600).read())
    res = body["result"]; text = "".join(c.get("text", "") for c in res.get("content", []))
    return res.get("isError"), json.loads(text) if text.startswith("{") else text
def eid(name):
    d = json.load(open(f"C:/tools/cs2-analysis/evidence/{name}.json", encoding="utf-8"))
    return json.loads("".join(c.get("text", "") for c in d["result"]["content"]))["evidence_id"]
RUNTIME = {"id": "cs2-client-2000946", "platform": "windows", "architecture": "x86_64", "isolation": "none"}
ov, init, c4, w2s, xr = (eid(n) for n in ["mcp.binary_overview", "mcp.decomp.EntitySystemInit", "mcp.decomp.PlantedC4Register", "mcp.decomp.ProjectToNdc", "mcp.xrefs.dwEntityList"])
U = [
 ("Offset +0x2120 incrementado em FUN_1809f2f40 (a2x 'dwGameEntitySystem_highestEntityIndex') e contador de entidades em rede (indice < 0x4000) e RCX e o CGameEntitySystem, dado que o construtor aloca exatamente 0x2120 bytes?", "low", "entity-system", "shipped-artifact", "observed", None,
  [{"operation": "procedure_callers", "rationale": "identificar o tipo do objeto em RCX nos chamadores de 0x1809f2f40"}, {"operation": "runtime-memory-read", "rationale": "comparar [sistema+0x2120] com o maior indice ocupado"}], [init, xr]),
 ("Offsets nesta build de C_BaseEntity.m_pGameSceneNode, CGameSceneNode.m_vecAbsOrigin, CSkeletonInstance.m_modelState, C_CSPlayerPawn.m_ArmorValue, C_AttributeContainer.m_Item, C_PlantedC4.m_flDefuseLength (terceiro padrao de registro ainda nao decodificado).", "high", "schema", "shipped-artifact", "observed", None,
  [{"operation": "read_function_instructions", "rationale": "decodificar o registro em 0x1804d608b/0x1804e1a56 (m_modelState) e equivalentes"}], [ov]),
 ("CModelState.m_pBoneArray = 0x80 e passo de bone de 32 bytes (usados pelo skeleton do overlay) valem nesta build?", "high", "skeleton", "shipped-artifact", "observed", None,
  [{"operation": "trace_native_values", "rationale": "seguir leituras a partir de m_modelState ate a indexacao * 0x20"}], [ov]),
 ("CEntityIdentity + 0 contem o ponteiro da entidade (layout assumido pelo EntityReader.GetEntityByIndex)?", "medium", "entity-system", "shipped-artifact", "observed", None,
  [{"operation": "procedure_pseudo_code", "rationale": "descompilar um usuario da resolucao handle->identity que derreferencie o resultado"}], [init]),
 ("CGlobalVarsBase: curtime em +0x30 e frametime em +0x34 (inferido por 347/115 usos estatisticos) - confirmar em runtime.", "high", "globals", "controlled-replay", "observed", RUNTIME,
  [{"operation": "runtime-memory-read", "rationale": "ler +0x30 e +0x34 em dois instantes: curtime cresce ~1.0/s, frametime ~1/fps"}], [ov]),
 ("Papel das matrizes 0x18255cdd0 e 0x18255ce10 gravadas junto da view matrix por FUN_1803b6c00.", "low", "camera", "shipped-artifact", "observed", None,
  [{"operation": "procedure_pseudo_code", "rationale": "descompilar 0x1803b6c00"}], [w2s]),
 ("Campos int de CGlobalVarsBase em +0x10, +0x14, +0x18, +0x44 (aparecem em contas de tick).", "low", "globals", "shipped-artifact", "observed", None,
  [{"operation": "procedure_pseudo_code", "rationale": "ler as funcoes de tick que combinam +0x44 e +0x14"}], [ov]),
 ("Funcao dos TLS callbacks do client.dll (0x1819f676c, 0x1819f7178).", "low", "loader", "shipped-artifact", "observed", None,
  [{"operation": "procedure_pseudo_code", "rationale": "descompilar os callbacks"}], [ov]),
 ("Para que o client.dll usa embree3.dll (10 imports)?", "low", "dependencies", "shipped-artifact", "observed", None,
  [{"operation": "xrefs", "rationale": "referencias aos thunks de import do embree3"}], [ov]),
 ("dwPlantedC4 e lista ligada com next em +0x1280: confirmar em runtime com 1 e 2 C4 (a segunda so em modos customizados).", "medium", "c4", "controlled-replay", "observed", RUNTIME,
  [{"operation": "runtime-memory-read", "rationale": "com bomba plantada: ReadPtr(client+0x24bd9e8) deve ter vtable de C_PlantedC4 e m_bBombTicking=1 em +0x1288"}], [c4]),
]
out = []
for q, sev, dom, auth, conf, env, probes, sup in U:
    err, r = call("record_unknown", {"question": q, "severity": sev, "domain": dom, "required_authority": auth, "required_confidence": conf,
                                      "required_environment": env, "recommended_probes": probes, "relationships": [], "supporting_evidence_ids": sup})
    uid = (r.get("normalized_result") or {}).get("unknown_id") if isinstance(r, dict) else None
    if not uid and isinstance(r, dict): uid = r.get("unknown_id") or json.dumps(r)[:200]
    print("ERR" if err else "ok ", dom, uid)
    out.append({"domain": dom, "question": q, "result": r})
json.dump(out, open("C:/tools/cs2-analysis/evidence/rea-unknowns.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
