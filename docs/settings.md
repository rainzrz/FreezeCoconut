<p align="center">
  <b>Settings</b>
</p>
<p align="center">
  O estado de configuração observável, as cores e a persistência em disco.
</p>

<br>

## <img src="https://api.iconify.design/lucide/sliders-horizontal.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Guarda todas as preferências do usuário num único objeto observável. Quando qualquer propriedade muda, ela avisa quem estiver ouvindo. O render lê esse objeto direto a cada frame e a persistência o salva em disco. É a fonte única de verdade da configuração.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/State/OverlaySettings.cs` | Todas as configurações observáveis |
| `FreezeCoconut/State/ObservableObject.cs` | Base que dispara notificação de mudança |
| `FreezeCoconut/State/ColorPreset.cs` | Paleta de cores fixas |
| `FreezeCoconut/State/SettingsStore.cs` | Carrega e salva em disco |

<br>

## <img src="https://api.iconify.design/lucide/bell.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> ObservableObject

Classe base que implementa a notificação de mudança de propriedade. O método auxiliar só dispara o aviso quando o valor realmente muda, evitando trabalho à toa. Toda configuração observável herda daqui.

<br>

## <img src="https://api.iconify.design/lucide/settings-2.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> OverlaySettings

Reúne as preferências em grupos.

| Grupo | Exemplos |
|---|---|
| Visibilidade | Overlay, inimigos, aliados |
| Informações | Marcador, HP, armadura, nome, arma, distância, skeleton, box, bomb timer |
| Aparência | Tipo de marcador, tamanho, opacidade, cores |
| Alcance | Distância mínima e máxima, fade por distância |
| Radar | Ligar, tamanho, zoom |
| Box | Estilo e cor |
| Tema | Cor de acento do painel |
| Hotkeys | Lista de vínculos tecla para ação |
| Modo limpo | Estado efêmero que esconde tudo |

Algumas propriedades derivam cores prontas para o render a partir do índice na paleta e da opacidade atual. Quando a opacidade muda, essas cores derivadas são notificadas junto. O modo limpo é marcado para não ser salvo, pois é um estado momentâneo.

<br>

## <img src="https://api.iconify.design/lucide/palette.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> ColorPreset

Define a paleta como uma lista de cores nomeadas em formato normalizado, independente de biblioteca. Cada camada converte para o seu tipo próprio, seja o do render ou o do painel. Um acesso por índice com trava evita estouro quando o índice salvo é inválido.

<br>

## <img src="https://api.iconify.design/lucide/save.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> SettingsStore

Cuida da persistência num arquivo JSON na pasta de dados do usuário.

| Responsabilidade | Detalhe |
|---|---|
| Carregar | Lê o arquivo no início, ou cria os defaults |
| Auto-salvar | Ouve as mudanças e agenda a gravação |
| Debounce | Espera as mudanças pararem antes de gravar, evitando I/O a cada tique de slider |

Por ouvir a notificação de mudança do próprio objeto de configuração, o salvamento é automático: nenhuma outra parte do código precisa pedir para salvar.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| É lido por | [EspScene](esp-scene.md) |
| É escrito por | [PanelBridge](panel-bridge.md), [HotkeyService](hotkeys.md) |
| É copiado por | [ProfileStore](profiles.md) |
| É persistido por | `SettingsStore` |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
