# Engenharia reversa do CS2 — base de conhecimento

Documentação técnica do que foi **medido** no binário do CS2 para sustentar o FreezeCoconut. Cada afirmação traz a evidência (endereço, instrução, função) ou está marcada como **hipótese** ou **em aberto**. Nada aqui foi obtido executando ou modificando o jogo: tudo é análise estática de cópias dos binários.

## Build analisada

| Campo | Valor |
|---|---|
| Jogo | Counter-Strike 2 (`steam.inf`: `PatchVersion=1.41.9.8`) |
| ClientVersion / ServerVersion | `2000946` / `2000946` |
| SourceRevision | `11251667` |
| VersionDate | `Nov 17 2026 19:13:50` |
| `client.dll` | 39 141 528 bytes, SHA-256 `39de4a6d1881ebf9726a43ffcb1e05ce12d007750053afc52eed5a97b7d21c7d` |
| `engine2.dll` | SHA-256 `604e3d5420023826991c7c0ac575229b39e505912f7ae0d5ea5b82900970f79e` |
| `schemasystem.dll` | SHA-256 `fddb9d8a70c752ae913da3e7e80dc2392ee4502e678e56ff3ee831e63529cd2d` |
| `tier0.dll` | SHA-256 `0bcd160dfa72d9f97fbf85095d59baad18fca61f20d840e83a5bd9f7635d5c32` |
| `inputsystem.dll` | SHA-256 `bcfc9c7289579aab70a33bc12f3e20545d5880e52f98dc65d80e25d89df653f5` |
| `cs2.exe` | SHA-256 `3020e5ee5d625bebb971e7a853acf9bc3c70f77ade540ffc2a04ee2669280ba2` |

Todos os endereços são **VA com a base preferida `0x180000000`** (o que o Ghidra mostra) ou **RVA** quando dito. RVA = VA − `0x180000000`. Em runtime: `endereço = base_do_módulo + RVA`.

Se o SHA-256 do seu `client.dll` for outro, **nenhum RVA deste diretório vale** sem revalidação — rode o scanner de [ferramentas.md](ferramentas.md).

## Documentos

| Documento | Conteúdo |
|---|---|
| [offsets-verificados.md](offsets-verificados.md) | Tabela mestre: globais e campos usados pelo overlay, valor nesta build, valor do a2x, default do código, evidência |
| [entity-system.md](entity-system.md) | `CGameEntitySystem`, tabela de blocos, matemática de handle, passo de 0x70 |
| [schema-system.md](schema-system.md) | `SchemaSystem_001`, como os campos são registrados no código e como recuperar offsets estaticamente |
| [view-matrix.md](view-matrix.md) | Matrizes de câmera, função de projeção do jogo, equivalência com `MathUtil.WorldToScreen` |
| [c4-e-globalvars.md](c4-e-globalvars.md) | Lista de C4 plantadas, `CGlobalVarsBase` e o campo de tempo |
| [modulos.md](modulos.md) | Mapa de módulos: exports, imports, hardening, TLS |
| [bugs-e-pendencias.md](bugs-e-pendencias.md) | Bugs do FreezeCoconut achados pela análise e questões em aberto |
| [ferramentas.md](ferramentas.md) | Como reproduzir: REA, Ghidra headless, scripts, onde está a Evidence |

## Método

1. Cópia congelada dos binários em `C:\tools\cs2-analysis\bin` (com `SHA256SUMS.txt`), para a análise não mudar se a Steam atualizar o jogo.
2. **REA 6.9.0** (CLI e MCP) para inspeções de PE (exports, imports, load config, hardening) e consultas ao Ghidra com Evidence registrada.
3. **Ghidra 12.1.4** headless: auto-análise completa do `client.dll` salva em projeto (`cs2_client.gpr`, 23 min), consultada por GhidraScripts somente leitura.
4. **Scanner de assinaturas próprio** sobre o PE em disco, usando as assinaturas públicas do a2x/cs2-dumper, para obter os RVAs **desta** build sem depender do JSON publicado.
5. Validação semântica: assinatura casar não basta; cada global foi conferido pelo uso no código (quem escreve, como é indexado, que campos são lidos).

## Status (2026-11-18)

| Área | Estado |
|---|---|
| Globais do overlay (entity list, local controller, view matrix, global vars, C4) | Medidos e validados semanticamente; **todos mudaram** desde o JSON do a2x |
| Bugs do overlay achados | 4 (globais desatualizados, arma, C4, curtime) — [bugs-e-pendencias.md](bugs-e-pendencias.md) |
| Projeto Ghidra anotado | 9 globais + 13 funções nomeados e comentados |
| Ledger de unknowns do REA | 10 questões registradas, bundle em `evidence/` |
| Campos de classe do overlay | 17 de 23 recuperados do código desta build; 6 pendentes |
| Layout do entity system | Medido (bloco 512, passo 0x70, máscara 0x7FFF, tabela em +0x10) |
| Projeção (W2S) | Medida e equivalente ao C# |
| `CGlobalVarsBase` | curtime `+0x30`, frametime `+0x34` (por padrão de uso; confirmar em runtime) |
| Bones (`CModelState`, `m_pBoneArray`, passo 32) | Não verificado |
| Sistemas fora do overlay (física, IA, inventário, UI Panorama, rede) | Não investigados |
