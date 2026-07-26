<p align="center">
  <b>Utilidades</b>
</p>
<p align="center">
  Peças de apoio: projeção de mundo para tela, cache de recursos de desenho e log de crash.
</p>

<br>

## <img src="https://api.iconify.design/lucide/wrench.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Reúne três utilidades pequenas mas essenciais. Uma faz a matemática que transforma posição do mundo em pixel na tela. Outra guarda pincéis e formatos de texto do Direct2D para não recriá-los a cada frame. A terceira garante que nenhuma falha passe despercebida, gravando exceções em arquivo.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Core/MathUtil.cs` | Projeção e leitura da matriz |
| `FreezeCoconut/Rendering/D2DResources.cs` | Cache de pincéis e formatos de texto |
| `FreezeCoconut/Core/CrashLog.cs` | Grava exceções em arquivo |

<br>

## <img src="https://api.iconify.design/lucide/axis-3d.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> MathUtil

Contém a projeção de mundo para tela e a leitura da matriz de visão.

| Função | O que faz |
|---|---|
| WorldToScreen | Projeta um ponto do mundo em coordenadas de tela usando a matriz de visão |
| ReadMatrix | Converte os bytes lidos da memória em uma matriz |

A projeção retorna falso quando o ponto está atrás da câmera, e nesse caso nada é desenhado. Toda posição que aparece na tela, marcadores, bones, box e pontos do radar, passa por aqui.

<br>

## <img src="https://api.iconify.design/lucide/database.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> D2DResources

Cache de recursos do Direct2D vinculado ao alvo de render.

| Recurso | Uso |
|---|---|
| Pincéis por cor | Reutilizados por cor, em vez de criar um a cada desenho |
| Formato de texto | Textos gerais |
| Formato de HUD | Texto do canto de ajuda |
| Formato centralizado | Texto centralizado, como o do timer da bomba |

O cache de pincéis usa a cor como chave. Isso evita alocar objetos de desenho em cada frame, o que seria custoso dezenas de vezes por segundo.

<br>

## <img src="https://api.iconify.design/lucide/file-warning.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> CrashLog

Grava uma exceção com data e origem num arquivo ao lado do executável. É proposital que a própria gravação nunca lance erro: se falhar ao registrar, apenas segue, para não transformar um problema de log em um novo crash. É usado pelos tratadores globais de exceção e pelo laço de render, descritos em [ciclo-de-vida.md](ciclo-de-vida.md) e [services.md](services.md).

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| MathUtil é usado por | [EspScene](esp-scene.md), [GameMemory](memory.md) |
| D2DResources é usado por | [OverlayWindow](overlay-window.md), [EspScene](esp-scene.md) |
| CrashLog é usado por | [App](ciclo-de-vida.md), [OverlayHost](services.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
