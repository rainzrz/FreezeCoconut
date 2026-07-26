<p align="center">
  <b>Serviços</b>
</p>
<p align="center">
  Quem orquestra: lê a memória a cada frame e dirige o laço de render.
</p>

<br>

## <img src="https://api.iconify.design/lucide/orbit.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Os serviços ficam entre a leitura de baixo nível e o desenho. Um produz os snapshots a partir da memória; o outro roda o laço que, a cada frame, pede um snapshot, sincroniza a janela e manda a cena desenhar. Nenhum dos dois conhece a UI.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Services/GamePollingService.cs` | Produz snapshots do jogo |
| `FreezeCoconut/Services/OverlayHost.cs` | Roda o laço de render em thread própria |

<br>

## <img src="https://api.iconify.design/lucide/scan.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> GamePollingService

Encapsula a leitura de uma frame completa. Ao ser chamado, lê a matriz de visão, os jogadores, a bomba e o tempo do servidor, e devolve um [GameSnapshot](snapshots.md). Se não estiver conectado ao jogo, devolve um snapshot vazio, para o render nunca receber nulo. Também expõe o anexar e o desanexar da memória.

<br>

## <img src="https://api.iconify.design/lucide/play-circle.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> OverlayHost

Dirige o laço de render numa thread de fundo, separada das interfaces.

| Fase | O que acontece |
|---|---|
| Espera | Aguarda a janela pronta e os offsets carregados antes de começar |
| Sincroniza | A cada poucos segundos, alinha tamanho e posição com o jogo |
| Desenha | Pede o snapshot, abre a frame, chama a cena, fecha a frame |
| Protege | Envolve o laço num tratamento que registra falhas sem derrubar tudo |

Esperar os offsets antes da primeira leitura evita uma corrida em que o render tentaria ler entidades com endereços ainda não carregados. O tratamento de erro do laço grava a falha via [CrashLog](utils.md) e continua, para um tropeço momentâneo não encerrar o overlay.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Lê via | [GamePollingService](services.md) usa [EntityReader](entity-reader.md) e [GameMemory](memory.md) |
| Espera | [OffsetUpdater](offsets.md) |
| Dirige | [OverlayWindow](overlay-window.md) e [EspScene](esp-scene.md) |
| Lê configurações de | [OverlaySettings](settings.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
