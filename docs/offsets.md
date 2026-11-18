<p align="center">
  <b>Offsets</b>
</p>
<p align="center">
  Como o app descobre onde cada campo mora na memória do CS2, e como isso se mantém atualizado a cada patch do jogo.
</p>

<br>

## <img src="https://api.iconify.design/lucide/map-pin.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Offsets são as distâncias, em bytes, de um campo dentro de uma estrutura. Toda vez que a Valve atualiza o CS2, essas distâncias podem mudar. Em vez de fixar os valores no código, o app baixa a lista de offsets de projetos públicos que fazem o dump do jogo, guarda em cache e usa como fallback os valores embutidos. Também mantém uma tabela que traduz o índice numérico de uma arma para o nome dela.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Game/OffsetUpdater.cs` | Baixa, parseia e guarda os offsets |
| `FreezeCoconut/Game/WeaponNames.cs` | Traduz índice de definição da arma em nome |

<br>

## <img src="https://api.iconify.design/lucide/download.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> OffsetUpdater

Classe estática com os offsets como campos públicos. Cada campo já vem com um valor default que serve de fallback, então o app roda mesmo sem internet.

O método `Update` faz o ciclo completo:

| Passo | Ação |
|---|---|
| 1 | Tenta baixar de cada fonte, em ordem de prioridade |
| 2 | Se baixou, grava em cache local |
| 3 | Se não baixou, tenta ler o cache da última vez |
| 4 | Parseia os globais (`offsets.json`) e os de classe (`client_dll.json`) |
| 5 | Marca `Ready = true` para liberar o loop de render |

A flag `Ready` é importante: o [OverlayHost](services.md) espera por ela antes de ler qualquer entidade, evitando ler com offsets errados durante o boot.

### Globais por assinatura (`GlobalResolver`)

O JSON publicado fica para trás a cada patch (na build 2000946 todos os globais tinham mudado). Por isso, no primeiro frame depois de anexar ao jogo, o `GlobalResolver` lê as seções executáveis do `client.dll` **da memória do processo** e resolve `dwEntityList`, `dwLocalPlayerController`, `dwViewMatrix`, `dwGlobalVars` e `dwPlantedC4` com as assinaturas do a2x (`Game/SignatureScanner.cs`). Um valor só é aplicado se a assinatura casar **exatamente uma vez** e o alvo cair numa seção de dados graváveis; caso contrário fica o valor do JSON/cache e o log diz por quê. Precedência: assinatura > JSON/cache > default embutido. Os offsets de classe continuam vindo do JSON.

<br>

## <img src="https://api.iconify.design/lucide/list.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Grupos de offsets

| Grupo | Exemplos | Usado em |
|---|---|---|
| Globais | `dwEntityList`, `dwViewMatrix`, `dwLocalPlayerController` | [EntityReader](entity-reader.md), [GameMemory](memory.md) |
| Jogador | `m_iTeamNum`, `m_iHealth`, `m_hPlayerPawn`, `m_pGameSceneNode` | [EntityReader](entity-reader.md) |
| Skeleton | `m_modelState`, `m_pBoneArray` | [EntityReader](entity-reader.md) |
| Armadura e arma | `m_ArmorValue`, `m_pWeaponServices`, `m_hActiveWeapon` (em `CPlayer_WeaponServices`), `m_AttributeManager`, `m_Item`, `m_iItemDefinitionIndex` | [EntityReader](entity-reader.md) |
| Bomba | `dwPlantedC4`, `m_flC4Blow`, `m_flTimerLength`, `m_nBombSite`, `m_bBeingDefused` | [EntityReader](entity-reader.md) |
| Tempo | `dwGlobalVars` e o offset de curtime | [EntityReader](entity-reader.md) |

<br>

## <img src="https://api.iconify.design/lucide/git-branch.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Fontes

As fontes são tentadas na ordem em que aparecem. A primeira costuma ser atualizada mais rápido após um patch, então tem prioridade. Se todas falharem, o cache local entra em cena; se nem o cache existir, ficam os defaults do código.

<br>

## <img src="https://api.iconify.design/lucide/crosshair.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> WeaponNames

Tabela simples de índice de definição para nome curto e legível. O índice vem da estrutura da arma equipada (veja a cadeia em [entity-reader.md](entity-reader.md)). Um índice desconhecido retorna string vazia, e nesse caso a UI simplesmente não mostra nome de arma.

Cobre pistolas, SMGs, rifles, snipers, armas pesadas, granadas e a faca. Se algum nome aparecer errado no jogo, o ajuste é só corrigir o par índice para nome nesta tabela.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| É lido por | [EntityReader](entity-reader.md), [GameMemory](memory.md) |
| Libera o boot de | [OverlayHost](services.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
