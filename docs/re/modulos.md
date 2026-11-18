# Mapa de módulos

Build `2000946`. Dados das inspeções do REA (`inspect-native-exports`, `inspect-pe-imports`, `inspect-pe-load-config`, `inspect-binary-hardening`), Evidence em `C:\tools\cs2-analysis\evidence\<módulo>.<operação>.json`.

## Exports

Todo módulo Source 2 exporta a mesma interface de plug-in:

| Export | client | engine2 | schemasystem | inputsystem |
|---|---|---|---|---|
| `CreateInterface` | `0x1819C8B40` | `0x1804075C0` | `0x180037560` | `0x180016F00` |
| `InstallSchemaBindings` | `0x1819D62A0` | `0x1804209D0` | `0x180038DE0` | `0x18001FF40` |
| `BinaryProperties_GetValue` | `0x180C28020` | `0x1802466A0` | `0x1800267A0` | `0x180016270` |
| `ExtractModuleMetadata` | `0x180C28820` | `0x180246B40` | `0x180026BF0` | `0x1800166C0` |
| `GetResourceManifestCount` / `GetResourceManifests` | `0x1819D44B0` / `0x1819D44C0` | `0x18041F2B0` / `0x18041F2C0` | `0x1800391F0` / `0x180039200` | `0x18001FCE0` / `0x18001FCF0` |

`engine2.dll` exporta também `Source2Main` (`0x18020E010`, ponto de entrada do motor chamado pelo `cs2.exe`) e a API do codec **Opus** (voz): `opus_encode`, `opus_decode`, `opus_encoder_create` etc. `tier0.dll` exporta a base (log, memória, threads, convars) — 279 KB de Evidence de exports.

`CreateInterface` é a porta de entrada para obter interfaces por nome (ex.: `SchemaSystem_001` em `schemasystem.dll`). Internamente, num DLL injetado, chama-se `CreateInterface("Nome_00N", nullptr)`; externamente, os dumpers seguem a lista encadeada de registros a partir desse export.

## Imports (dependências)

| Módulo | Importa de |
|---|---|
| `client.dll` | `tier0.dll` (691 funções), `KERNEL32` (145), `v8.dll` (67 — JavaScript da UI Panorama), `steam_api64.dll` (14), `embree3.dll` (10 — ray tracing Intel Embree), `ADVAPI32` (8), `WS2_32` (6), `USER32` (3), `video64.dll` (2) |
| `engine2.dll` | `tier0.dll` (707), `KERNEL32` (154), `steam_api64.dll` (22), `WS2_32` (13), `USER32` (11), `GDI32` (9), `steamnetworkingsockets.dll` (2), `ADVAPI32`, `WINMM` |
| `schemasystem.dll` | `tier0.dll` (75), `KERNEL32` (75), `USER32` (6) |
| `inputsystem.dll` | `tier0.dll` (101), `KERNEL32` (73), `USER32` (29), `ADVAPI32`, `IMM32` |
| `tier0.dll` | `KERNEL32` (217), `USER32` (55), `ADVAPI32` (18), `GDI32` (15), `WS2_32`, `RPCRT4`, `WINMM`, `api-ms-win-core-synch` |

Leitura: quase toda a infraestrutura passa pelo `tier0` (alocador, log, convars, threads). O `client.dll` usa `USER32` só 3 vezes — entrada de teclado/mouse vem pelo `inputsystem.dll`. A UI (HUD, menus) é Panorama sobre V8. `embree3` no client sugere ray tracing de CPU no lado do cliente (hipótese: oclusão/visibilidade ou efeitos; não investigado).

## Hardening (todos os 5 módulos)

| Propriedade | Estado |
|---|---|
| ASLR (`dynamic_base`, `high_entropy_va`) | ativo |
| NX | ativo |
| CFG | instrumentado (`IMAGE_GUARD_CF_INSTRUMENTED`), mas o bit `guard_cf` do cabeçalho está **desligado** → o loader não aplica CFG |
| `force_integrity` | desligado |
| Authenticode | presente |
| Registro de debug (PDB) | presente (sem PDB público; o Ghidra não achou símbolos) |

## TLS callbacks

| Módulo | Callbacks |
|---|---|
| `client.dll` | `0x1819F676C`, `0x1819F7178` |
| `engine2.dll` | `0x1804AE314`, `0x1804AEA64` |
| `schemasystem.dll` | `0x180039BE0` |
| `tier0.dll` | `0x1801FE270`, `0x1802A21D0`, `0x1802A2248`, `0x1801FE280` |
| `inputsystem.dll` | nenhum |

Não investigados. Rodam em attach/detach de thread; relevante para quem injeta código (rodam antes do `DllMain` de módulos carregados depois).
