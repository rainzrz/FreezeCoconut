# Schema system e recuperação de offsets de classe

Build `2000946`.

## `schemasystem.dll`

| Fato | Evidência |
|---|---|
| Interface `SchemaSystem_001` | string em `0x180056CB0` (REA `search`, `evidence/schemasystem.search.SchemaSystem.json`) |
| `CSchemaSystemTypeScope::InsertNewClassBinding` | string em `0x180057140`, usada em `0x18000FEF3`/`0x18000FEFE`; função `FUN_18000fcd0` (descompilada via REA) |
| `CSchemaSystemTypeScope::InsertNewEnumBinding` | string em `0x1800571E8` |
| Handshake por módulo | mensagens "tried to load schema data for module '%s' but failed to load the module" / "but InstallSchemaBindings returned false" |
| Fonte | caminho de build `C:\buildworker\csgo_rel_win64\build\src\schemasystem\schemasystem.cpp` |

Todo módulo do jogo (`client`, `engine2`, `schemasystem`, `inputsystem`…) exporta `InstallSchemaBindings` (ver [modulos.md](modulos.md)). No `client.dll` o export fica em `0x1819D62A0`.

## Os campos **não** estão em tabelas estáticas

Testado: procurar registros `SchemaClassInfoData` (layout do a2x, ponteiro para `"client.dll"` em `+0x18`, campos em `+0x30`) diretamente no `.data`/`.rdata` → **0 registros**. O código gerado monta as estruturas em runtime. Por isso os offsets de classe só podem ser lidos (a) da memória do processo, como fazem os dumpers, ou (b) dos **imediatos no código de registro**, como abaixo.

## Padrão 1 — registro de schema

Exemplo `CCSPlayerController::m_hPlayerPawn`, `FUN_18087a2d0` @ `0x18087A5E3`:

```
LEA  RCX,[RSI + RSI*4]
SHL  RCX,4                     ; registros de 0x50 bytes
ADD  RCX,RDX
LEA  RAX,[0x181c05490]         ; "m_hPlayerPawn"
MOVUPS [RCX+0x00..0x40],0      ; zera o registro
MOV  qword ptr [RCX + 0x8],RAX ; nome
MOV  dword ptr [RCX + 0x10],0x92c   ; OFFSET
MOV  dword ptr [RCX + 0x18],0x2
MOV  byte  ptr [RCX],0xc
MOV  dword ptr [RCX + 0x28],0x4
```

## Padrão 2 — callbacks de campo de rede (MurmurHash2 do nome)

Exemplo `C_PlantedC4::m_nBombSite`, `FUN_180cedf50` @ `0x180CEE35E..0x180CEE39D`:

```
MOV  dword ptr [RSP + 0x28],0x128c  ; OFFSET
IMUL ECX,EAX,0x5bd1e995             ; MurmurHash2
LEA  RDX,[0x181c95988]              ; "m_nBombSite"
MOV  dword ptr [RSP + 0x20],0x4     ; tamanho
...
CALL 0x180cbe9e0
```

## Resultado (`evidence/ghidra.schema-fields.txt`, script `SchemaFieldScan.java`)

| Campo | Nesta build | a2x 14197 | Padrão |
|---|---|---|---|
| `CCSPlayerController.m_hPlayerPawn` | `0x92C` | `0x92C` | 1 + 2 |
| `CCSPlayerController.m_bPawnIsAlive` | `0x934` | `0x934` | 2 |
| `CCSPlayerController.m_iPawnHealth` | `0x938` | `0x938` | 2 |
| `C_BaseEntity.m_iHealth` | `0x34C` | `0x34C` | 1 + 2 |
| `C_BaseEntity.m_iTeamNum` | `0x3E7` | `0x3E7` | 1 + 2 |
| `CBasePlayerController.m_iszPlayerName` | `0x6FC` | `0x6FC` | 2 |
| `CBasePlayerController.m_hPawn` | `0x6BC` (lido no local controller) | `0x6BC` | uso |
| `C_BasePlayerPawn.m_hController` | `0x14BC` | `0x14BC` | 1 + 2 |
| `C_BasePlayerPawn.m_pWeaponServices` | `0x12F0` | `0x12F0` | 2 |
| `CPlayer_WeaponServices.m_hActiveWeapon` | `0x60` | `0x60` | 1 + 2 |
| `C_EconEntity.m_AttributeManager` | `0x1290` (e `0x12E8`, `0x14C8` em outras classes) | `0x1290` | 2 |
| `C_EconItemView.m_iItemDefinitionIndex` | `0x1BA` | `0x1BA` | 2 |
| `C_PlantedC4.*` | ver [c4-e-globalvars.md](c4-e-globalvars.md) | iguais | 2 (`m_bBeingDefused`: 1 + 2) |
| `C_BaseEntity.m_pGameSceneNode` | **não recuperado** | `0x330` | — |
| `CGameSceneNode.m_vecAbsOrigin` | **não recuperado** | `0xC8` | — |
| `CSkeletonInstance.m_modelState` | **não recuperado** | `0x140` | — |
| `C_CSPlayerPawn.m_ArmorValue` | **não recuperado** | `0x1F00` | — |
| `C_AttributeContainer.m_Item` | **não recuperado** | `0x50` | — |
| `C_PlantedC4.m_flDefuseLength` | **não recuperado** | `0x12D4` | — |

"1 + 2" = o mesmo valor aparece nos dois padrões, em funções diferentes (evidência independente).

Conclusão: todos os 17 campos recuperados **não mudaram** entre a build 14197 do a2x e esta. Os globais em `.data` mudaram (ver [offsets-verificados.md](offsets-verificados.md)). Os 6 não recuperados usam um terceiro formato de registro ainda não decodificado — próximo passo: desmontar as referências listadas em `ghidra.schema-fields.txt` para eles (ex.: `m_modelState` em `0x1804D608B`, `0x1804E1A56`).

O scanner associa campo↔classe só pela coocorrência da string da classe na mesma função (`classMatch`). Nomes de campo repetidos em classes diferentes (ex.: `m_AttributeManager`) aparecem com vários valores; escolha o da função com `classMatch=true` e confirme com o a2x ou em runtime.
