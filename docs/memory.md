<p align="center">
  <b>Camada de memória</b>
</p>
<p align="center">
  Como o app lê a memória do processo do CS2 sem injeção, usando apenas ReadProcessMemory.
</p>

<br>

## <img src="https://api.iconify.design/lucide/cpu.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Esta camada abre o processo do jogo com permissão apenas de leitura e oferece métodos para ler valores tipados (ponteiro, inteiro, float, vetor, texto) de qualquer endereço. Nada é escrito de volta no jogo. Tudo acima depende apenas da interface, então a forma de ler (RPM hoje) pode ser trocada sem afetar as demais camadas.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Memory/IDataProvider.cs` | Interface de leitura e helpers tipados |
| `FreezeCoconut/Memory/RpmProvider.cs` | Implementação com ReadProcessMemory |
| `FreezeCoconut/Memory/GameMemory.cs` | Fachada de alto nível (ex.: ViewMatrix) |

<br>

## <img src="https://api.iconify.design/lucide/plug.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> IDataProvider

A interface define o mínimo que qualquer forma de leitura precisa expor, além de helpers tipados implementados como métodos default. Assim, uma implementação nova só precisa fornecer `ReadMemory`, e ganha de graça os conversores.

| Membro | O que retorna |
|---|---|
| `ClientBase` | Endereço base do módulo `client.dll` |
| `ReadMemory(addr, buffer, size)` | Preenche um buffer bruto, base de tudo |
| `ReadPtr` | Um ponteiro de 8 bytes |
| `ReadInt32` / `ReadUInt16` | Inteiros |
| `ReadFloat` | Um float de 4 bytes |
| `ReadBool` | Um byte tratado como booleano |
| `ReadVector3` | Três floats (posição no mundo) |
| `ReadString` | Texto até o primeiro byte nulo |

`ReadFloat` e `ReadUInt16` foram adicionados para ler tempo da bomba e índice de definição da arma. Veja o uso em [entity-reader.md](entity-reader.md).

<br>

## <img src="https://api.iconify.design/lucide/lock.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> RpmProvider

Implementa a interface via três chamadas do Windows: `OpenProcess`, `ReadProcessMemory` e `CloseHandle`.

Pontos importantes do `Attach`:

| Detalhe | Motivo |
|---|---|
| Procura o processo `cs2` | É o nome do executável do jogo |
| Abre com `PROCESS_VM_READ` | Permissão mínima necessária, só leitura |
| Resolve `client.dll` pela lista de módulos | Todos os offsets são relativos a essa base |
| Falha clara se `OpenProcess` retorna zero | Quase sempre significa que faltou rodar como administrador |

`ReadMemory` só considera sucesso quando a quantidade de bytes lida bate exatamente com a pedida, evitando leituras parciais silenciosas.

<br>

## <img src="https://api.iconify.design/lucide/box.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> GameMemory

Fachada fina sobre o provider. Injeta o `IDataProvider` e expõe leituras de mais alto nível que as demais camadas usam sem se preocupar com endereços.

| Membro | O que faz |
|---|---|
| `Attach` / `Detach` | Delegam ao provider |
| `Provider` | Expõe o provider para o `EntityReader` |
| `ReadViewMatrix` | Lê 64 bytes em `dwViewMatrix` e converte para `Matrix4x4` |

A ViewMatrix é o que permite projetar posições do mundo para a tela. A conversão dos bytes está em [utils.md](utils.md).

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| É consumido por | [EntityReader](entity-reader.md), [GamePollingService](services.md) |
| Usa endereços de | [OffsetUpdater](offsets.md) |
| Converte matriz com | [MathUtil](utils.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
