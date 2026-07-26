<p align="center">
  <b>Snapshots</b>
</p>
<p align="center">
  Os objetos imutáveis que carregam o estado de um frame da thread de leitura para a de render.
</p>

<br>

## <img src="https://api.iconify.design/lucide/camera.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Um snapshot é uma fotografia do jogo num instante. Como são registros imutáveis, uma thread pode montá-los enquanto outra os lê, sem risco de corromper dados no meio do caminho. É a fronteira segura entre quem lê a memória e quem desenha.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Core/Snapshots.cs` | Define os três registros de snapshot |

<br>

## <img src="https://api.iconify.design/lucide/user.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> PlayerSnapshot

Estado de um jogador na frame.

| Campo | Significado |
|---|---|
| `Name` | Nome do jogador |
| `Origin` | Posição dos pés no mundo |
| `HeadPos` | Posição da cabeça (origem mais uma folga vertical) |
| `Health` | Vida atual |
| `Armor` | Armadura atual |
| `Weapon` | Nome da arma equipada, ou vazio |
| `Team` | Time (CT ou TR) |
| `IsAlive` | Se está vivo |
| `Bones` | Posições dos bones para o esqueleto |

<br>

## <img src="https://api.iconify.design/lucide/bomb.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> BombSnapshot

Estado da bomba plantada. É nulo quando não há bomba armada.

| Campo | Significado |
|---|---|
| `BlowTime` | Instante absoluto em que a bomba explode |
| `TimerLength` | Duração total do timer, para calcular a fração restante |
| `Site` | Bombsite A ou B |
| `BeingDefused` | Se alguém está desarmando |
| `DefuseEnd` | Instante absoluto em que o defuse termina |
| `DefuseLength` | Duração total do defuse |

O tempo é guardado como instante absoluto, não como segundos restantes. Quem transforma em contagem regressiva é a [EspScene](esp-scene.md), subtraindo o tempo atual do servidor.

<br>

## <img src="https://api.iconify.design/lucide/globe.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> GameSnapshot

Estado do jogo inteiro na frame. É o objeto que o polling entrega ao host.

| Campo | Significado |
|---|---|
| `Players` | Lista de jogadores |
| `ViewMatrix` | Matriz usada para projetar mundo em tela |
| `LocalPlayerPos` | Posição do jogador local (referência de distância e radar) |
| `LocalTeam` | Time do jogador local (define quem é inimigo) |
| `IsAttached` | Se o app está conectado ao jogo |
| `Bomb` | A bomba, se houver |
| `CurTime` | Tempo atual do servidor |

Há um `GameSnapshot.Empty` usado quando não há conexão, para o render nunca receber nulo.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| São produzidos por | [EntityReader](entity-reader.md), [GamePollingService](services.md) |
| São consumidos por | [EspScene](esp-scene.md) via [OverlayHost](services.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
