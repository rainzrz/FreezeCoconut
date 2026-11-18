<p align="center">
  <b>Painel React</b>
</p>
<p align="center">
  A interface de controle em React, com tema de cor livre e cards por recurso.
</p>

<br>

## <img src="https://api.iconify.design/lucide/layout-dashboard.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

O painel é uma aplicação React que roda dentro do WebView2. Espelha o estado do overlay, deixa o usuário ajustar tudo e envia as mudanças para o C# pela ponte. Também oferece um seletor de cor que muda o visual do painel inteiro em tempo real. O código-fonte fica em `panel-ui/` e é buildado para a pasta que o overlay serve.

<br>

## <img src="https://api.iconify.design/lucide/folder-tree.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Estrutura

| Pasta | Conteúdo |
|---|---|
| `panel-ui/src/bridge/` | Hook que fala com a ponte via mensagens |
| `panel-ui/src/theme/` | Derivação de paleta a partir de uma cor e aplicação do tema |
| `panel-ui/src/components/ui/` | Componentes visuais reutilizáveis |
| `panel-ui/src/features/` | Cards, um por grupo de configuração |
| `panel-ui/src/lib/` | Utilidades pequenas |

<br>

## <img src="https://api.iconify.design/lucide/cable.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> useBridge

O hook central. Guarda o estado espelhado, os metadados, o log e a lista de perfis. Escuta as mensagens vindas do C# e oferece funções para alterar configurações, salvar e aplicar perfis e mudar hotkeys. Fora do WebView2, num navegador comum, ele usa dados de exemplo, o que permite desenvolver o visual sem o app C# rodando.

A forma das mensagens é a mesma descrita em [panel-bridge.md](panel-bridge.md).

<br>

## <img src="https://api.iconify.design/lucide/palette.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Tema livre

A partir de uma única cor de acento, o tema deriva tons e variações e as aplica como variáveis de estilo na raiz da página. Como todos os componentes consomem essas variáveis, mudar a cor base repinta o painel inteiro na hora. A cor escolhida é enviada ao C# e persistida junto das configurações.

<br>

## <img src="https://api.iconify.design/lucide/component.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Componentes

Conjunto enxuto, só o que o painel usa.

| Componente | Uso |
|---|---|
| Card | Contêiner de cada seção |
| Toggle | Interruptor ligado e desligado |
| Slider | Ajuste de valor com trilho |
| SegmentedControl | Escolha entre poucas opções |
| Button | Ações |
| Badge | Selo de status |
| ColorPicker | Seleção de cor |
| Toast | Aviso passageiro |
| Skeleton | Espaço reservado enquanto carrega |

<br>

## <img src="https://api.iconify.design/lucide/square-stack.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Layout e páginas

Layout de dashboard: **sidebar** (marca, busca → Ctrl+K, navegação com badges, card de status do overlay), **topbar** fixa (voltar/avançar, trilha, atalhos, atividade, tema, menu, botão do overlay) e uma única rolagem na área de conteúdo. Abaixo de 1024 px a sidebar vira trilho de ícones. Navegação em `src/nav/NavProvider.tsx` (histórico, página lembrada, Ctrl+1–7, Alt+←/→).

| Página | Conteúdo |
|---|---|
| Visão geral | KPIs (overlay em destaque, recursos do ESP, hotkeys), blocos de liga/desliga dos 10 recursos, preview 3D, atividade recente |
| ESP | Visibilidade, Informações, Aparência e Preview |
| Radar 2D | Radar e explicação com o raio coberto |
| Atividade | Tabela do log com busca, filtro por tipo e cópia |
| Perfis | Salvar, aplicar e remover presets |
| Hotkeys | Mapear teclas a ações |
| Aparência | Cor de acento e modo claro/escuro/sistema |

Os cards continuam recolhíveis (começam abertos; o estado fica salvo por card).

O card de hotkeys captura a tecla pressionada e a traduz para o código que o C# usa. Essa tradução está em `panel-ui/src/lib/keys.ts`.

<br>

## <img src="https://api.iconify.design/lucide/person-standing.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Preview 3D

Card fixo na coluna lateral que mostra um manequim 3D (three.js) com o ESP desenhado por cima, usando as configurações atuais. Serve para ver o efeito de cada ajuste sem abrir o jogo.

| Arquivo | Papel |
|---|---|
| `panel-ui/src/features/preview/PlayerPreview.tsx` | Cena three.js, câmera orbital, controles do card |
| `panel-ui/src/features/preview/esp2d.ts` | Réplica em Canvas 2D do `EspScene.cs`: mesmas fórmulas, tamanhos, cores e ordem de desenho |
| `panel-ui/src/features/preview/humanoid.ts` | Poses do manequim (Mirando, Parado, Agachado, Correndo) indexadas pelos mesmos `BoneIndex` do `EntityReader` |

O manequim é ilustrativo, não é o mesh nem o skeleton do CS2. O que é fiel ao overlay é o ESP: o marcador fica em `origin + 72` (como o `HeadPos` do `EntityReader`), o box vai de `origin` até `HeadPos.Z + 12` com largura `altura × 0.42`, e o fade, o alcance e as cores seguem o `EspScene`. Os mesmos bloqueios do overlay valem no preview (overlay desligado, time oculto, fora do alcance) e aparecem como aviso no canto.

Controles: Inimigo/Aliado, arrastar para girar, roda para zoom, duplo clique para resetar, troca de pose, giro automático, esconder o modelo (só ESP), e valores simulados de HP, armadura, distância e arma.

**Ao mudar o `EspScene.cs`, espelhe a mudança em `esp2d.ts`**, senão o preview deixa de representar o overlay.

<br>

## <img src="https://api.iconify.design/lucide/hammer.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Build

O Vite compila o painel para a pasta `FreezeCoconut/WebUI/`, com caminhos relativos para funcionar sob o host virtual. Essa pasta é versionada, então o executável roda sem exigir Node no computador do usuário. O build do C# tenta rodar o build do painel automaticamente quando o Node existe, e usa a pasta já pronta quando não existe.

```bash
cd panel-ui
npm install
npm run build
```

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Conversa com | [PanelBridge](panel-bridge.md) |
| Reflete | [OverlaySettings](settings.md) |
| Comanda | [ProfileStore](profiles.md), [HotkeyService](hotkeys.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
