# View matrix e projeção

Build `2000946`.

## Global

| Nome | RVA | VA | Tipo |
|---|---|---|---|
| `dwViewMatrix` | `0x255CE50` | `0x18255CE50` | `float[4][4]` por slot de split-screen, passo `0x40` |
| (matriz anterior) | `0x255CE10` | `0x18255CE10` | `float[4][4]` — hipótese: view→projeção |
| (matriz anterior) | `0x255CDD0` | `0x18255CDD0` | `float[4][4]` — hipótese: mundo→view |

### Evidência

- Assinatura a2x `48 8D 0D ?? ?? ?? ?? 48 C1 E0 06` → 1 ocorrência → alvo `0x255CE50`.
- 5 referências no Ghidra. `FUN_180c0a9c0(int slot)` retorna `&DAT_18255ce50 + slot * 0x40` — array por slot.
- `FUN_180c0b000` chama `FUN_1803b6c00(view, setup, &DAT_18255cdd0, &DAT_18255ce10, &DAT_18255ce50, ...)`: a função de setup da câmera grava três matrizes consecutivas; a nossa é a terceira. O papel das duas primeiras é **hipótese** (ordem usual mundo→view, view→proj, mundo→clip).
- `FUN_180c104b0` e `FUN_180c10600` pegam o slot via `vtable+0x310` de `DAT_182552b50` e chamam a projeção abaixo.

## Função de projeção do jogo

`FUN_180c10520(float *m, float *in, float *out)` (`evidence/ghidra.viewmatrix.w2s.txt`):

```c
x = m[0]*in[0] + m[1]*in[1] + m[2]*in[2]  + m[3];
y = m[4]*in[0] + m[5]*in[1] + m[6]*in[2]  + m[7];
w = m[12]*in[0]+ m[13]*in[1]+ m[14]*in[2] + m[15];
out[2] = 0;
if (w < 0.001f) { out[0] = x * 100000.0f; out[1] = y * 100000.0f; return 1; }  // atrás da câmera
out[0] = x * (1.0f / w);  out[1] = y * (1.0f / w);  return 0;
```

Constantes lidas do `.rdata`: `0x181ACCCFC = 0.001`, `0x181BF8798 = 100000.0`, `0x181AC1EB4 = 1.0`.

## Equivalência com o FreezeCoconut

`Core/MathUtil.WorldToScreen` usa `M11..M14` (linha 0) para x, `M21..M24` (linha 1) para y, `M41..M44` (linha 3) para w, rejeita `w < 0.001f`, e mapeia NDC para pixels com `x: W/2·(1 + x/w)`, `y: H/2·(1 − y/w)`. A parte de clip é **idêntica** à do jogo (mesma linha, mesma ordem row-major, mesmo limiar). O mapeamento para pixels é do overlay (o jogo devolve NDC).

Sistema de coordenadas: Source 2, Z para cima, unidades do jogo (1 m ≈ 39,37 u).
