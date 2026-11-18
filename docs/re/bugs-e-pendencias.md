# Bugs achados e questões em aberto

## Bugs no FreezeCoconut

Ordem por impacto. **Bugs 1–4 corrigidos em 2026-11-18** (testes isolados com o `client.dll` real e memória simulada: 16/16; **não verificados no jogo**). O 5 continua aberto.

### 1. Globais desatualizados para esta build — corrigido (`Game/GlobalResolver.cs`, `Game/SignatureScanner.cs`)

- **Onde**: `Game/OffsetUpdater.cs` baixa `output/offsets.json` do a2x (build 14197, 2026-11-12).
- **Medido**: todos os 6 globais usados mudaram na build 2000946 (17/11). Ex.: `dwEntityList` `0x2709010` → `0x270C680`. Tabela em [offsets-verificados.md](offsets-verificados.md).
- **Efeito esperado**: leituras em endereços errados → "Players: 0", bomba ausente, view matrix lixo — até o a2x publicar a build nova.
- **Correção sugerida**: resolver os globais por assinatura no próprio app (as 6 assinaturas casam 1 vez cada nesta build; ver `tools/re/sigscan.py`) e usar o JSON só para campos de classe. Validar que cada RVA cai em `.data` do `client.dll` antes de usar.

### 2. Arma ativa lida do lugar errado — corrigido (`EntityReader.ReadActiveWeapon`, `OffsetUpdater.m_pWeaponServices`)

- **Onde**: `Game/EntityReader.cs`, `ReadActiveWeapon`: `ReadInt32(pawn + m_hActiveWeapon)` com `m_hActiveWeapon = 0x60`.
- **Medido**: `0x60` é o offset de `m_hActiveWeapon` dentro de **`CPlayer_WeaponServices`**, não do pawn. A cadeia é `pawn → m_pWeaponServices (0x12F0) → +0x60 → handle`.
- **Agravante**: o `OffsetUpdater` procura `C_CSPlayerPawnBase.m_hActiveWeapon`, que não existe no JSON; o parse falha em silêncio e fica o default 96.
- **Efeito esperado**: nome de arma vazio ou errado no ESP.
- **Correção sugerida**: adicionar `m_pWeaponServices` (classe `C_BasePlayerPawn`), ler o ponteiro, validar, e ler o handle em `+m_hActiveWeapon` (classe `CPlayer_WeaponServices`).

### 3. C4 plantada lida como `CUtlVector` — corrigido (`EntityReader.ReadBomb`, `OffsetUpdater.OFF_PLANTEDC4_NEXT`)

- **Onde**: `EntityReader.ReadBomb`: `vecData = ReadPtr(client + dwPlantedC4); c4 = ReadPtr(vecData)`.
- **Medido**: o global já é o `C_PlantedC4*` (cabeça de lista ligada, next em `+0x1280`). O segundo `ReadPtr` lê a **vtable**. Ver [c4-e-globalvars.md](c4-e-globalvars.md).
- **Efeito esperado**: bomb timer nunca aparece (ou aparece com lixo).
- **Correção sugerida**: `c4 = ReadPtr(client + dwPlantedC4)`; opcionalmente iterar `c4 = ReadPtr(c4 + 0x1280)` e pegar a que tem `m_bBombTicking`.

### 4. `curtime` no offset errado — corrigido (`OFF_GLOBALVARS_CURTIME = 0x30` + validação)

- **Onde**: `OffsetUpdater.OFF_GLOBALVARS_CURTIME = 0x34` ("estável em 0x34").
- **Medido**: `+0x30` é curtime (347 usos, comparações e subtrações), `+0x34` é frametime (multiplicações). Ver [c4-e-globalvars.md](c4-e-globalvars.md).
- **Efeito esperado**: tempo restante da bomba = `blow − 0,016` → valor enorme, barra cheia o tempo todo.
- **Correção sugerida**: `0x30`, com validação de plausibilidade (curtime finito, > 0, crescente entre frames).

### 5. Defaults de fallback muito antigos

- Os defaults de globais e de vários campos de classe estão builds atrás (ex.: `m_iHealth` default `0x354`, atual `0x34C`). Só pesam se o download e o cache falharem, mas aí falham em silêncio. Sugestão: em vez de default numérico, marcar como "não resolvido" e desativar o recurso com aviso no log.

## Questões em aberto

| # | Pergunta | Severidade | Como fechar |
|---|---|---|---|
| Q1 | `+0x2120` (a2x "highestEntityIndex") é contador de entidades em rede? O `RCX` em `FUN_1809f2f40` é o `CGameEntitySystem`? | baixa (não usado) | desmontar os chamadores de `FUN_1809f2f40`; em runtime, comparar com o maior índice ocupado |
| Q2 | Offsets de `m_pGameSceneNode`, `m_vecAbsOrigin`, `m_modelState`, `m_ArmorValue`, `m_Item`, `m_flDefuseLength` nesta build | alta (posição, bones, armadura) | decodificar o terceiro padrão de registro (refs em `ghidra.schema-fields.txt`) ou ler o schema em runtime |
| Q3 | `CModelState.m_pBoneArray = 0x80` e passo de bone 32 bytes | alta (skeleton) | achar o código que indexa o array de bones (`* 0x20`) a partir de `m_modelState` |
| Q4 | `CEntityIdentity + 0` é o ponteiro da entidade | média | descompilar um chamador da resolução de handle que use o resultado |
| Q5 | Papel exato das matrizes `0x255CDD0` e `0x255CE10` | baixa | descompilar `FUN_1803b6c00` |
| Q6 | Campos `int` de `CGlobalVarsBase` (`+0x10`, `+0x14`, `+0x18`, `+0x44`) | baixa | contas de tick em `FUN_180a92…` |
| Q7 | TLS callbacks dos módulos | baixa | descompilar os endereços em [modulos.md](modulos.md) |
| Q8 | `embree3.dll` no client: para quê? | baixa | xrefs aos imports de `embree3` |

## Fora do escopo desta etapa (não investigado)

Física e movimentação, IA de bots, inventário/economia, UI Panorama (V8), rede (`steamnetworkingsockets`, protobufs), áudio, áudio de voz (Opus), recursos/VPK, `cs2.exe` e `engine2.dll` além dos exports.
