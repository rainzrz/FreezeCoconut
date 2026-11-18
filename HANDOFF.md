# HANDOFF — 2026-11-18

## Pedidos desta sessão

1. Painel: preview 3D do boneco com o ESP (feito), modo dev com recarga ao vivo (feito), layout responsivo / rolagem única / header e footer / cards recolhidos (feito), pacote de UX — tokens claro/escuro, carrossel, modais/drawer/dropdown com blur, header glass, skeleton/toasts/empty states, Ctrl+K, tooltips, tabs, input flutuante com validação, foco por teclado, focus trap (feito).
2. Análise profunda do CS2 com o REA, documentada para sessões futuras, **sem modificar o jogo** (primeira etapa feita — ver `docs/re/`).

## Estado

| Frente | Estado | Verificação |
|---|---|---|
| Painel (`panel-ui/`) | Completo | `tsc` 0, `npm run build` 0, `dotnet build -c Release` 0 (0 avisos), screenshots e roteiro CDP no Edge headless. **Não verificado dentro do app WebView2.** |
| ESC com overlay aberto | Implementado (`uiOverlay` → `PanelBridge.PageOverlayOpen`) | Não testado no WPF real |
| Engenharia reversa | Etapa 1 completa: globais, entity system, projeção, C4, GlobalVars, 17/23 campos de classe | Estática; nada testado em runtime |

## Achados principais (detalhes em `docs/re/`)

Build analisada: CS2 1.41.9.8, ClientVersion 2000946, `client.dll` SHA-256 `39de4a6d…7d21c7d`.

1. **Todos os globais mudaram** desde o JSON do a2x que o app baixa (build 14197). Ex.: `dwEntityList` agora `0x270C680`. Tabela: `docs/re/offsets-verificados.md`.
2. **Bug**: `ReadActiveWeapon` lê `pawn + 0x60`; o certo é `pawn → m_pWeaponServices (0x12F0) → +0x60`.
3. **Bug**: `ReadBomb` trata `dwPlantedC4` como `CUtlVector`; é ponteiro direto para a `C_PlantedC4` (lista ligada, next `+0x1280`).
4. **Bug**: curtime é `CGlobalVarsBase + 0x30`, não `0x34` (0x34 é frametime).
5. Campos de classe recuperados (17) são iguais ao a2x 14197.

Nenhum bug foi corrigido no código: a etapa pedida era só estudo. Correções sugeridas em `docs/re/bugs-e-pendencias.md`.

## Arquivos

- Painel: `panel-ui/src/**` (novos: `components/ui/{Overlay,Dropdown,Tooltip,Tabs,FloatingInput,EmptyState,Carousel}.tsx`, `features/{CommandPalette,LogDrawer}.tsx`, `features/preview/*`, `layout/*`; removido `features/LogCard.tsx`), `index.html`, `tailwind.config.js`, `src/index.css`.
- C#: `Bridge/PanelBridge.cs`, `Views/ControlPanelWindow.xaml.cs`, `FreezeCoconut.csproj` (`FC_DEV`).
- Dev: `dev.bat`, seção no `README.md`.
- RE: `docs/re/*.md`, `docs/re/evidence/*`, `tools/re/*`.

## Ambiente fora do repo

`C:\tools\ghidra_12.1.4_PUBLIC`, `C:\tools\node-v24.22.3-win-x64` (só para o REA), `C:\tools\rea` (rea-agents 6.9.0), `C:\tools\cs2-analysis` (binários congelados, projeto Ghidra **anotado** `ghidra\cs2_client.gpr`, Evidence completa). Reprodução: `docs/re/ferramentas.md`.

## Próximos passos verificáveis

1. Decidir se corrige os 4 bugs agora (mudança no `EntityReader`/`OffsetUpdater`). Teste: com uma partida aberta, ver nome de arma e bomb timer no overlay.
2. Confirmar em runtime: `client + 0x2223AD0` → `+0x30` cresce ~1,0/s; com bomba plantada, `ReadPtr(client + 0x24BD9E8)` aponta para entidade com `m_bBombTicking` (`+0x1288`) = 1.
3. RE etapa 2: Q2/Q3 de `docs/re/bugs-e-pendencias.md` (posição, bones, armadura) — são os campos que o overlay usa e que ainda não foram verificados nesta build.
