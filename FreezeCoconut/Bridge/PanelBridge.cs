using System;
using System.ComponentModel;
using System.Linq;
using System.Text.Json;
using System.Windows.Threading;
using FreezeCoconut.State;
using Microsoft.Web.WebView2.Wpf;

namespace FreezeCoconut.Bridge;

/// <summary>
/// Ponte entre a UI web (WebView2) e o estado nativo (OverlaySettings).
/// Protocolo postMessage bidirecional:
///   JS → C#: {type:"ready"} | {type:"set", key, value}
///   C# → JS: {type:"state", payload, meta} | {type:"patch", key, value} | {type:"log", line}
/// </summary>
public sealed class PanelBridge
{
    private readonly WebView2 _web;
    private readonly OverlaySettings _settings;
    private readonly ProfileStore _profiles;
    private readonly Dispatcher _dispatcher;
    private bool _applyingFromJs;

    /// <summary>
    /// A página tem modal/drawer/menu aberto. O AcceleratorKeyPressed do WebView2
    /// entrega o ESC ao WPF antes da página; com isto o host não fecha o app
    /// quando o ESC deveria fechar só a camada da UI.
    /// </summary>
    public bool PageOverlayOpen { get; private set; }

    // Rótulos das ações de hotkey — devem seguir a ordem do enum HotkeyAction.
    private static readonly string[] HotkeyActionNames =
    {
        "Toggle overlay", "Toggle inimigos", "Toggle aliados", "Toggle skeleton",
        "Toggle box", "Toggle radar", "Toggle nome", "Toggle arma",
        "Toggle fade", "Modo limpo",
        "Distância +", "Distância −",
        "Tamanho +", "Tamanho −",
        "Opacidade +", "Opacidade −",
        "Próximo perfil",
        "Toggle mira",
    };

    public PanelBridge(WebView2 web, OverlaySettings settings, ProfileStore profiles)
    {
        _web = web;
        _settings = settings;
        _profiles = profiles;
        _dispatcher = web.Dispatcher;

        _web.CoreWebView2.WebMessageReceived += OnMessage;
        _settings.PropertyChanged += OnSettingsChanged;
    }

