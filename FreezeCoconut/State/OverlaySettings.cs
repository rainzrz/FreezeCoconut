using System.Text.Json.Serialization;
using SharpDX.Mathematics.Interop;

namespace FreezeCoconut.State;

public enum MarkerType { Circle, Cross, Diamond, Square }
public enum BoxStyle { Outline, Filled, Corners }

/// <summary>
/// Estado observável do overlay — substitui a antiga classe estática Settings.
/// Toda propriedade dispara PropertyChanged, então a UI faz binding e o render
/// loop lê diretamente, sem polling. É a fonte única de verdade das configs.
/// </summary>
public sealed class OverlaySettings : ObservableObject
{
    // ── Visibilidade ──
    private bool _showEnemies = true;
    private bool _showAllies;
    private bool _showOverlay = true;
    public bool ShowEnemies { get => _showEnemies; set => SetField(ref _showEnemies, value); }
    public bool ShowAllies  { get => _showAllies;  set => SetField(ref _showAllies,  value); }
    public bool ShowOverlay { get => _showOverlay; set => SetField(ref _showOverlay, value); }

    // ── Informações ──
    private bool _showHpBar = true;
    private bool _showName;
    private bool _showDistance;
    private bool _showMarker = true;
    private bool _showSkeleton = true;
    public bool ShowHpBar    { get => _showHpBar;    set => SetField(ref _showHpBar,    value); }
    public bool ShowName     { get => _showName;     set => SetField(ref _showName,     value); }
    public bool ShowDistance { get => _showDistance; set => SetField(ref _showDistance, value); }
    public bool ShowMarker   { get => _showMarker;   set => SetField(ref _showMarker,   value); }
    public bool ShowSkeleton { get => _showSkeleton; set => SetField(ref _showSkeleton, value); }

    // ── Marcador ──
    private MarkerType _marker = MarkerType.Circle;
    public MarkerType Marker { get => _marker; set => SetField(ref _marker, value); }

    // ── Box (contorno do jogador em 2D) ──
    private bool _showBox;
    private BoxStyle _boxStyle = BoxStyle.Outline;
    private int _boxColorIndex = 2; // Ciano
    public bool ShowBox { get => _showBox; set => SetField(ref _showBox, value); }
    public BoxStyle BoxStyle { get => _boxStyle; set => SetField(ref _boxStyle, value); }
    public int BoxColorIndex
    {
        get => _boxColorIndex;
        set { if (SetField(ref _boxColorIndex, value)) OnPropertyChanged(nameof(BoxColor)); }
    }
    [JsonIgnore] public RawColor4 BoxColor => Resolve(_boxColorIndex);

    // ── Cor de acento da UI do painel (não afeta o render Direct2D) ──
    private string _accentColor = "#FF4FD8";
    public string AccentColor { get => _accentColor; set => SetField(ref _accentColor, value); }

    // ── Tamanho / opacidade ──
    private float _dotRadius = 6f;
    private float _opacity   = 0.85f;
    public float DotRadius { get => _dotRadius; set => SetField(ref _dotRadius, value); }
    public float Opacity
    {
        get => _opacity;
        set
        {
            if (SetField(ref _opacity, value))
            {
                // Cores derivadas dependem de Opacity — notifica dependentes
                OnPropertyChanged(nameof(EnemyColor));
                OnPropertyChanged(nameof(AllyColor));
                OnPropertyChanged(nameof(SkeletonColor));
            }
        }
    }

    // ── Range de visibilidade (metros) ──
    private int _visDistMin;
    private int _visDistMax = 150;
    public int VisDistMin { get => _visDistMin; set => SetField(ref _visDistMin, value); }
    public int VisDistMax { get => _visDistMax; set => SetField(ref _visDistMax, value); }

    [JsonIgnore] public int VisDistAbsMin => 0;
    [JsonIgnore] public int VisDistAbsMax => 150;
    [JsonIgnore] public float DotRadiusMin => 2f;
    [JsonIgnore] public float DotRadiusMax => 20f;
    [JsonIgnore] public float OpacityMin => 0.2f;
    [JsonIgnore] public float OpacityMax => 1.0f;

    // ── Cores (índice em ColorPresets) ──
    private int _enemyColorIndex;    // Vermelho
    private int _allyColorIndex = 1; // Verde
    private int _skeletonColorIndex; // Vermelho
    public int EnemyColorIndex
    {
        get => _enemyColorIndex;
        set { if (SetField(ref _enemyColorIndex, value)) OnPropertyChanged(nameof(EnemyColor)); }
    }
    public int AllyColorIndex
    {
        get => _allyColorIndex;
        set { if (SetField(ref _allyColorIndex, value)) OnPropertyChanged(nameof(AllyColor)); }
    }
    public int SkeletonColorIndex
    {
        get => _skeletonColorIndex;
        set { if (SetField(ref _skeletonColorIndex, value)) OnPropertyChanged(nameof(SkeletonColor)); }
    }

    // ── Cores derivadas (para o render Direct2D) ──
    [JsonIgnore] public RawColor4 EnemyColor    => Resolve(_enemyColorIndex);
    [JsonIgnore] public RawColor4 AllyColor     => Resolve(_allyColorIndex);
    [JsonIgnore] public RawColor4 SkeletonColor => Resolve(_skeletonColorIndex);

    private RawColor4 Resolve(int index)
    {
        var c = ColorPresets.At(index);
        return new RawColor4(c.R, c.G, c.B, _opacity);
    }
}
