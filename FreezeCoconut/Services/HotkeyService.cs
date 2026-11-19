using System;
using System.Collections.Generic;
using FreezeCoconut.Rendering;
using FreezeCoconut.State;

namespace FreezeCoconut.Services;

/// <summary>
/// Registra as hotkeys customizáveis na HWND do overlay e aplica suas ações em
/// OverlaySettings quando pressionadas. Ids dinâmicos começam em 100 (0/1/2 são
/// reservados para o F5/F6 fixos do OverlayWindow). Re-registra quando a coleção
/// de bindings muda.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private const int BaseId = 100;

    private readonly OverlayWindow _overlay;
    private readonly OverlaySettings _settings;
    private readonly Dictionary<int, HotkeyBinding> _byId = new();

    /// <summary>Disparado quando a ação NextProfile é acionada.</summary>
    public event Action? NextProfileRequested;

    public HotkeyService(OverlayWindow overlay, OverlaySettings settings)
    {
        _overlay = overlay;
        _settings = settings;
        _overlay.HotkeyPressed += OnHotkeyPressed;
        _settings.Hotkeys.CollectionChanged += (_, _) => Rebind();
    }

    /// <summary>Registra todas as bindings ativas. Chame após o overlay ter handle.</summary>
    public void Rebind()
    {
        foreach (var existingId in _byId.Keys) _overlay.UnregisterDynamicHotkey(existingId);
        _byId.Clear();

        int nextId = BaseId;
        foreach (var b in _settings.Hotkeys)
        {
            if (!b.Enabled || b.VirtualKey == 0) continue;
            if (_overlay.RegisterDynamicHotkey(nextId, (uint)b.VirtualKey))
            {
                _byId[nextId] = b;
                nextId++;
            }
        }
    }

    private void OnHotkeyPressed(int id)
    {
        if (!_byId.TryGetValue(id, out var b)) return;
        Apply(b.Action);
    }

    private void Apply(HotkeyAction action)
    {
        var s = _settings;
        switch (action)
        {
            case HotkeyAction.ToggleOverlay:      s.ShowOverlay   = !s.ShowOverlay; break;
            case HotkeyAction.ToggleEnemies:      s.ShowEnemies   = !s.ShowEnemies; break;
            case HotkeyAction.ToggleAllies:       s.ShowAllies    = !s.ShowAllies; break;
            case HotkeyAction.ToggleSkeleton:     s.ShowSkeleton  = !s.ShowSkeleton; break;
            case HotkeyAction.ToggleBox:          s.ShowBox       = !s.ShowBox; break;
            case HotkeyAction.ToggleRadar:        s.ShowRadar     = !s.ShowRadar; break;
            case HotkeyAction.ToggleName:         s.ShowName      = !s.ShowName; break;
            case HotkeyAction.ToggleWeapon:       s.ShowWeapon    = !s.ShowWeapon; break;
            case HotkeyAction.ToggleDistanceFade: s.DistanceFade  = !s.DistanceFade; break;
            case HotkeyAction.CleanMode:          s.CleanMode     = !s.CleanMode; break;
            case HotkeyAction.ToggleAim:          s.AimEnabled    = !s.AimEnabled; break;

            case HotkeyAction.DistanceUp:   s.VisDistMax = Clamp(s.VisDistMax + 10, s.VisDistAbsMin, s.VisDistAbsMax); break;
            case HotkeyAction.DistanceDown: s.VisDistMax = Clamp(s.VisDistMax - 10, s.VisDistAbsMin, s.VisDistAbsMax); break;
            case HotkeyAction.DotRadiusUp:   s.DotRadius = ClampF(s.DotRadius + 1f, s.DotRadiusMin, s.DotRadiusMax); break;
            case HotkeyAction.DotRadiusDown: s.DotRadius = ClampF(s.DotRadius - 1f, s.DotRadiusMin, s.DotRadiusMax); break;
            case HotkeyAction.OpacityUp:   s.Opacity = ClampF(s.Opacity + 0.05f, s.OpacityMin, s.OpacityMax); break;
            case HotkeyAction.OpacityDown: s.Opacity = ClampF(s.Opacity - 0.05f, s.OpacityMin, s.OpacityMax); break;

            case HotkeyAction.NextProfile: NextProfileRequested?.Invoke(); break;
        }
    }

    private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;
    private static float ClampF(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

    public void Dispose()
    {
        _overlay.HotkeyPressed -= OnHotkeyPressed;
        foreach (var existingId in _byId.Keys) _overlay.UnregisterDynamicHotkey(existingId);
        _byId.Clear();
    }
}
