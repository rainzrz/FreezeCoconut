<p align="center">
  <b>FreezeCoconut - CS2 External Overlay</b>
</p>
<p align="center">
  Overlay externo para CS2 desenvolvido em C# com Direct2D, leitura de memória via RPM e offsets atualizados automaticamente.
</p>

<div align="center">
  <img src="https://img.shields.io/badge/Platform-Windows-10B981?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/Language-C%23-10B981?style=for-the-badge&logo=dotnet&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/Renderer-Direct2D-10B981?style=for-the-badge&logo=microsoft&logoColor=white" alt="Direct2D" />
  <img src="https://img.shields.io/badge/Game-CS2-10B981?style=for-the-badge&logo=steam&logoColor=white" alt="CS2" />
</div>

> **Aviso:** Este projeto foi desenvolvido **exclusivamente para fins educacionais e de estudo**. O objetivo é aprender sobre leitura de memória de processos, renderização com Direct2D e arquitetura de overlays em C#. 

<br>

## <img src="https://api.iconify.design/lucide/crosshair.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Sobre o Projeto

FreezeCoconut é um overlay externo para Counter-Strike 2, desenvolvido em C# com .NET 10. Lê a memória do processo do jogo sem injeção, renderiza informações em tempo real sobre a janela do CS2 usando Direct2D e mantém os offsets atualizados automaticamente via GitHub. O painel de controle é uma UI web (React + Vite + Tailwind) hospedada no mesmo processo via WebView2.

- <img src="https://api.iconify.design/lucide/eye.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Overlay externo:** sem injeção de DLL, apenas leitura via ReadProcessMemory
- <img src="https://api.iconify.design/lucide/cpu.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Renderer:** Direct2D via SharpDX, janela transparente click-through sobre o jogo
- <img src="https://api.iconify.design/lucide/layout-dashboard.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Painel web:** React + Vite + Tailwind via WebView2, com tema de cor livre em tempo real
- <img src="https://api.iconify.design/lucide/users.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Entidades:** resolve controller→pawn, lê bones/skeleton, armadura e arma ativa
- <img src="https://api.iconify.design/lucide/refresh-cw.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Offsets:** atualizados automaticamente de fontes no GitHub a cada sessão

<p align="center"><img width="1600" height="899" alt="image" src="https://github.com/user-attachments/assets/fc709377-b5e9-4b8d-9bb2-ab4a70839592" /></p>

<br>

## <img src="https://api.iconify.design/lucide/layers.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquitetura

Arquitetura em camadas (`Core` / `Memory` / `Game` / `State` / `Rendering` / `Services` / `Bridge` / `Views`), com `OverlaySettings` observável como fonte única de verdade e snapshots imutáveis entre a thread de leitura e a de render.

| Componente | Responsabilidade |
|---|---|
| `RpmProvider` | Leitura de memória via RPM (ReadProcessMemory) |
| `EntityReader` | Percorre entidades, resolve controller→pawn, lê bones, armadura, arma e bomba |
| `OffsetUpdater` | Busca offsets atualizados de múltiplas fontes no GitHub (a2x/cs2-dumper) |
| `GamePollingService` | Produz `GameSnapshot` imutáveis a cada frame |
| `OverlayWindow` | Janela transparente click-through, Direct2D, hotkeys globais |
| `EspScene` | Renderização: marcadores, HP/armadura, skeleton, box, radar, bomb timer |
| `HotkeyService` | Hotkeys globais customizáveis → ações no `OverlaySettings` |
| `PanelBridge` | Ponte postMessage entre o painel React (WebView2) e o estado nativo |
| `SettingsStore` / `ProfileStore` | Persistência de configurações e perfis (presets) |
| `panel-ui/` | Painel de controle em React + Vite + Tailwind (build → `WebUI/`) |

<img width="1919" height="1079" alt="image" src="https://github.com/user-attachments/assets/38128387-f374-432d-b4dd-f1a3a476b7e9" />

<br>

## <img src="https://api.iconify.design/lucide/zap.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Features

- <img src="https://api.iconify.design/lucide/box.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **ESP Players:** marcadores e box 2D (contorno/preenchido/cantos) com WorldToScreen
- <img src="https://api.iconify.design/lucide/bone.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Skeleton:** esqueleto do jogador lido dos bones (`CModelState`)
- <img src="https://api.iconify.design/lucide/heart-pulse.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **HP + armadura:** barra de vida com gradiente e texto, barra de armadura
- <img src="https://api.iconify.design/lucide/crosshair.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Arma ativa:** nome da arma que o inimigo carrega
- <img src="https://api.iconify.design/lucide/locate-fixed.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Mira assistida:** FOV (fixo, dinâmico ou curva perto/longe), suavização, hitbox única ou multi, sticky, apenas visíveis, círculo de FOV
- <img src="https://api.iconify.design/lucide/radar.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Radar 2D:** minimapa próprio no canto, rotacionado pela direção da câmera
- <img src="https://api.iconify.design/lucide/bomb.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Bomb timer:** cronômetro da C4 plantada (site, tempo, defuse)
- <img src="https://api.iconify.design/lucide/eye-off.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Fade por distância:** opacidade cai suavemente com a distância
- <img src="https://api.iconify.design/lucide/keyboard.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Hotkeys customizáveis:** teclas globais para toggles e ajuste de valores
- <img src="https://api.iconify.design/lucide/bookmark.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Perfis:** salvar/aplicar presets de configuração
- <img src="https://api.iconify.design/lucide/palette.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Tema livre:** escolha uma cor de acento e todo o painel muda em tempo real

