<p align="center">
  <b>Hotkeys</b>
</p>
<p align="center">
  Teclas globais customizáveis que controlam o overlay, com toggles e ajuste de valores.
</p>

<br>

## <img src="https://api.iconify.design/lucide/keyboard.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Permite ligar ou desligar recursos e ajustar valores por teclas globais, que funcionam mesmo com o jogo em foco. Cada vínculo associa uma tecla a uma ação. O usuário pode remapear tudo pelo painel. As ações são aplicadas diretamente no objeto de configuração, então o efeito é imediato no próximo frame.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/State/Hotkeys.cs` | Ações, vínculo e conjunto default |
| `FreezeCoconut/Services/HotkeyService.cs` | Registra as teclas e aplica as ações |

<br>

## <img src="https://api.iconify.design/lucide/list-checks.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Ações

As ações se dividem em dois tipos.

| Tipo | Exemplos |
|---|---|
| Toggle | Overlay, inimigos, aliados, skeleton, box, radar, nome, arma, fade, modo limpo |
| Ajuste de valor | Distância mais e menos, tamanho mais e menos, opacidade mais e menos |
| Especial | Próximo perfil |

Os ajustes de valor respeitam os limites definidos nas configurações, então não passam do mínimo nem do máximo.

<br>

## <img src="https://api.iconify.design/lucide/keyboard.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> HotkeyBinding

Um vínculo guarda a tecla, a ação e se está ativo. É observável e é salvo junto das configurações, então os mapeamentos sobrevivem entre sessões. Desativar um vínculo o mantém na lista sem removê-lo.

O conjunto default cobre teclas de função e os sinais de mais e menos, servindo de ponto de partida quando não há nada salvo.

<br>

## <img src="https://api.iconify.design/lucide/cog.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> HotkeyService

Faz a ponte entre as teclas do sistema e as ações no estado.

| Responsabilidade | Detalhe |
|---|---|
| Registrar | Pede à [OverlayWindow](overlay-window.md) para registrar cada vínculo ativo com um id próprio |
| Re-registrar | Refaz o registro quando a lista de vínculos muda |
| Aplicar | Ao receber o aviso de tecla pressionada, executa a ação correspondente |
| Delegar perfil | A ação de próximo perfil dispara um evento tratado no composition root |

O serviço usa identificadores a partir de um valor base para não conflitar com as teclas fixas F5 e F6. As teclas customizáveis são registradas na mesma janela do overlay, que já possui o laço de mensagens necessário.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Registra teclas na | [OverlayWindow](overlay-window.md) |
| Aplica ações em | [OverlaySettings](settings.md) |
| Dispara troca de | [ProfileStore](profiles.md) |
| É configurado pela | [panel-ui](panel-ui.md) via [PanelBridge](panel-bridge.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
