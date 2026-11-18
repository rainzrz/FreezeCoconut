# Entity system (`CGameEntitySystem`)

Build `2000946`. Endereços em VA (base `0x180000000`).

## Global

| Nome | RVA | VA | Tipo |
|---|---|---|---|
| `dwEntityList` / `dwGameEntitySystem` | `0x270C680` | `0x18270C680` | `CGameEntitySystem*` |
| Tabela de blocos (cache) | `0x23612E0` | `0x1823612E0` | `CEntityIdentity*[]*` = `entitySystem + 0x10` |
| Cópia do ponteiro do sistema | `0x23AD148` | `0x1823AD148` | `CGameEntitySystem*` |

### Evidência

- **Quem escreve `dwEntityList`** (3 escritas no Ghidra):
  - `FUN_1815add30` @ `0x1815ADD80`: `MOV ECX,0x2120; CALL 0x180c282d0` (alocação) → construtor `FUN_1815a8a90` → `MOV [0x18270c680],RAX`.
  - `FUN_1815b8bd0` @ `0x1815B8BD9`: `MOV [0x18270c680],RCX` seguido de `JMP 0x1815b4b80` (inicialização). Este é o local que a assinatura do a2x `48 89 0D ?? ?? ?? ?? E9 ?? ?? ?? ?? CC` encontra (1 ocorrência nesta build).
  - `FUN_1815af600` @ `0x1815AF655`: zera o global no shutdown, depois de chamar `vtable+0x50` no objeto.
- **Inicialização** `FUN_1815b4b80` @ `0x1815B4BFF..0x1815B4C14`:
  ```
  LEA  RAX,[RBX + 0x10]
  MOV  [0x1823ad148],RBX
  TEST RBX,RBX
  CMOVZ RAX,R15            ; R15 = 0
  MOV  [0x1823612e0],RAX   ; tabela de blocos = sistema + 0x10
  ```
- **Destruição** `FUN_1815bd640` @ `0x1815BD98F`: zera `[0x1823ad148]`, `[0x1823612e0]` e os campos `+0x2104`, `+0x2108`, `+0x2114` do sistema.

## Resolução de handle → identidade

Medida em várias funções (ex.: `FUN_1815b8310`, e linhas 62–64 / 163–164 / 311–313 de `evidence/ghidra.entitylist.indexing.txt`):

```c
chunk    = *(uint64_t*)(TabelaDeBlocos + ((h & 0x7FFF) >> 9) * 8);
identity = chunk + (h & 0x1FF) * 0x70;
```

| Constante | Valor | Significado |
|---|---|---|
| Máscara de índice | `0x7FFF` | 15 bits de índice no handle (32768 entidades) |
| Entradas por bloco | `0x200` (512) | `>> 9` e `& 0x1FF` |
| Passo de `CEntityIdentity` | `0x70` (112) | tamanho de cada identidade no bloco |
| Tabela de blocos | `sistema + 0x10` | array de ponteiros de bloco |
| Handle inválido | `0xFFFFFFFF` | comparado em vários lugares (ex.: `FUN_180966860`) |

O `EntityReader.GetEntityByIndex` faz `ReadPtr(entityList + 8*chunk + 16)` e `listEntry + 112*slot`, depois lê o ponteiro da entidade no início da identidade. **Bate com o medido.** A leitura `identity + 0` → ponteiro da entidade não foi verificada nesta análise (é o layout conhecido de `CEntityIdentity`, mas fica como **hipótese** até ser checado no código ou em runtime).

## `dwGameEntitySystem_highestEntityIndex` (`0x2120`) — em aberto

A assinatura do a2x `FF 81 ?? ?? ?? ?? 48 85 D2` casa 1 vez, em `FUN_1809f2f40` @ `0x1809F2F6D`:

```
MOV  R9D,0x7FFF
...                       ; R9D = índice (h & 0x7FFF)
CMP  R9D,0x4000
JNC  ...
INC  dword ptr [RCX + 0x2120]
```

e a função vizinha `0x1809F2F10` retorna `[RCX+0x2120]` (ou `[RCX+0x2120] + [RCX+0x2124]` com uma flag). Isso é um **contador incrementado** para entidades com índice < `0x4000`, não um "maior índice". Além disso o construtor do sistema aloca exatamente `0x2120` bytes, então `+0x2120` estaria fora do objeto se `RCX` fosse o `CGameEntitySystem`.

O FreezeCoconut **não usa** esse valor (varre `SCAN_LIMIT = 1024` fixo), então o impacto atual é nulo. Ver [bugs-e-pendencias.md](bugs-e-pendencias.md).

## Para modificações futuras

- Varrer até 1024 cobre os controllers (índices 1–64) e a maioria das entidades comuns, mas não entidades de índice alto. Para itens/armas no chão, ou se o jogo alocar controllers acima de 1024, use o contador real ou percorra os 64 blocos (`0x7FFF >> 9`).
- Cada bloco ausente (ponteiro nulo) deve ser pulado inteiro: 512 entradas.
