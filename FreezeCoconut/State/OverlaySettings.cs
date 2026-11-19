using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using SharpDX.Mathematics.Interop;

namespace FreezeCoconut.State;

public enum MarkerType { Circle, Cross, Diamond, Square }
public enum BoxStyle { Outline, Filled, Corners }
public enum AimHitbox { Head, Neck, Chest, Stomach, Pelvis, Multi }

/// <summary>Regiões usadas quando AimHitbox = Multi (bitmask em AimHitboxMask).</summary>
[System.Flags]
public enum HitboxRegion { Head = 1, Neck = 2, Chest = 4, Stomach = 8, Pelvis = 16 }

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
    private bool _showArmor;
    private bool _showWeapon;
    public bool ShowHpBar    { get => _showHpBar;    set => SetField(ref _showHpBar,    value); }
    public bool ShowName     { get => _showName;     set => SetField(ref _showName,     value); }
    public bool ShowDistance { get => _showDistance; set => SetField(ref _showDistance, value); }
    public bool ShowMarker   { get => _showMarker;   set => SetField(ref _showMarker,   value); }
    public bool ShowSkeleton { get => _showSkeleton; set => SetField(ref _showSkeleton, value); }
    public bool ShowArmor    { get => _showArmor;    set => SetField(ref _showArmor,    value); }
    public bool ShowWeapon   { get => _showWeapon;   set => SetField(ref _showWeapon,   value); }

    // ── Fade por distância (opacidade cai com a distância) ──
    private bool _distanceFade;
    public bool DistanceFade { get => _distanceFade; set => SetField(ref _distanceFade, value); }

    // ── Radar 2D ──
    private bool _showRadar;
    private int _radarSize = 220;   // px (lado do radar)
    private float _radarScale = 12f; // unidades de jogo por pixel
    public bool ShowRadar   { get => _showRadar;   set => SetField(ref _showRadar,   value); }
    public int RadarSize    { get => _radarSize;   set => SetField(ref _radarSize,   value); }
    public float RadarScale { get => _radarScale;  set => SetField(ref _radarScale,  value); }
    [JsonIgnore] public int RadarSizeMin => 140;
    [JsonIgnore] public int RadarSizeMax => 360;
    [JsonIgnore] public float RadarScaleMin => 5f;
    [JsonIgnore] public float RadarScaleMax => 30f;

    // ── Bomb timer ──
    private bool _showBombTimer = true;
    public bool ShowBombTimer { get => _showBombTimer; set => SetField(ref _showBombTimer, value); }

    // ── Modo limpo (esconde tudo momentaneamente — toggle por hotkey) ──
    private bool _cleanMode;
    [JsonIgnore] // estado efêmero, não persiste
    public bool CleanMode { get => _cleanMode; set => SetField(ref _cleanMode, value); }

    // ── Hotkeys customizáveis ──
    private ObservableCollection<HotkeyBinding> _hotkeys = DefaultHotkeys.Create();
    public ObservableCollection<HotkeyBinding> Hotkeys
    {
        get => _hotkeys;
        set => SetField(ref _hotkeys, value ?? DefaultHotkeys.Create());
    }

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

    // ── Mira assistida ──
    // Desligada por padrão. Só age com a tecla AimKey segurada e o CS2 em foco.
    private bool _aimEnabled;
    private int _aimKey = 0x05;                // VK_XBUTTON1 (Mouse 4)
    private AimHitbox _aimHitbox = AimHitbox.Head;
    private int _aimHitboxMask = (int)(HitboxRegion.Head | HitboxRegion.Chest);
    private float _aimFov = 2.2f;              // graus (ângulo entre a mira e o alvo)
    private float _aimSmooth = 0.075f;         // s (constante de tempo; 0 = instantâneo)
    private bool _aimDynamicFov;
    private bool _aimFovCurve;
    private float _aimFovNear = 6f;            // graus a <= AimCurveNearM
    private float _aimFovFar = 1.5f;           // graus a >= AimCurveFarM
    private bool _aimDrawFov = true;
    private bool _aimSticky = true;
    private bool _aimVisibleOnly = true;
    private float _aimSensitivity = 1f;        // "sensitivity" do CS2 do usuário
    public bool AimEnabled       { get => _aimEnabled;       set => SetField(ref _aimEnabled,       value); }
    public int AimKey            { get => _aimKey;           set => SetField(ref _aimKey,           value); }
    public AimHitbox AimHitbox   { get => _aimHitbox;        set => SetField(ref _aimHitbox,        value); }
    public int AimHitboxMask     { get => _aimHitboxMask;    set => SetField(ref _aimHitboxMask,    value & 0x1F); }
    public float AimFov          { get => _aimFov;           set => SetField(ref _aimFov,           value); }
    public float AimSmooth       { get => _aimSmooth;        set => SetField(ref _aimSmooth,        value); }
    public bool AimDynamicFov    { get => _aimDynamicFov;    set => SetField(ref _aimDynamicFov,    value); }
    public bool AimFovCurve      { get => _aimFovCurve;      set => SetField(ref _aimFovCurve,      value); }
    public float AimFovNear      { get => _aimFovNear;       set => SetField(ref _aimFovNear,       value); }
    public float AimFovFar       { get => _aimFovFar;        set => SetField(ref _aimFovFar,        value); }
    public bool AimDrawFov       { get => _aimDrawFov;       set => SetField(ref _aimDrawFov,       value); }
    public bool AimSticky        { get => _aimSticky;        set => SetField(ref _aimSticky,        value); }
    public bool AimVisibleOnly   { get => _aimVisibleOnly;   set => SetField(ref _aimVisibleOnly,   value); }
    public float AimSensitivity  { get => _aimSensitivity;   set => SetField(ref _aimSensitivity,   value); }
    [JsonIgnore] public float AimFovMin => 0.2f;
    [JsonIgnore] public float AimFovMax => 20f;
    [JsonIgnore] public float AimSmoothMin => 0f;
    [JsonIgnore] public float AimSmoothMax => 0.5f;
    [JsonIgnore] public float AimSensMin => 0.1f;
    [JsonIgnore] public float AimSensMax => 10f;

    // ── Cor de acento da UI do painel (não afeta o render Direct2D) ──
    private string _accentColor = "#FF5A1F";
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
