<p align="center">
  <b>PanelBridge</b>
</p>
<p align="center">
  A ponte que liga o painel web ao estado nativo, nos dois sentidos.
</p>

<br>

## <img src="https://api.iconify.design/lucide/arrow-left-right.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

O painel é uma página web hospedada dentro do processo. A ponte troca mensagens entre essa página e o objeto de configuração em C#. Quando o usuário mexe num controle, a mensagem chega e vira uma escrita no estado. Quando o estado muda por outra via, a mudança é empurrada de volta para a página refletir. Também trata comandos de perfis e hotkeys e envia linhas de log.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Bridge/PanelBridge.cs` | A ponte de mensagens |
| `FreezeCoconut/Views/ControlPanelWindow.xaml.cs` | Janela que hospeda o WebView2 e cria a ponte |

<br>

## <img src="https://api.iconify.design/lucide/window.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> ControlPanelWindow

Janela host do painel. Tem uma barra de título fina para arrastar, minimizar, maximizar e fechar, e um WebView2 ocupando o resto. No carregamento, ela aponta um host virtual para a pasta com o painel buildado e navega até ele. É aqui que a ponte é criada, ligando o WebView2 ao estado e aos perfis.

Fechar esta janela encerra o app inteiro, incluindo o overlay. O detalhe de ciclo de vida está em [ciclo-de-vida.md](ciclo-de-vida.md).

<br>

## <img src="https://api.iconify.design/lucide/messages-square.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Protocolo de mensagens

A comunicação é por troca de mensagens com um campo de tipo.

Da página para o C#:

| Tipo | Significado |
|---|---|
| ready | A página montou, peça o estado inicial |
| set | Mudar uma configuração pelo nome |
| profileSave, profileApply, profileDelete | Comandos de perfil |
| hotkeySet | Substituir a lista de hotkeys |

Do C# para a página:

| Tipo | Significado |
|---|---|
| state | Estado completo mais os metadados |
| patch | Uma única propriedade mudou |
| profiles | Lista atualizada de perfis |
| log | Uma linha de log |

<br>

## <img src="https://api.iconify.design/lucide/shield-check.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Segurança e laços

Duas proteções importam.

| Proteção | Motivo |
|---|---|
| Lista de chaves permitidas | Só nomes conhecidos viram escrita no estado, o resto é ignorado |
| Trava de eco | Mudança vinda da página não é reenviada de volta, evitando laço infinito |

Quando a página envia uma mudança, a ponte marca que está aplicando algo da página, escreve no estado e destrava. Como a notificação de mudança dispara nesse meio, a trava impede que ela seja empurrada de volta à página que acabou de originá-la.

<br>

## <img src="https://api.iconify.design/lucide/package.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Metadados

No estado inicial, a ponte manda além dos valores os metadados que a página precisa para montar os controles sem valores fixos: nomes dos marcadores, nomes dos estilos de box, rótulos das ações de hotkey, a paleta de cores e os limites de cada slider.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Lê e escreve | [OverlaySettings](settings.md) |
| Comanda | [ProfileStore](profiles.md) |
| Conversa com | [panel-ui](panel-ui.md) |
| É hospedada por | `ControlPanelWindow` |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
