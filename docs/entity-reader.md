<p align="center">
  <b>EntityReader</b>
</p>
<p align="center">
  O coração da leitura: transforma bytes crus da memória em jogadores, esqueletos, armas e a bomba.
</p>

<br>

## <img src="https://api.iconify.design/lucide/users.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> O que faz

Percorre a lista de entidades do CS2, encontra os controllers de jogador, resolve cada um para o seu pawn (o corpo no mundo) e lê tudo que interessa: time, vida, posição, nome, bones do esqueleto, armadura e arma equipada. Também localiza a bomba plantada e lê o tempo atual do servidor. Produz apenas objetos imutáveis, nunca desenha nada.

<br>

## <img src="https://api.iconify.design/lucide/file.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Arquivos

| Arquivo | Papel |
|---|---|
| `FreezeCoconut/Game/EntityReader.cs` | Toda a leitura de entidades, bones, arma e bomba |

<br>

## <img src="https://api.iconify.design/lucide/list-ordered.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Como percorre os jogadores

O método `ReadPlayers` varre os índices da lista de entidades e, para cada um, aplica uma sequência de filtros. Se qualquer etapa falha, aquele índice é descartado e a varredura segue.

| Etapa | O que valida |
|---|---|
| Controller | O ponteiro existe e é válido |
| Time | É CT ou TR (ignora espectador e entidades neutras) |
| Pawn | O handle do pawn resolve para uma entidade válida |
| Scene node | O pawn tem nó de cena (necessário para a posição) |
| Posição | Coordenadas finitas, dentro do mapa e diferentes da origem |
| Vivo | Descarta jogadores mortos |

Para cada jogador que passa, o reader lê nome, vida, armadura e arma, monta a posição da cabeça e lê os bones. O resultado é um [PlayerSnapshot](snapshots.md).

Há um bloco de diagnóstico que, uma vez por sessão, registra quantos jogadores foram encontrados e quantos rejeições ocorreram em cada etapa. Isso ajuda a descobrir qual offset está errado quando o overlay não mostra ninguém.

<br>

## <img src="https://api.iconify.design/lucide/bone.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Leitura de bones (skeleton)

O array de bones fica dentro do modelo do jogador. O reader chega até ele somando dois offsets ao nó de cena: um para o estado do modelo, outro para o ponteiro do array. Cada bone ocupa um bloco fixo, e a posição é lida como um vetor.

A parte delicada é rejeitar bones inválidos sem descartar o esqueleto inteiro:

| Regra | Motivo |
|---|---|
| Bone na origem exata é inválido | Evita linhas fantasma partindo do ponto zero |
| Bone muito distante do pelvis é inválido | Bones de lixo aparecem longe do corpo |
| Bone inválido vira um valor especial, não descarta os outros | Um bone ruim não some com o esqueleto todo |

Os índices dos bones (cabeça, pescoço, ombros, cotovelos, quadris, joelhos, pés) ficam numa tabela nomeada dentro da classe. É essa tabela que a [EspScene](esp-scene.md) usa para ligar os pontos.

<br>

## <img src="https://api.iconify.design/lucide/crosshair.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Leitura da arma ativa

A arma equipada não é lida direto: é uma cadeia de ponteiros a partir do pawn.

| Passo | Campo |
|---|---|
| 1 | Lê o handle da arma ativa no pawn |
| 2 | Resolve o handle para a entidade da arma na lista |
| 3 | Soma os offsets do gerenciador de atributos, do item e do índice de definição |
| 4 | Lê o índice e traduz pela tabela em [WeaponNames](offsets.md) |

Se qualquer elo falhar, a arma volta como texto vazio e nenhum nome é mostrado.

<br>

## <img src="https://api.iconify.design/lucide/bomb.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Leitura da bomba

O método `ReadBomb` usa o ponteiro global da lista de bombas plantadas. Pega a primeira bomba, confirma que está armada e lê os campos de tempo e defuse. Se não houver bomba armada, retorna nulo e o timer simplesmente não aparece. O resultado é um [BombSnapshot](snapshots.md).

O método `ReadCurTime` lê o tempo atual do servidor a partir das variáveis globais. Esse valor é necessário para transformar o instante de explosão da bomba em segundos restantes.

<br>

## <img src="https://api.iconify.design/lucide/link.svg?color=%2310B981" width="24" height="24" style="vertical-align: middle;"> Conexões

| Relação | Componente |
|---|---|
| Lê memória por | [IDataProvider](memory.md) |
| Usa endereços de | [OffsetUpdater](offsets.md), [WeaponNames](offsets.md) |
| Produz | [Snapshots](snapshots.md) |
| É chamado por | [GamePollingService](services.md) |

<br>

<p align="center">
  <sub>Voltar ao <a href="README.md">índice</a></sub>
</p>
