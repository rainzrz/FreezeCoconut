# C4 plantada e `CGlobalVarsBase`

Build `2000946`.

## `dwPlantedC4` — lista ligada intrusiva, não `CUtlVector`

| Nome | RVA | VA |
|---|---|---|
| `dwPlantedC4` | `0x24BD9E8` | `0x1824BD9E8` |

O global guarda **diretamente** o ponteiro da primeira `C_PlantedC4` (ou 0). As C4 formam uma lista ligada com o nó embutido na entidade:

| Função | Trecho | Leitura |
|---|---|---|
| `FUN_180ca31b0` | `if (DAT_1824bd9e8 == 0) DAT_1824bd9e8 = param_1;` | registro: a própria entidade vira cabeça |
| `FUN_180ca3af0` | `puVar2 = DAT_1824bd9e8 + 0x1270; ... DAT_1824bd9e8 = param_1[0x250];` | remoção: `0x250*8 = 0x1280` é o `next` |
| `FUN_180ca40a0` | `if (DAT_1824bd9e8 + 0x1270 == param_1) DAT_1824bd9e8 = param_1[2];` | o nó fica em `+0x1270`; `nó+0x10` = `+0x1280` |
| `FUN_1807ddf20` | `for (p = DAT_1824bd9e8; p != 0; p = *(p + 0x1280))` | iteração |

A assinatura do a2x `48 8B 05 ${'} 45 32 C0 48 85 C0 74 ? 44 38 80` (1 ocorrência) também é de ponteiro direto: `mov rax,[g]; xor r8b,r8b; test rax,rax; jz; cmp [rax+X],r8b`.

Leitura correta:

```
c4 = ReadPtr(client + 0x24BD9E8)          // C_PlantedC4* ou 0
while (c4 != 0) { ...campos...; c4 = ReadPtr(c4 + 0x1280); }
```

### Campos de `C_PlantedC4` medidos nesta build

| Campo | Offset | Fonte |
|---|---|---|
| `m_bBombTicking` | `0x1288` | registro de rede (padrão 2) |
| `m_nBombSite` | `0x128C` | registro de rede (padrão 2) |
| `m_flC4Blow` | `0x12B8` | registro de rede (padrão 2) |
| `m_flTimerLength` | `0x12C0` | registro de rede (padrão 2) |
| `m_bBeingDefused` | `0x12C4` | registro de schema (padrão 1) |
| `m_flDefuseCountDown` | `0x12D8` | registro de rede (padrão 2) |
| `m_flDefuseLength` | não recuperado | a2x diz `0x12D4` — não verificado |
| nó da lista | `0x1270` (`next` em `0x1280`) | código de registro/remoção acima |

## `dwGlobalVars` → `CGlobalVarsBase*`

| Nome | RVA | VA |
|---|---|---|
| `dwGlobalVars` | `0x2223AD0` | `0x182223AD0` (ponteiro; o Ghidra mostra `PTR_DAT_182223ad0`) |

Levantamento de **todos** os acessos `float` a `*(PTR_DAT_182223ad0 + off)` nas 644 funções que referenciam o global (`evidence/ghidra.globalvars.floatlines.txt`, 461 linhas):

| Offset | Usos | Comparação | Subtração | Soma | Multiplicação | Conclusão |
|---|---|---|---|---|---|---|
| `0x30` | 347 | 99 | 89 | 46 | 11 | **curtime** |
| `0x34` | 115 | 7 | 9 | 18 | 42 | **frametime** (Δt) |
| `0x38`, `0x1C`, `0x44`, `0x4C`, `0x0C` | 1–2 cada | | | | | não classificados |

Exemplos:

```c
(*(float *)(gv + 0x30) - *(float *)(param_1 + 0x640)) / fVar1;   // FUN_1802719f0: progresso (agora - início)/duração
if (*(float *)(gv + 0x30) <= fVar1 ...)                             // FUN_1801e9730: prazo atingido?
fVar15 = *(float *)(gv + 0x34) * DAT_181ac6d14 + *(float *)(param_1 + 0x70);  // FUN_180b99be0: integração por frame
```

Campos `int` vistos: `+0x10` (comparado com 1), `+0x14`, `+0x18`, `+0x44` (aparecem juntos em contas de tick). Significado **em aberto**.

**Confiança**: alta, por padrão de uso (não por nome de símbolo). Confirmação definitiva em runtime: ler `+0x30` e `+0x34` em dois instantes; o curtime cresce ~1,0 por segundo, o frametime fica perto de 1/fps.

## Impacto no bomb timer do overlay

`EntityReader.ReadBomb` trata o global como vetor e lê `c4 = ReadPtr(ReadPtr(global))` — o segundo `ReadPtr` pega a **vtable** da C4. E `ReadCurTime` lê `gv + 0x34` (frametime). Ver [bugs-e-pendencias.md](bugs-e-pendencias.md).