    // ── JS → C# ──
    private void OnMessage(object? sender, Microsoft.Web.WebView2.Core.CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            using var doc = JsonDocument.Parse(e.WebMessageAsJson);
            var root = doc.RootElement;
            string type = root.GetProperty("type").GetString() ?? "";

            switch (type)
            {
                case "ready":
                    SendState();
                    SendProfiles();
                    break;
                case "set":
                    ApplySet(root.GetProperty("key").GetString() ?? "", root.GetProperty("value"));
                    break;
                case "profileSave":
                    _profiles.Save(root.GetProperty("name").GetString() ?? "", _settings);
                    SendProfiles();
                    break;
                case "profileApply":
                    if (_profiles.Apply(root.GetProperty("name").GetString() ?? "", _settings))
                        SendState(); // re-espelha o estado inteiro após aplicar
                    break;
                case "profileDelete":
                    _profiles.Delete(root.GetProperty("name").GetString() ?? "");
                    SendProfiles();
                    break;
                case "hotkeySet":
                    ApplyHotkeys(root.GetProperty("bindings"));
                    break;
                case "uiOverlay":
                    PageOverlayOpen = root.GetProperty("open").GetBoolean();
                    break;
            }
        }
        catch { /* mensagem malformada é ignorada */ }
    }

    // Substitui toda a coleção de hotkeys pelo array vindo do JS.
    private void ApplyHotkeys(JsonElement bindings)
    {
        _applyingFromJs = true;
        try
        {
            var list = new System.Collections.ObjectModel.ObservableCollection<HotkeyBinding>();
            foreach (var el in bindings.EnumerateArray())
            {
                int vk = el.GetProperty("vk").GetInt32();
                int action = el.GetProperty("action").GetInt32();
                bool enabled = !el.TryGetProperty("enabled", out var en) || en.GetBoolean();
                list.Add(new HotkeyBinding(vk, (HotkeyAction)action) { Enabled = enabled });
            }
            _settings.Hotkeys = list;
        }
        catch { }
        finally { _applyingFromJs = false; }
    }

    private void SendProfiles()
        => PostJson(new { type = "profiles", list = _profiles.List() });

    private void ApplySet(string key, JsonElement value)
    {
        _applyingFromJs = true;
        try
        {
            switch (key)
            {
                case "ShowOverlay":  _settings.ShowOverlay  = value.GetBoolean(); break;
                case "ShowEnemies":  _settings.ShowEnemies  = value.GetBoolean(); break;
                case "ShowAllies":   _settings.ShowAllies   = value.GetBoolean(); break;
                case "ShowMarker":   _settings.ShowMarker   = value.GetBoolean(); break;
                case "ShowHpBar":    _settings.ShowHpBar    = value.GetBoolean(); break;
                case "ShowName":     _settings.ShowName     = value.GetBoolean(); break;
                case "ShowDistance": _settings.ShowDistance = value.GetBoolean(); break;
                case "ShowSkeleton": _settings.ShowSkeleton = value.GetBoolean(); break;
                case "Marker":             _settings.Marker             = (MarkerType)value.GetInt32(); break;
                case "DotRadius":          _settings.DotRadius          = (float)value.GetDouble(); break;
                case "Opacity":            _settings.Opacity            = (float)value.GetDouble(); break;
                case "VisDistMax":         _settings.VisDistMax         = value.GetInt32(); break;
                case "EnemyColorIndex":    _settings.EnemyColorIndex    = value.GetInt32(); break;
                case "AllyColorIndex":     _settings.AllyColorIndex     = value.GetInt32(); break;
                case "SkeletonColorIndex": _settings.SkeletonColorIndex = value.GetInt32(); break;
                case "AccentColor":        _settings.AccentColor        = value.GetString() ?? "#FF5A1F"; break;
                case "ShowBox":            _settings.ShowBox            = value.GetBoolean(); break;
                case "BoxStyle":           _settings.BoxStyle           = (BoxStyle)value.GetInt32(); break;
                case "BoxColorIndex":      _settings.BoxColorIndex      = value.GetInt32(); break;
                case "ShowArmor":          _settings.ShowArmor          = value.GetBoolean(); break;
                case "ShowWeapon":         _settings.ShowWeapon         = value.GetBoolean(); break;
                case "DistanceFade":       _settings.DistanceFade       = value.GetBoolean(); break;
                case "ShowRadar":          _settings.ShowRadar          = value.GetBoolean(); break;
                case "RadarSize":          _settings.RadarSize          = value.GetInt32(); break;
                case "RadarScale":         _settings.RadarScale         = (float)value.GetDouble(); break;
                case "ShowBombTimer":      _settings.ShowBombTimer      = value.GetBoolean(); break;
                case "AimEnabled":     _settings.AimEnabled     = value.GetBoolean(); break;
                case "AimKey":         _settings.AimKey         = Math.Clamp(value.GetInt32(), 1, 0xFE); break;
                case "AimHitbox":      _settings.AimHitbox      = (AimHitbox)Math.Clamp(value.GetInt32(), 0, (int)AimHitbox.Multi); break;
                case "AimHitboxMask":  _settings.AimHitboxMask  = value.GetInt32(); break;
                case "AimFov":         _settings.AimFov         = ClampF(value, _settings.AimFovMin, _settings.AimFovMax); break;
                case "AimSmooth":      _settings.AimSmooth      = ClampF(value, _settings.AimSmoothMin, _settings.AimSmoothMax); break;
                case "AimDynamicFov":  _settings.AimDynamicFov  = value.GetBoolean(); break;
                case "AimFovCurve":    _settings.AimFovCurve    = value.GetBoolean(); break;
                case "AimFovNear":     _settings.AimFovNear     = ClampF(value, _settings.AimFovMin, _settings.AimFovMax); break;
                case "AimFovFar":      _settings.AimFovFar      = ClampF(value, _settings.AimFovMin, _settings.AimFovMax); break;
                case "AimDrawFov":     _settings.AimDrawFov     = value.GetBoolean(); break;
                case "AimSticky":      _settings.AimSticky      = value.GetBoolean(); break;
                case "AimVisibleOnly": _settings.AimVisibleOnly = value.GetBoolean(); break;
                case "AimSensitivity": _settings.AimSensitivity = ClampF(value, _settings.AimSensMin, _settings.AimSensMax); break;
                // chaves desconhecidas são ignoradas (allowlist)
            }
        }
        catch { }
        finally { _applyingFromJs = false; }
    }

    // Valor numérico vindo do JS: rejeita não finitos e prende na faixa da UI.
    private static float ClampF(JsonElement v, float lo, float hi)
    {
        float f = (float)v.GetDouble();
        if (!float.IsFinite(f)) throw new FormatException();
        return Math.Clamp(f, lo, hi);
    }

    // ── C# → JS ──
    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Não ecoa de volta o que veio do próprio JS (evita loop)
        if (_applyingFromJs || e.PropertyName == null) return;
        object? val = ReadValue(e.PropertyName);
        if (val == null) return;
        PostJson(new { type = "patch", key = e.PropertyName, value = val });
    }

    private object? ReadValue(string key) => key switch
    {
        "ShowOverlay"  => _settings.ShowOverlay,
        "ShowEnemies"  => _settings.ShowEnemies,
        "ShowAllies"   => _settings.ShowAllies,
        "ShowMarker"   => _settings.ShowMarker,
        "ShowHpBar"    => _settings.ShowHpBar,
        "ShowName"     => _settings.ShowName,
        "ShowDistance" => _settings.ShowDistance,
        "ShowSkeleton" => _settings.ShowSkeleton,
        "Marker"       => (int)_settings.Marker,
        "DotRadius"    => _settings.DotRadius,
        "Opacity"      => _settings.Opacity,
        "VisDistMax"   => _settings.VisDistMax,
        "EnemyColorIndex"    => _settings.EnemyColorIndex,
        "AllyColorIndex"     => _settings.AllyColorIndex,
        "SkeletonColorIndex" => _settings.SkeletonColorIndex,
        "AccentColor"        => _settings.AccentColor,
        "ShowBox"            => _settings.ShowBox,
        "BoxStyle"           => (int)_settings.BoxStyle,
        "BoxColorIndex"      => _settings.BoxColorIndex,
        "ShowArmor"          => _settings.ShowArmor,
        "ShowWeapon"         => _settings.ShowWeapon,
        "DistanceFade"       => _settings.DistanceFade,
        "ShowRadar"          => _settings.ShowRadar,
        "RadarSize"          => _settings.RadarSize,
        "RadarScale"         => _settings.RadarScale,
        "ShowBombTimer"      => _settings.ShowBombTimer,
        "AimEnabled"         => _settings.AimEnabled,
        "AimKey"             => _settings.AimKey,
        "AimHitbox"          => (int)_settings.AimHitbox,
        "AimHitboxMask"      => _settings.AimHitboxMask,
        "AimFov"             => _settings.AimFov,
        "AimSmooth"          => _settings.AimSmooth,
        "AimDynamicFov"      => _settings.AimDynamicFov,
        "AimFovCurve"        => _settings.AimFovCurve,
        "AimFovNear"         => _settings.AimFovNear,
        "AimFovFar"          => _settings.AimFovFar,
        "AimDrawFov"         => _settings.AimDrawFov,
        "AimSticky"          => _settings.AimSticky,
        "AimVisibleOnly"     => _settings.AimVisibleOnly,
        "AimSensitivity"     => _settings.AimSensitivity,
        _ => null
    };

    private void SendState()
    {
        var hotkeys = Array.ConvertAll(_settings.Hotkeys.ToArray(), h => new
        {
            vk = h.VirtualKey,
            action = (int)h.Action,
            enabled = h.Enabled
        });

        var payload = new
        {
            _settings.ShowOverlay, _settings.ShowEnemies, _settings.ShowAllies,
            _settings.ShowMarker, _settings.ShowHpBar, _settings.ShowName,
            _settings.ShowDistance, _settings.ShowSkeleton,
            _settings.ShowArmor, _settings.ShowWeapon, _settings.DistanceFade,
            _settings.ShowRadar, _settings.RadarSize, _settings.RadarScale, _settings.ShowBombTimer,
            Marker = (int)_settings.Marker,
            _settings.DotRadius, _settings.Opacity, _settings.VisDistMax,
            _settings.EnemyColorIndex, _settings.AllyColorIndex, _settings.SkeletonColorIndex,
            _settings.AccentColor,
            _settings.ShowBox, BoxStyle = (int)_settings.BoxStyle, _settings.BoxColorIndex,
            _settings.AimEnabled, _settings.AimKey, AimHitbox = (int)_settings.AimHitbox, _settings.AimHitboxMask,
            _settings.AimFov, _settings.AimSmooth, _settings.AimDynamicFov, _settings.AimFovCurve,
            _settings.AimFovNear, _settings.AimFovFar, _settings.AimDrawFov, _settings.AimSticky,
            _settings.AimVisibleOnly, _settings.AimSensitivity,
            hotkeys
        };

        var colorPresets = Array.ConvertAll(ColorPresets.All, c => new { name = c.Name, r = c.R, g = c.G, b = c.B });
        var meta = new
        {
            markerNames = new[] { "Círculo", "Cruz", "Losango", "Quadrado" },
            boxStyleNames = new[] { "Contorno", "Preenchido", "Cantos" },
            hotkeyActions = HotkeyActionNames,
            aimHitboxNames = new[] { "Cabeça (headshot)", "Pescoço", "Peito", "Estômago", "Pélvis", "Multi-hitbox" },
            colorPresets,
            limits = new
            {
                _settings.DotRadiusMin, _settings.DotRadiusMax,
                _settings.OpacityMin, _settings.OpacityMax,
                _settings.VisDistAbsMin, _settings.VisDistAbsMax,
                _settings.RadarSizeMin, _settings.RadarSizeMax,
                _settings.RadarScaleMin, _settings.RadarScaleMax,
                _settings.AimFovMin, _settings.AimFovMax,
                _settings.AimSmoothMin, _settings.AimSmoothMax,
                _settings.AimSensMin, _settings.AimSensMax
            }
        };

        PostJson(new { type = "state", payload, meta });
    }

    /// <summary>Empurra uma linha de log para a UI.</summary>
    public void PushLog(string line)
        => PostJson(new { type = "log", line = $"{DateTime.Now:HH:mm:ss}  {line}" });

    private void PostJson(object obj)
    {
        string json = JsonSerializer.Serialize(obj);
        if (_dispatcher.CheckAccess()) Post(json);
        else _dispatcher.BeginInvoke(() => Post(json));
    }

    private void Post(string json)
    {
        try { _web.CoreWebView2?.PostWebMessageAsJson(json); } catch { }
    }
}
