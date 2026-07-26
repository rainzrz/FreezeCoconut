namespace FreezeCoconut.State;

/// <summary>
/// Preset de cor UI-agnóstico (RGB normalizado 0..1). Cada camada converte para
/// seu tipo: SharpDX RawColor4 (render) ou System.Windows.Media.Color (WPF).
/// </summary>
public sealed record ColorPreset(string Name, float R, float G, float B);

public static class ColorPresets
{
    public static readonly ColorPreset[] All =
    {
        new("Vermelho", 1f,   0.3f, 0.3f),
        new("Verde",    0.3f, 1f,   0.4f),
        new("Ciano",    0f,   1f,   1f),
        new("Amarelo",  1f,   1f,   0f),
        new("Laranja",  1f,   0.6f, 0f),
        new("Rosa",     1f,   0.3f, 0.8f),
        new("Branco",   1f,   1f,   1f),
        new("Roxo",     0.6f, 0.3f, 1f),
    };

    public static ColorPreset At(int index)
        => All[System.Math.Clamp(index, 0, All.Length - 1)];
}
