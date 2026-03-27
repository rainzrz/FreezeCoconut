<p align="center">
  <b>FreezeCoconut - CS2 External Overlay</b>
</p>
<p align="center">
  Overlay externo para CS2 desenvolvido em C# com Direct2D, leitura de memória via RPM e offsets atualizados automaticamente.
</p>

> **⚠️ Aviso:** Este projeto foi desenvolvido **exclusivamente para fins educacionais e de estudo**. O objetivo é aprender sobre leitura de memória de processos, renderização com Direct2D e arquitetura de overlays em C#. Não use em partidas online ou ambientes competitivos — viola os Termos de Serviço do CS2 e pode resultar em ban permanente.

<div align="center">
  <img src="https://img.shields.io/badge/Platform-Windows-10B981?style=for-the-badge&logo=windows&logoColor=white" alt="Windows" />
  <img src="https://img.shields.io/badge/Language-C%23-10B981?style=for-the-badge&logo=dotnet&logoColor=white" alt="C#" />
  <img src="https://img.shields.io/badge/Renderer-Direct2D-10B981?style=for-the-badge&logo=microsoft&logoColor=white" alt="Direct2D" />
  <img src="https://img.shields.io/badge/Game-CS2-10B981?style=for-the-badge&logo=steam&logoColor=white" alt="CS2" />
</div>

<br>

## <img src="https://api.iconify.design/lucide/crosshair.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Sobre o Projeto

FreezeCoconut é um overlay externo para Counter-Strike 2, desenvolvido em C# com .NET 10. Lê a memória do processo do jogo sem injeção, renderiza informações em tempo real sobre a janela do CS2 usando Direct2D e mantém os offsets atualizados automaticamente via GitHub.

- <img src="https://api.iconify.design/lucide/eye.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Overlay externo:** sem injeção de DLL, leitura via ReadProcessMemory
- <img src="https://api.iconify.design/lucide/cpu.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Renderer:** Direct2D via SharpDX, janela transparente sobre o jogo
- <img src="https://api.iconify.design/lucide/users.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Entidades:** lê até 64 jogadores, resolve controller→pawn, filtra por time
- <img src="https://api.iconify.design/lucide/refresh-cw.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Offsets:** atualizados automaticamente de fontes no GitHub a cada sessão

<p align="center"><img width="1600" height="899" alt="image" src="https://github.com/user-attachments/assets/fc709377-b5e9-4b8d-9bb2-ab4a70839592" /></p>

<br>

## <img src="https://api.iconify.design/lucide/layers.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquitetura

| Componente | Responsabilidade |
|---|---|
| `RpmProvider` | Leitura de memória via RPM (ReadProcessMemory) |
| `EntityReader` | Percorre a lista de entidades do CS2, stride 112 |
| `OffsetUpdater` | Busca offsets atualizados de múltiplas fontes no GitHub |
| `DirectXOverlay` | Janela transparente, Direct2D, WorldToScreen |
| `OverlayRenderer` | Lógica de renderização: ESP boxes, linhas, marcadores |
| `ControlPanel` | Interface WinForms de controle e configuração |
| `Settings` | Persistência de configurações do usuário |

<img width="1919" height="1079" alt="image" src="https://github.com/user-attachments/assets/38128387-f374-432d-b4dd-f1a3a476b7e9" />

<br>

## <img src="https://api.iconify.design/lucide/zap.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Features

- <img src="https://api.iconify.design/lucide/box.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **ESP Players:** boxes e marcadores nos inimigos com WorldToScreen
- <img src="https://api.iconify.design/lucide/shield.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Filtro de time:** renderiza apenas inimigos (team != localplayer)
- <img src="https://api.iconify.design/lucide/activity.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Async offsets:** atualização de offsets em background sem travar a UI
- <img src="https://api.iconify.design/lucide/keyboard.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Hotkeys:** F5 para toggle overlay, F6 para configurações rápidas
- <img src="https://api.iconify.design/lucide/monitor.svg?color=%2310B981" width="16" height="16" style="vertical-align: middle;"> **Overlay neon:** UI redesenhada com estética neon/dark

<p align="center"><img width="1600" height="900" alt="image" src="https://github.com/user-attachments/assets/75033ddf-84ea-4790-b39f-dff6fd4645ab" /></p>

<br>

## <img src="https://api.iconify.design/lucide/package.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Dependências

- **.NET 10** (net10.0-windows)
- **SharpDX** — Direct2D, DXGI, Direct3D11
- **Newtonsoft.Json** — parsing de offsets JSON

<br>

## <img src="https://api.iconify.design/lucide/play.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Como Usar

1. Abra o CS2
2. Execute `FreezeCoconut.exe` como administrador
3. O overlay carrega e os offsets são atualizados automaticamente
4. **F5** — toggle do overlay on/off
5. **F6** — abre o painel de configurações

> Os offsets são buscados de repositórios públicos no GitHub e armazenados em cache local. Em caso de atualização do jogo, reinicie o overlay.

<br>

## <img src="https://api.iconify.design/lucide/settings.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Build

```bash
git clone https://github.com/rainzrz/FreezeCoconut
cd FreezeCoconut
dotnet build
```

Requer Visual Studio 2022+ ou .NET 10 SDK. Execute com permissões de administrador para leitura de memória.

<br>

<p align="center">
  <sub>Feito com <img src="https://api.iconify.design/lucide/heart.svg?color=%2310B981" width="12" height="12" style="vertical-align: middle;"> por rainzrz</sub>
</p>
