using SharpDX.Mathematics.Interop;

public enum MarkerType { Circle, Cross, Diamond, Square }
public static class Settings
{
    // Visibilidade
    public static bool ShowEnemies = true;
    public static bool ShowAllies  = false;
    public static bool ShowOverlay = true;

    // Info toggles
    public static bool ShowHpBar    = true;
    public static bool ShowName     = false;
    public static bool ShowDistance  = false;
    public static bool ShowMarker    = true;
    public static bool ShowSkeleton       = true;
    public static int  SkeletonColorIndex = 0; // default: vermelho (inimigo)

    public static RawColor4 SkeletonColor
    {
        get
        {
            var c = ColorPresets[SkeletonColorIndex].Color;
            return new RawColor4(c.R, c.G, c.B, Opacity);
        }
    }

    // Distâncias (em metros)
    // Marcador some abaixo desta distância
    public static int MarkerHideDistanceM   = 8;
    public static readonly int MarkerDistMin = 0;
    public static readonly int MarkerDistMax = 50;

    // Skeleton some acima desta distância
    public static int SkeletonMaxDistanceM  = 30;
    public static readonly int SkeletonDistMin = 5;
    public static readonly int SkeletonDistMax = 100;

    // Marcador
    public static MarkerType Marker = MarkerType.Circle;
    public static readonly string[] MarkerNames = { "Circulo", "Cruz", "Losango", "Quadrado" };

    // Tamanho
    public static float DotRadius = 6f;
    public static readonly float DotRadiusMin = 2f;
    public static readonly float DotRadiusMax = 20f;
    public static readonly float DotRadiusStep = 1f;

    // Opacidade do overlay (0.0 - 1.0)
    public static float Opacity = 0.85f;
    public static readonly float OpacityMin = 0.2f;
    public static readonly float OpacityMax = 1.0f;

    // Cores (índice no array de presets)
    public static int EnemyColorIndex = 0;
    public static int AllyColorIndex  = 1;

    public static readonly (string Name, RawColor4 Color)[] ColorPresets = new[]
    {
        ("Vermelho",  new RawColor4(1f,   0.3f, 0.3f, 1f)),
        ("Verde",     new RawColor4(0.3f, 1f,   0.4f, 1f)),
        ("Ciano",     new RawColor4(0f,   1f,   1f,   1f)),
        ("Amarelo",   new RawColor4(1f,   1f,   0f,   1f)),
        ("Laranja",   new RawColor4(1f,   0.6f, 0f,   1f)),
        ("Rosa",      new RawColor4(1f,   0.3f, 0.8f, 1f)),
        ("Branco",    new RawColor4(1f,   1f,   1f,   1f)),
        ("Roxo",      new RawColor4(0.6f, 0.3f, 1f,   1f)),
    };

    public static RawColor4 EnemyColor
    {
        get
        {
            var c = ColorPresets[EnemyColorIndex].Color;
            return new RawColor4(c.R, c.G, c.B, Opacity);
        }
    }

    public static RawColor4 AllyColor
    {
        get
        {
            var c = ColorPresets[AllyColorIndex].Color;
            return new RawColor4(c.R, c.G, c.B, Opacity);
        }
    }
}
