using System;
using System.ComponentModel;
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
    private readonly Dispatcher _dispatcher;
    private bool _applyingFromJs;

    public PanelBridge(WebView2 web, OverlaySettings settings)
    {
        _web = web;
        _settings = settings;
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
                    break;
                case "set":
                    ApplySet(root.GetProperty("key").GetString() ?? "", root.GetProperty("value"));
                    break;
            }
        }
        catch { /* mensagem malformada é ignorada */ }
    }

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
                case "AccentColor":        _settings.AccentColor        = value.GetString() ?? "#FF4FD8"; break;
                case "ShowBox":            _settings.ShowBox            = value.GetBoolean(); break;
                case "BoxStyle":           _settings.BoxStyle           = (BoxStyle)value.GetInt32(); break;
                case "BoxColorIndex":      _settings.BoxColorIndex      = value.GetInt32(); break;
                // chaves desconhecidas são ignoradas (allowlist)
            }
        }
        catch { }
        finally { _applyingFromJs = false; }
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
        _ => null
    };

    private void SendState()
    {
        var payload = new
        {
            _settings.ShowOverlay, _settings.ShowEnemies, _settings.ShowAllies,
            _settings.ShowMarker, _settings.ShowHpBar, _settings.ShowName,
            _settings.ShowDistance, _settings.ShowSkeleton,
            Marker = (int)_settings.Marker,
            _settings.DotRadius, _settings.Opacity, _settings.VisDistMax,
            _settings.EnemyColorIndex, _settings.AllyColorIndex, _settings.SkeletonColorIndex,
            _settings.AccentColor,
            _settings.ShowBox, BoxStyle = (int)_settings.BoxStyle, _settings.BoxColorIndex
        };

        var colorPresets = Array.ConvertAll(ColorPresets.All, c => new { name = c.Name, r = c.R, g = c.G, b = c.B });
        var meta = new
        {
            markerNames = new[] { "Círculo", "Cruz", "Losango", "Quadrado" },
            boxStyleNames = new[] { "Contorno", "Preenchido", "Cantos" },
            colorPresets,
            limits = new
            {
                _settings.DotRadiusMin, _settings.DotRadiusMax,
                _settings.OpacityMin, _settings.OpacityMax,
                _settings.VisDistAbsMin, _settings.VisDistAbsMax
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
