<p align="center">
  <b>Arquitetura</b>
</p>
<p align="center">
  Visão geral das camadas, dos namespaces e do fluxo de dados de cada frame.
</p>

<br>

## <img src="https://api.iconify.design/lucide/layers.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

A arquitetura separa quem lê a memória, quem guarda o estado, quem desenha e quem controla. Cada camada só conhece a de baixo por uma interface, então dá para trocar uma implementação sem tocar nas outras. O estado de configuração é observável e serve como fonte única de verdade: a UI escreve nele e o loop de render lê dele, sem polling.

<br>

## <img src="https://api.iconify.design/lucide/folder.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Namespaces

| Namespace | Papel | Documento |
|---|---|---|
| `Core` | Tipos compartilhados: snapshots imutáveis, matemática, log de crash | [snapshots.md](snapshots.md), [utils.md](utils.md) |
| `Memory` | Leitura bruta do processo do jogo | [memory.md](memory.md) |
| `Game` | Offsets e interpretação das estruturas do CS2 | [offsets.md](offsets.md), [entity-reader.md](entity-reader.md) |
| `State` | Configurações observáveis, cores, hotkeys, perfis, persistência | [settings.md](settings.md), [hotkeys.md](hotkeys.md), [profiles.md](profiles.md) |
| `Rendering` | Janela do overlay, recursos Direct2D, cena ESP | [overlay-window.md](overlay-window.md), [esp-scene.md](esp-scene.md) |
| `Services` | Orquestração: polling da memória e loop de render | [services.md](services.md) |
| `Bridge` | Ponte entre o painel web e o estado nativo | [panel-bridge.md](panel-bridge.md) |
| `Views` | Janela host do painel (WebView2) | [panel-bridge.md](panel-bridge.md) |
| `panel-ui/` | Código-fonte React do painel | [panel-ui.md](panel-ui.md) |

<br>

## <img src="https://api.iconify.design/lucide/git-fork.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Regra de dependência

As setas apontam sempre para baixo. Uma camada nunca conhece quem está acima dela.

```
Views / Bridge / panel-ui        (apresentação)
        |
      State                      (fonte de verdade: OverlaySettings)
        |
     Services                    (polling + host de render)
      /    \
Rendering   Game                 (desenho)   (leitura de estruturas)
                \
               Memory            (RPM)
                \
                Core             (tipos e utilidades comuns)
```

`OverlaySettings` fica no meio de tudo porque tanto a apresentação (que a edita) quanto o render (que a lê) dependem dela, mas ela não depende de nenhum dos dois.

<br>

## <img src="https://api.iconify.design/lucide/repeat.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Fluxo de um frame

O ciclo abaixo roda em uma thread própria, dezenas de vezes por segundo, desacoplado das UIs.

| Passo | Componente | Ação |
|---|---|---|
| 1 | [OverlayHost](services.md) | A cada frame, pede um snapshot ao polling |
| 2 | [GamePollingService](services.md) | Lê a memória e monta um `GameSnapshot` imutável |
| 3 | [GameMemory](memory.md) | Lê a ViewMatrix do jogo |
| 4 | [EntityReader](entity-reader.md) | Percorre entidades, resolve jogadores, bones, armadura, arma e a bomba |
| 5 | [OverlayHost](services.md) | Passa o snapshot e as configurações para a cena |
| 6 | [EspScene](esp-scene.md) | Projeta as posições e desenha tudo com Direct2D |

O snapshot ser imutável é o que torna isso seguro entre threads: a thread de leitura produz um objeto novo, a de render consome, e nenhuma das duas altera o objeto da outra.

<br>

## <img src="https://api.iconify.design/lucide/arrow-left-right.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Fluxo de configuração

Diferente do fluxo de frame, este é orientado a eventos.

| Passo | Componente | Ação |
|---|---|---|
| 1 | [panel-ui](panel-ui.md) | Usuário mexe num controle, envia mensagem via postMessage |
| 2 | [PanelBridge](panel-bridge.md) | Recebe a mensagem e escreve a propriedade em `OverlaySettings` |
| 3 | [OverlaySettings](settings.md) | Dispara `PropertyChanged` |
| 4 | [SettingsStore](settings.md) | Ouve a mudança e persiste em disco (debounced) |
| 5 | [EspScene](esp-scene.md) | No próximo frame, já lê o valor novo |

A mesma propriedade pode ser alterada por uma [hotkey](hotkeys.md), e o caminho é o mesmo a partir do passo 3.

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
