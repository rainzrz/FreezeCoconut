# Offsets verificados — build 2000946

Tabela mestre do que o overlay lê. **RVA** relativo à base do `client.dll`. Fonte de cada coluna:

- **Nesta build**: medido no `client.dll` SHA-256 `39de4a6d…7d21c7d` (ver [README.md](README.md)).
- **a2x 14197**: `output/offsets.json` e `client_dll.json` do a2x/cs2-dumper, commit `6fe30c6d7c` de 2026-11-12 ("Game update (14197)") — é o que o `OffsetUpdater` baixa hoje.
- **Default no código**: valor de fallback em `FreezeCoconut/Game/OffsetUpdater.cs` (usado se o download e o cache falharem).

## Globais

| Global | Nesta build | a2x 14197 | Default no código | Assinatura (a2x) | Ocorr. | Semântica medida |
|---|---|---|---|---|---|---|
| `dwEntityList` | **`0x270C680`** | `0x2709010` | `0x21CCEC8` | `48 89 0D ${'} E9 ${} CC` | 1 | `CGameEntitySystem*` — [entity-system.md](entity-system.md) |
| `dwGameEntitySystem` | **`0x270C680`** | `0x2709010` | — | `48 8B 1D ${'} 48 89 1D [4] 4C 63 B3` | 1 | mesmo global |
| `dwLocalPlayerController` | **`0x252ED78`** | `0x252B0C8` | `0x22F5028` | `48 8B 05 ${'} 41 89 BE` | 1 | `CCSPlayerController*[slot]`; slot 0 = local |
| `dwViewMatrix` | **`0x255CE50`** | `0x2559640` | `0x2310F10` | `48 8D 0D ${'} 48 C1 E0 06` | 1 | `float[4][4]` por slot, passo 0x40 — [view-matrix.md](view-matrix.md) |
| `dwGlobalVars` | **`0x2223AD0`** | `0x2221AB8` | `0x2091AE0` | `48 89 15 ${'} 48 89 42` | 1 | `CGlobalVarsBase*` — [c4-e-globalvars.md](c4-e-globalvars.md) |
| `dwPlantedC4` | **`0x24BD9E8`** | `0x24B9B90` | `0x236A758` | `48 8B 05 ${'} 45 32 C0 48 85 C0 74 ? 44 38 80` | 1 | `C_PlantedC4*` cabeça de lista ligada (next em `+0x1280`) |
| `dwGameEntitySystem_highestEntityIndex` | `0x2120` | `0x2120` | `0x20A0` | `FF 81 u4 48 85 D2` | 1 | **contador**, não "maior índice" — em aberto |

**Todos os globais mudaram** entre a build 14197 e esta. Com o JSON atual do a2x, o overlay lê endereços errados nesta build.

## Campos internos

| Campo | Nesta build | Usado no código como | Situação |
|---|---|---|---|
| `CGlobalVarsBase` curtime | **`0x30`** | `OFF_GLOBALVARS_CURTIME = 0x34` | **errado no código** (0x34 é frametime) |
| `CGlobalVarsBase` frametime | `0x34` | — | |
| Tabela de blocos do entity system | `+0x10` | `entityList + 8*chunk + 16` | correto |
| Passo de `CEntityIdentity` | `0x70` | `IDENTITY_STRIDE = 112` | correto |
| Entradas por bloco / máscara | `512` / `0x7FFF` | `(index & 0x7FFF) >> 9`, `& 0x1FF` | correto |
| Nó da lista de C4 / next | `0x1270` / `0x1280` | lido como `CUtlVector` | **errado no código** |

## Campos de classe

Detalhes e evidência em [schema-system.md](schema-system.md). Todos os recuperados são iguais ao a2x 14197.

| Campo | Nesta build | Default no código | Observação |
|---|---|---|---|
| `C_BaseEntity.m_iTeamNum` | `0x3E7` | `1011` (`0x3F3`) | default desatualizado |
| `C_BaseEntity.m_iHealth` | `0x34C` | `852` (`0x354`) | default desatualizado |
| `C_BaseEntity.m_pGameSceneNode` | não recuperado (a2x `0x330`) | `824` (`0x338`) | |
| `CGameSceneNode.m_vecAbsOrigin` | não recuperado (a2x `0xC8`) | `208` (`0xD0`) | |
| `CBasePlayerController.m_iszPlayerName` | `0x6FC` | `1784` (`0x6F8`) | default desatualizado |
| `CCSPlayerController.m_hPlayerPawn` | `0x92C` | `2316` (`0x90C`) | default desatualizado |
| `CCSPlayerController.m_bPawnIsAlive` | `0x934` | `2324` (`0x914`) | default desatualizado |
| `CCSPlayerController.m_iPawnHealth` | `0x938` | `2328` (`0x918`) | default desatualizado |
| `C_BasePlayerPawn.m_hController` | `0x14BC` | `5536` (`0x15A0`) | default desatualizado |
| `C_BasePlayerPawn.m_pWeaponServices` | `0x12F0` | **não existe no código** | necessário para a arma |
| `CPlayer_WeaponServices.m_hActiveWeapon` | `0x60` | `96` — mas aplicado ao **pawn** | **uso errado no código** |
| `C_CSPlayerPawn.m_ArmorValue` | não recuperado (a2x `0x1F00`) | `7324` (`0x1C9C`) | |
| `C_EconEntity.m_AttributeManager` | `0x1290` | `4520` (`0x11A8`) | default desatualizado |
| `C_AttributeContainer.m_Item` | não recuperado (a2x `0x50`) | `80` (`0x50`) | |
| `C_EconItemView.m_iItemDefinitionIndex` | `0x1BA` | `442` (`0x1BA`) | igual |
| `CSkeletonInstance.m_modelState` | não recuperado (a2x `0x140`) | `320` (`0x140`) | |
| `CModelState.m_pBoneArray` | não verificado | `0x80` | |
| `C_PlantedC4.m_bBombTicking` | `0x1288` | `4512` (`0x11A0`) | default desatualizado |
| `C_PlantedC4.m_nBombSite` | `0x128C` | `4516` (`0x11A4`) | default desatualizado |
| `C_PlantedC4.m_flC4Blow` | `0x12B8` | `4560` (`0x11D0`) | default desatualizado |
| `C_PlantedC4.m_flTimerLength` | `0x12C0` | `4568` (`0x11D8`) | default desatualizado |
| `C_PlantedC4.m_bBeingDefused` | `0x12C4` | `4572` (`0x11DC`) | default desatualizado |
| `C_PlantedC4.m_flDefuseLength` | não recuperado (a2x `0x12D4`) | `4588` (`0x11EC`) | |
| `C_PlantedC4.m_flDefuseCountDown` | `0x12D8` | `4592` (`0x11F0`) | default desatualizado |

Os defaults do código só valem como fallback de emergência; estão várias builds atrás. Com download funcionando, o overlay usa o JSON do a2x — cujos **campos de classe** batem com esta build, mas cujos **globais** não.
