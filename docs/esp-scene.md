<p align="center">
  <b>EspScene</b>
</p>
<p align="center">
  Onde os dados viram desenho: marcadores, barras, esqueleto, box, radar e o timer da bomba.
</p>

<br>

## <img src="https://api.iconify.design/lucide/eye.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Recebe o snapshot do frame e as configurações, projeta as posições do mundo para a tela e desenha cada elemento habilitado. Não guarda estado próprio: tudo o que precisa vem por parâmetro, o que a torna simples de raciocinar e testar.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Rendering/EspScene.cs` | Toda a lógica de desenho da cena |

<br>

## <img src="https://api.iconify.design/lucide/workflow.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Laço principal

O método `Draw` decide o que aparece. Primeiro respeita os interruptores gerais, depois trata cada jogador e por fim os elementos de tela cheia.

| Etapa | Condição |
|---|---|
| Sai cedo | Se o overlay está desligado ou em modo limpo |
| Filtra jogador | Inimigo ou aliado, conforme os toggles |
| Filtra distância | Fora do alcance configurado, ignora |
| Calcula fade | Se o fade por distância está ligado |
| Desenha por jogador | Box, marcador com barras e nome, esqueleto |
| Desenha na tela | Radar e timer da bomba |

<br>

## <img src="https://api.iconify.design/lucide/circle-dot.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Por jogador

O bloco de cada jogador desenha, de cima para baixo, o que estiver habilitado.

| Elemento | Detalhe |
|---|---|
| Marcador | Círculo, cruz, losango ou quadrado, na cabeça |
| Barra de HP | Gradiente verde para vermelho conforme a vida, com o número ao lado |
| Barra de armadura | Barra azul logo abaixo do HP |
| Nome | Texto centralizado |
| Arma | Nome da arma equipada |
| Distância | Distância em metros |

<br>

## <img src="https://api.iconify.design/lucide/square.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Box 2D

O box projeta os pés e a cabeça, calcula a altura na tela e deriva uma largura proporcional. Tem três estilos.

| Estilo | Aparência |
|---|---|
| Contorno | Retângulo simples com borda |
| Preenchido | Retângulo translúcido com borda por cima |
| Cantos | Apenas as quatro quinas em L |

<br>

## <img src="https://api.iconify.design/lucide/bone.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Skeleton

Liga os bones em pares para formar o esqueleto: coluna, braços e pernas. Bones marcados como inválidos pelo [EntityReader](entity-reader.md) são pulados, então um bone ruim não gera linha fantasma. Cada ponto é projetado para a tela antes de traçar a linha.

<br>

## <img src="https://api.iconify.design/lucide/radar.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Radar 2D

Desenha um minimapa no canto. Para cada jogador, calcula a posição relativa ao jogador local, rotaciona pelo ângulo da câmera para que a frente fique sempre para cima, aplica o zoom configurado e recorta ao círculo do radar. O jogador local fica um ponto branco no centro.

| Ajuste | Efeito |
|---|---|
| Tamanho | Lado do radar em pixels |
| Zoom | Quantas unidades do jogo cabem em cada pixel |

<br>

## <img src="https://api.iconify.design/lucide/bomb.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Bomb timer

Aparece só quando há bomba armada no snapshot. Calcula os segundos restantes subtraindo o tempo do servidor do instante de explosão, e desenha uma barra que esvazia. Mostra o site e os segundos, e muda para azul quando alguém está desarmando.

<br>

## <img src="https://api.iconify.design/lucide/eye-off.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Fade por distância

Quando ligado, a opacidade de tudo que se refere a um jogador cai conforme ele fica mais longe, até um piso para nunca sumir de vez. É aplicado multiplicando a transparência de cada cor antes de desenhar.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Lê dados de | [Snapshots](snapshots.md) |
| Lê configurações de | [OverlaySettings](settings.md) |
| Projeta com | [MathUtil](utils.md) |
| Desenha na | [OverlayWindow](overlay-window.md) |
| É chamada por | [OverlayHost](services.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