<p align="center"><img width="1600" height="900" alt="image" src="https://github.com/user-attachments/assets/75033ddf-84ea-4790-b39f-dff6fd4645ab" /></p>

<br>

## <img src="https://api.iconify.design/lucide/package.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Dependências

- **.NET 10** (net10.0-windows) — WPF + WinForms
- **SharpDX** — Direct2D, DXGI, Direct3D11
- **WebView2** — host do painel web dentro do processo .NET
- **React + Vite + Tailwind + Framer Motion** — painel de controle (em `panel-ui/`)
- **System.Text.Json** — parsing de offsets e persistência de configurações

> O painel React é buildado para `FreezeCoconut/WebUI/` (já commitado), então **o `.exe` roda sem exigir Node** na máquina do usuário final. Node só é necessário para rebuildar o painel a partir do código-fonte em `panel-ui/`.

<br>

## <img src="https://api.iconify.design/lucide/play.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Como Usar

1. Abra o CS2
2. Execute `FreezeCoconut.exe` como administrador
3. O overlay carrega, o painel de controle abre e os offsets são atualizados automaticamente
4. **F5** — toggle do overlay on/off
5. **F6** — fecha o overlay e o processo (fechar o painel também encerra tudo)

**Hotkeys padrão** (todas editáveis no painel): **F7** skeleton · **F8** box · **F9** radar · **F10** modo limpo · **F11** próximo perfil · **+/−** ajusta a distância. No painel você pode remapear as teclas e escolher a ação (toggles ou ajuste de valores).

> Os offsets são buscados de repositórios públicos no GitHub e armazenados em cache local. Em caso de atualização do jogo, reinicie o overlay.

<br>

## <img src="https://api.iconify.design/lucide/book-open.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Documentação

Documentação modular em [`docs/`](docs/README.md), um arquivo por componente. Comece pela [arquitetura](docs/arquitetura.md) para a visão geral das camadas e do fluxo de dados.

| Área | Documentos |
|---|---|
| Memória | [memory](docs/memory.md), [offsets](docs/offsets.md), [entity-reader](docs/entity-reader.md), [snapshots](docs/snapshots.md) |
| Mira | [aim-assist](docs/aim-assist.md) |
| Renderização | [overlay-window](docs/overlay-window.md), [esp-scene](docs/esp-scene.md), [utils](docs/utils.md) |
| Estado | [settings](docs/settings.md), [hotkeys](docs/hotkeys.md), [profiles](docs/profiles.md), [services](docs/services.md) |
| Painel | [panel-bridge](docs/panel-bridge.md), [panel-ui](docs/panel-ui.md) |
| Geral | [arquitetura](docs/arquitetura.md), [ciclo-de-vida](docs/ciclo-de-vida.md) |

<br>

## <img src="https://api.iconify.design/lucide/settings.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Build

```bash
git clone https://github.com/rainzrz/FreezeCoconut
cd FreezeCoconut
dotnet build
```

Requer Visual Studio 2022+ ou .NET 10 SDK. Execute com permissões de administrador para leitura de memória.

O `dotnet build` também rebuilda o painel React automaticamente (via target MSBuild) **se o Node estiver instalado**; caso contrário, usa o `WebUI/` já commitado. Para rebuildar o painel manualmente:

```bash
cd panel-ui
npm install
npm run build   # gera os assets em ../FreezeCoconut/WebUI/
```

### Modo desenvolvimento (recarga em tempo real)

Rode `dev.bat` (pede administrador, como o `run.bat`). Ele abre o Vite numa janela e o app via `dotnet watch` em outra:

| Você edita | O que acontece |
|---|---|
| `panel-ui/src/**` (.tsx, .css) | O painel atualiza na hora (HMR do Vite), sem rebuild e sem perder o estado do app |
| Corpo de método em `.cs` (ex.: `EspScene.Draw`) | Hot Reload aplica no processo vivo; o overlay já desenha com o código novo no próximo frame |
| Mudança estrutural em `.cs` (campo, propriedade, assinatura nova) | O app reinicia sozinho (`DOTNET_WATCH_RESTART_ON_RUDE_EDIT=1`) |

No modo dev o painel aceita F12 e "Inspecionar" (DevTools). As variáveis que o script define: `FC_DEV=1` (pula o `npm run build` no build C#) e `FC_DEV_URL` (URL do Vite; só loopback é aceito).

<br>

<p align="center">
  <sub>Feito com <img src="https://api.iconify.design/lucide/heart.svg?color=%2310B981" width="12" height="12" style="vertical-align: middle;"> por rainzrz</sub>
</p>
