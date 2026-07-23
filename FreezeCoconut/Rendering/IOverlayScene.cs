using FreezeCoconut.Core;
using FreezeCoconut.State;

namespace FreezeCoconut.Rendering;

/// <summary>
/// Abstração do que é desenhado numa frame do overlay. Recebe o estado do jogo
/// (imutável) e as configurações observáveis; desenha no RenderTarget da janela.
/// Permite ter múltiplas cenas (ESP, radar, etc.) no futuro.
/// </summary>
public interface IOverlayScene
{
    void Draw(OverlayWindow overlay, GameSnapshot snapshot, OverlaySettings settings);
}
