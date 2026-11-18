# Ferramentas e reprodução

Como refazer ou estender a análise numa build nova. Scripts em `tools/re/`. Os caminhos absolutos dos scripts apontam para `C:\tools\...`; ajuste se instalar em outro lugar.

## Ambiente instalado (2026-11-18)

| Item | Onde | Observação |
|---|---|---|
| Ghidra 12.1.4 | `C:\tools\ghidra_12.1.4_PUBLIC` | zip oficial, SHA-256 `ddac49f9…87d2d4db` conferido com o release |
| JDK 21 | `C:\Program Files\Eclipse Adoptium\jdk-21.0.11.10-hotspot` | já existia |
| Node 24.22.3 portátil | `C:\tools\node-v24.22.3-win-x64` | só para o REA (exige ≥ 24.22.1; o Node do sistema é 24.18.0 e não foi alterado) |
| REA 6.9.0 | `C:\tools\rea` (`npm install rea-agents@6.9.0`) | `rea doctor --provider ghidra` saudável |
| Área de análise | `C:\tools\cs2-analysis` | `bin/` (cópia dos binários + `SHA256SUMS.txt`), `ghidra/` (projeto), `evidence/` (tudo que foi gerado), `scripts/` |

## Fluxo para uma build nova

1. **Congelar os binários**: copiar `game\csgo\bin\win64\client.dll` (e `engine2`, `schemasystem`, `tier0`, `inputsystem`, `cs2.exe`) para `C:\tools\cs2-analysis\bin`, gerar `SHA256SUMS.txt`, guardar o `steam.inf`.
2. **Globais em segundos** (sem Ghidra): `python -I tools/re/sigscan.py bin/client.dll` → RVAs desta build para as 7 assinaturas do a2x. Cada uma deve casar **1 vez**; 0 ou >1 significa assinatura quebrada.
3. **Ghidra** (≈23 min para o `client.dll`):
   ```
   set JAVA_HOME=C:\Program Files\Eclipse Adoptium\jdk-21.0.11.10-hotspot
   set MAXMEM=8G
   C:\tools\ghidra_12.1.4_PUBLIC\support\analyzeHeadless.bat C:\tools\cs2-analysis\ghidra cs2_client -import C:\tools\cs2-analysis\bin\client.dll -overwrite
   ```
   `-overwrite` **apaga as anotações** do projeto anterior; para comparar builds, use outro nome de projeto.
4. **Consultas somente leitura** com `tools/re/ghidra-run.sh <Script.java> <args>` (usa `-process client.dll -noanalysis -readOnly`):
   | Script | Uso |
   |---|---|
   | `GlobalUsage.java <saida> Nome:0xVA ...` | refs + trechos descompilados onde o global aparece |
   | `FuncGrep.java <saida> 0xVA <max> <regex...>` | funções que usam o endereço e casam todos os regex |
   | `LineGrep.java <saida> 0xVA <regex>` | toda linha descompilada que casa o regex (para estatística) |
   | `Disasm.java <saida> <antes> <depois> 0xVA ...` | listagem em volta de endereços |
   | `Decomp.java <saida> 0xVA ...` | descompilação inteira |
   | `SchemaFieldScan.java <saida> Classe.campo ...` | offsets de campo pelos dois padrões de registro |
   | `ApplyNames.java <saida>` | **escreve** nomes/comentários no projeto (rodar sem `-readOnly`) |

   Armadilha do `cmd`: argumentos passam sem aspas, então `>`, `<`, `|`, `&`, `^`, `=`, `(`, `)` e espaços quebram. Em regex use `\x3e` (`>`), `\x2a` (`*`), `\x28`/`\x29` (parênteses), `\s` (espaço); separe nome:valor com `:`.
5. **REA com Evidence**: o REA no Windows **não abre projeto Ghidra existente** (`REA_GHIDRA_PROJECT_PATH` → `unsupported_host`) e **não grava** anotações (`database mutation` bloqueada no "Windows P0"). Ele importa de novo (≈27 min com o `client.dll`). Por isso:
   ```
   C:\tools\node-v24.22.3-win-x64\node.exe tools\re\rea-mcp-proxy.mjs 8765
   python -I tools\re\call.py open_binary "{\"path\":\"C:/tools/cs2-analysis/bin/client.dll\"}" out.json
   python -I tools\re\call.py binary_overview "{}" overview.json        # dispara a importação (~27 min)
   python -I tools\re\call.py procedure_pseudo_code "{\"procedure\":\"0x1815b4b80\"}" init.json
   python -I tools\re\call.py export_evidence_bundle "{\"path\":\"C:/tools/cs2-analysis/evidence/bundle.json\",\"overwrite\":true}" exp.json
   ```
   O proxy mantém **uma** sessão MCP viva (prazo de startup 1 h, heap 8 GB) e expõe `GET /tools` e `POST /call` em `127.0.0.1`. Para usar o REA direto como MCP no Claude Code: `claude mcp add rea -- C:\tools\node-v24.22.3-win-x64\node.exe C:\tools\rea\node_modules\rea-agents\scripts\rea.mjs mcp` com `GHIDRA_INSTALL_DIR`, `JAVA_HOME`, `REA_ANALYSIS_PROVIDER=ghidra`, `REA_GHIDRA_STARTUP_TIMEOUT_MS=3600000`, `GHIDRA_HEADLESS_MAXMEM=8G` no ambiente do servidor.
6. **Questões em aberto** vão para o ledger do REA (`record_unknown`); `tools/re/record_unknowns.py` registra as atuais. Elas saem no bundle exportado.

## Evidence neste repositório (`docs/re/evidence/`)

| Arquivo | Conteúdo |
|---|---|
| `rea-bundle-client-2000946.json` | bundle do REA: 16 registros (overview, descompilações, xrefs, unknowns) e 10 unknowns |
| `rea-unknowns.json` | respostas do `record_unknown` com os `unk_…` ids |
| `client.sigscan.a2x-patterns.json` | resultado do `sigscan.py` nesta build |
| `ghidra.schema-fields.txt` | saída do `SchemaFieldScan.java` |
| `ghidra.entitylist.writes.txt`, `ghidra.chunkptr.writes.txt`, `ghidra.highestidx.txt` | listagens do entity system |
| `ghidra.viewmatrix.w2s.txt` | descompilação da projeção do jogo |
| `globalvars-float-usage.txt` | resumo do levantamento de `CGlobalVarsBase` |
| `ghidra.applynames.txt` | o que foi nomeado no projeto Ghidra |
| `SHA256SUMS.txt`, `steam.inf` | identidade da build |

A Evidence completa (inspeções de PE de todos os módulos, saídas grandes do Ghidra, logs) fica em `C:\tools\cs2-analysis\evidence` (fora do git).

## Fontes externas usadas

- a2x/cs2-dumper, commit `6fe30c6d7c` (2026-11-12): assinaturas em `src/analysis/offsets.rs`, layout de schema em `src/source2/schema_system/*.rs`, e `output/*.json` (build 14197) só como **comparação**. Cópias em `C:\tools\cs2-analysis\reference`.
