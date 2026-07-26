<p align="center">
  <b>Perfis</b>
</p>
<p align="center">
  Salvar e aplicar presets de configuração, cada um como uma fotografia completa das preferências.
</p>

<br>

## <img src="https://api.iconify.design/lucide/bookmark.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Um perfil é um conjunto nomeado de configurações. O usuário ajusta o overlay como quer, salva com um nome, e depois pode voltar a esse estado a qualquer momento. Útil para ter, por exemplo, um preset cheio de informação e outro mais limpo para tirar prints.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/State/ProfileStore.cs` | Salva, lista, aplica e remove perfis |

<br>

## <img src="https://api.iconify.design/lucide/folder.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Armazenamento

Cada perfil é um arquivo JSON numa subpasta dedicada dentro da pasta de dados do usuário. O nome do arquivo é o nome do perfil, com caracteres inválidos removidos. Listar os perfis é apenas listar os arquivos dessa pasta.

<br>

## <img src="https://api.iconify.design/lucide/list.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Operações

| Operação | O que faz |
|---|---|
| Salvar | Grava as configurações atuais como um novo perfil |
| Listar | Retorna os nomes dos perfis salvos, em ordem |
| Aplicar | Carrega um perfil e copia seus valores para o estado vivo |
| Remover | Apaga o arquivo do perfil |
| Próximo | Retorna o próximo perfil da lista, em ciclo |

O ponto importante de aplicar é que os valores são copiados para o mesmo objeto de configuração que já está em uso, propriedade por propriedade. Assim, cada mudança dispara a notificação normal, e a persistência e o painel reagem como reagiriam a qualquer edição manual. As hotkeys não entram no perfil, por serem globais.

<br>

## <img src="https://api.iconify.design/lucide/rotate-cw.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Ciclo por hotkey

A operação de próximo é o que a ação de próximo perfil das [hotkeys](hotkeys.md) usa. Ela pega o perfil seguinte ao atual e volta ao começo depois do último, permitindo alternar presets sem abrir o painel.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Copia valores para | [OverlaySettings](settings.md) |
| É acionado por | [PanelBridge](panel-bridge.md), [HotkeyService](hotkeys.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
