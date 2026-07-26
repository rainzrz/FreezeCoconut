<p align="center">
  <b>OverlayWindow</b>
</p>
<p align="center">
  A janela transparente que fica por cima do jogo e onde tudo é desenhado.
</p>

<br>

## <img src="https://api.iconify.design/lucide/monitor.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Cria uma janela sem bordas, transparente e que deixa o clique passar direto para o jogo. Inicializa o Direct2D para desenhar nela, sincroniza posição e tamanho com a janela do CS2 e registra as teclas globais fixas e as customizáveis. É a superfície onde a [EspScene](esp-scene.md) pinta cada frame.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Rendering/OverlayWindow.cs` | A janela, o Direct2D e as hotkeys nativas |

<br>

## <img src="https://api.iconify.design/lucide/ghost.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Janela click-through

A janela combina alguns estilos do Windows para ser invisível ao mouse e ficar sempre no topo.

| Estilo | Efeito |
|---|---|
| Layered | Permite transparência por cor-chave |
| Transparent | O clique atravessa para a janela de baixo |
| Toolwindow | Não aparece na barra de tarefas nem no alt-tab |
| Topmost | Fica acima das outras janelas |

A cor preta é tratada como transparente, então tudo que não é desenhado deixa o jogo aparecer. Um tratamento extra de mensagem garante que qualquer teste de clique retorne transparente.

<br>

## <img src="https://api.iconify.design/lucide/paintbrush.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Direct2D

Na criação do handle, a janela monta o alvo de render do Direct2D com antialiasing e um cache de recursos. O ciclo de desenho tem três partes:

| Método | O que faz |
|---|---|
| `BeginFrame` | Começa o desenho e limpa a tela para transparente |
| A cena desenha | A [EspScene](esp-scene.md) pinta jogadores, radar e bomba |
| `EndFrame` | Desenha o HUD de ajuda e finaliza |

Os recursos reutilizáveis, como pincéis por cor e formatos de texto, ficam em [D2DResources](utils.md) para não serem recriados a cada frame.

<br>

## <img src="https://api.iconify.design/lucide/move.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Sincronização com o jogo

Os métodos `SyncSize` e `SyncPosition` alinham a janela do overlay com a do CS2. São chamados periodicamente pelo [OverlayHost](services.md) e sabem lidar com chamadas vindas de outra thread. Posições típicas de janela minimizada são ignoradas para o overlay não sumir para fora da tela.

<br>

## <img src="https://api.iconify.design/lucide/keyboard.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Hotkeys

A janela registra duas teclas fixas e serve de anfitriã para as customizáveis.

| Tecla | Ação |
|---|---|
| F5 | Liga e desliga o overlay |
| F6 | Dispara o fechamento do app |
| Ids dinâmicos | Encaminhados ao [HotkeyService](hotkeys.md) |

As teclas customizáveis são registradas com identificadores próprios. Quando uma delas é pressionada, a janela apenas avisa o serviço de hotkeys, que decide o que fazer. Assim a janela não precisa conhecer as ações.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Desenha com | [D2DResources](utils.md), [MathUtil](utils.md) |
| É pintada por | [EspScene](esp-scene.md) |
| É dirigida por | [OverlayHost](services.md) |
| Encaminha teclas para | [HotkeyService](hotkeys.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
