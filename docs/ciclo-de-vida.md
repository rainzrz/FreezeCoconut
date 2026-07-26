<p align="center">
  <b>Ciclo de vida</b>
</p>
<p align="center">
  Como o app monta todas as peças na inicialização e como encerra tudo junto.
</p>

<br>

## <img src="https://api.iconify.design/lucide/power.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

A classe de aplicação é o composition root: o único lugar que conhece todas as camadas e as liga umas às outras. Ela cria o estado, a memória, a leitura, o overlay, as hotkeys, os perfis e o painel, instala os tratadores globais de erro e cuida do encerramento ordenado.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/App.xaml.cs` | Composição, inicialização e encerramento |
| `FreezeCoconut/Core/CrashLog.cs` | Destino dos erros não tratados |

<br>

## <img src="https://api.iconify.design/lucide/list-ordered.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Inicialização

A ordem de montagem segue as dependências, de baixo para cima.

| Passo | Ação |
|---|---|
| 1 | Instala os tratadores globais de exceção |
| 2 | Carrega as configurações e cria o store de perfis |
| 3 | Cria o painel, passando as configurações e os perfis |
| 4 | Monta memória, leitura e o serviço de polling |
| 5 | Atualiza os offsets em segundo plano |
| 6 | Descobre o tamanho da janela do CS2 |
| 7 | Cria o overlay, a cena e o host de render |
| 8 | Cria o serviço de hotkeys e liga a troca de perfil |
| 9 | Mostra o overlay e o painel |

A atualização de offsets roda em background para não travar a abertura. O registro das hotkeys acontece depois que o overlay tem janela, pois é nela que as teclas são registradas.

<br>

## <img src="https://api.iconify.design/lucide/shield-alert.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Tratadores de erro

São instalados três tratadores globais, cobrindo exceções de domínio, da interface e de tarefas em segundo plano. Todos gravam em arquivo via [CrashLog](utils.md). O objetivo é simples: nenhuma falha deve ser silenciosa. Combinado com o tratamento do laço de render em [services.md](services.md), o app registra o que deu errado em vez de sumir sem explicação.

<br>

## <img src="https://api.iconify.design/lucide/log-out.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Encerramento

Fechar o painel encerra o app inteiro. Isso resolve um comportamento antigo em que o overlay continuava visível depois de fechar a janela de controle.

| Passo | Ação |
|---|---|
| 1 | Para o host de render |
| 2 | Libera as hotkeys |
| 3 | Desanexa da memória |
| 4 | Salva as configurações uma última vez |
| 5 | Fecha e libera o overlay |
| 6 | Garante o fim do processo |

O passo final existe como rede de segurança: mesmo que alguma parte mantenha um contexto vivo, o processo termina, e nada do overlay fica para trás.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Monta | Todas as camadas |
| Liga a troca de perfil de | [HotkeyService](hotkeys.md) a [ProfileStore](profiles.md) |
| Registra erros em | [CrashLog](utils.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
