<p align="center">
  <b>FreezeCoconut - Documentação</b>
</p>
<p align="center">
  Documentação modular do projeto. Cada componente do código tem um arquivo próprio, explicando o que faz, como funciona e como se conecta ao resto.
</p>

<div align="center">
  <img src="https://img.shields.io/badge/Docs-Modular-10B981?style=for-the-badge&logo=readthedocs&logoColor=white" alt="Docs" />
  <img src="https://img.shields.io/badge/Language-C%23-10B981?style=for-the-badge&logo=dotnet&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/Panel-React-10B981?style=for-the-badge&logo=react&logoColor=white" alt="React" />
</div>

> **Aviso:** projeto educacional. O foco desta documentação é explicar leitura de memória de processos, renderização com Direct2D e arquitetura de overlays. Nada aqui escreve na memória do jogo.

<br>

## <img src="https://api.iconify.design/lucide/compass.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Por onde começar

Se é a primeira vez, leia nesta ordem:

1. [Arquitetura](arquitetura.md), a visão geral das camadas e do fluxo de dados
2. [Camada de memória](memory.md), como o app lê o processo do CS2
3. [Offsets](offsets.md), como os endereços dos campos são descobertos
4. [EntityReader](entity-reader.md), como jogadores, bones, armas e a bomba são lidos
5. [EspScene](esp-scene.md), como tudo isso vira desenho na tela

<br>

## <img src="https://api.iconify.design/lucide/folder-tree.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Índice

### Visão geral

| Documento | Assunto |
|---|---|
| [arquitetura.md](arquitetura.md) | Camadas, namespaces, fluxo de dados por frame |
| [ciclo-de-vida.md](ciclo-de-vida.md) | Composition root (`App`), inicialização e encerramento |

### Leitura de memória

| Documento | Assunto |
|---|---|
| [memory.md](memory.md) | `IDataProvider`, `RpmProvider`, `GameMemory` |
| [offsets.md](offsets.md) | `OffsetUpdater`, `WeaponNames` |
| [entity-reader.md](entity-reader.md) | `EntityReader`, bones, armadura, arma, bomba |
| [snapshots.md](snapshots.md) | `PlayerSnapshot`, `BombSnapshot`, `GameSnapshot` |

### Renderização

| Documento | Assunto |
|---|---|
| [overlay-window.md](overlay-window.md) | `OverlayWindow`, janela transparente, Direct2D, hotkeys nativas |
| [aim-assist.md](aim-assist.md) | `AimAssistService`, `AimMath`: alvo, FOV, suavização, visibilidade, o que falta medir |
| [esp-scene.md](esp-scene.md) | `EspScene`, HP, armadura, arma, skeleton, box, radar, bomb timer, fade |
| [utils.md](utils.md) | `MathUtil` (WorldToScreen), `D2DResources`, `CrashLog` |

### Estado e controle

| Documento | Assunto |
|---|---|
| [settings.md](settings.md) | `OverlaySettings`, `ColorPreset`, `SettingsStore` |
| [hotkeys.md](hotkeys.md) | `HotkeyService`, `HotkeyBinding`, `HotkeyAction` |
| [profiles.md](profiles.md) | `ProfileStore`, presets de configuração |
| [services.md](services.md) | `GamePollingService`, `OverlayHost` |

### Painel de controle (UI web)

| Documento | Assunto |
|---|---|
| [panel-bridge.md](panel-bridge.md) | `PanelBridge`, protocolo postMessage, `ControlPanelWindow` |
| [panel-ui.md](panel-ui.md) | Projeto React (`panel-ui/`), tema livre, cards, build |

### Engenharia reversa do CS2

| Documento | Assunto |
|---|---|
| [re/README.md](re/README.md) | Base de conhecimento: build analisada, método, status |
| [re/offsets-verificados.md](re/offsets-verificados.md) | Globais e campos medidos nesta build vs. a2x vs. defaults |
| [re/bugs-e-pendencias.md](re/bugs-e-pendencias.md) | Bugs do overlay achados pela análise e questões em aberto |

<br>

## <img src="https://api.iconify.design/lucide/book-open.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Convenções

Cada documento segue a mesma estrutura:

| Seção | Conteúdo |
|---|---|
| Cabeçalho | Nome do componente e resumo de uma linha |
| O que faz | Responsabilidade em linguagem simples |
| Arquivos | Caminhos relativos à raiz do repositório |
| Como funciona | Passo a passo do comportamento |
| Conexões | Quais outros componentes usa ou é usado por |

Os links entre documentos são relativos, então a navegação funciona tanto no GitHub quanto localmente.

<br>

<p align="center">
  <sub>Voltar ao <a href="../README.md">README principal</a></sub>
</p>
