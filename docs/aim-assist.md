# Mira assistida

`Services/AimAssistService.cs` + `Core/AimMath.cs`. Chamado pelo `OverlayHost` logo depois do `Poll()`, uma vez por frame.

## Quando age

Só com **todas** as condições verdadeiras, rechecadas a cada frame:

1. `AimEnabled` ligado (painel ou hotkey "Toggle mira").
2. Tecla `AimKey` segurada (`GetAsyncKeyState`, padrão Mouse 4).
3. Janela "Counter-Strike 2" em primeiro plano.
4. A matriz de visão gera uma câmera válida.

Qualquer condição falsa solta o alvo travado e zera o resto acumulado do mouse.

## Câmera sem offsets de view angles

A `dwViewMatrix` (world→clip, row-major) basta:

- **Olho:** único ponto com clip.x = clip.y = clip.w = 0 (sistema 3×3, regra de Cramer).
- **Frente:** linha 4 normalizada (gradiente de w).
- Pitch/yaw saem da frente; o delta até o alvo vira counts de mouse:
  `counts = −Δângulo / (sensitivity × 0,022)`.

Mouse para a direita reduz o yaw; mouse para baixo abaixa a mira. O movimento é relativo, via `SendInput`, com no máximo 400 counts por passo. A fração que sobra de um count é carregada para o passo seguinte.

## Configurações (`OverlaySettings`)

| Chave | Efeito |
|---|---|
| `AimHitbox` | Cabeça, Pescoço, Peito, Estômago, Pélvis ou Multi |
| `AimHitboxMask` | Regiões do Multi; mira na região marcada mais perto da mira |
| `AimFov` | Ângulo máximo (graus) entre a mira e o alvo |
| `AimSmooth` | Constante de tempo exponencial (s); fração corrigida por passo = `1 − e^(−dt/τ)` |
| `AimDynamicFov` | FOV × clamp(10 m / distância, 0,5, 3) |
| `AimFovCurve` | Interpola `AimFovNear` (≤ 5 m) → `AimFovFar` (≥ 40 m); tem prioridade sobre o dinâmico |
| `AimDrawFov` | Círculo no centro da tela; laranja quando há alvo travado |
| `AimSticky` | Mantém o alvo atual até ele sair de 1,5× o FOV |
| `AimVisibleOnly` | Exige o bit do jogador local em `m_bSpottedByMask` |
| `AimSensitivity` | Deve ser igual ao `sensitivity` do jogo |

Bones por região (`EntityReader.BoneIndex`): 6 cabeça, 5 pescoço, 4 peito, 2 estômago, 0 pélvis. Um jogador sem bones válidos nunca é alvo.

## Dados do jogo e o que não foi medido

| Valor | Origem | Estado |
|---|---|---|
| `C_CSPlayerPawn.m_entitySpottedState` | `client_dll.json` baixado (a2x) | Não medido na build 2000946; −1 se ausente (o filtro rejeita todos) |
| `EntitySpottedState_t.m_bSpottedByMask` | idem (uint32[2] lido como uint64) | idem |
| Bit do local na máscara = índice do controller − 1 (`SPOTTED_BIT_BASE`) | Suposição | **Não confirmado** |
| `m_yaw`/`m_pitch` = 0,022 | Padrão das convars | Suposição |
| Índices de bones | Os mesmos do skeleton | Ver Q-list em [re/bugs-e-pendencias.md](re/bugs-e-pendencias.md) |

## Como confirmar no jogo

1. Abra um servidor local com bots e ligue a mira.
2. Na primeira vez que a tecla é segurada, o log mostra linhas `Mira DIAG`: índice local e máscara de até 5 inimigos.
3. Com um bot à vista e outro escondido, o bit `índice − 1` deve estar 1 só no bot visível. Se o bit certo for o `índice`, troque `SPOTTED_BIT_BASE` para 0.
4. Com `sensitivity` correta e suavização 0, um alvo dentro do FOV deve ser centralizado em um passo. Se passar do ponto ou ficar curto, `m_yaw` não está em 0,022.

Não compensa recoil (aim punch não é lido).
