using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace FreezeCoconut.State;

/// <summary>
/// Ações que uma hotkey pode disparar. Toggles ligam/desligam um bool das configs;
/// ajustes de valor incrementam/decrementam um número dentro dos limites.
/// </summary>
public enum HotkeyAction
{
    ToggleOverlay,
    ToggleEnemies,
    ToggleAllies,
    ToggleSkeleton,
    ToggleBox,
    ToggleRadar,
    ToggleName,
    ToggleWeapon,
    ToggleDistanceFade,
    CleanMode,          // esconde tudo enquanto ligado (screenshot limpo)
    DistanceUp,
    DistanceDown,
    DotRadiusUp,
    DotRadiusDown,
    OpacityUp,
    OpacityDown,
    NextProfile,        // cicla perfis salvos
    ToggleAim,          // liga/desliga a mira assistida
}

/// <summary>
/// Vínculo tecla → ação. VirtualKey é o código VK do Windows (ex.: 0x74 = F5).
/// Enabled permite desativar sem apagar. Serializável (persistido junto às configs).
/// </summary>
public sealed class HotkeyBinding : ObservableObject
{
    private int _virtualKey;
    private HotkeyAction _action;
    private bool _enabled = true;

    public int VirtualKey { get => _virtualKey; set => SetField(ref _virtualKey, value); }
    public HotkeyAction Action { get => _action; set => SetField(ref _action, value); }
    public bool Enabled { get => _enabled; set => SetField(ref _enabled, value); }

    public HotkeyBinding() { }
    public HotkeyBinding(int vk, HotkeyAction action) { _virtualKey = vk; _action = action; }
}

/// <summary>
/// Conjunto default de hotkeys (usado quando não há nada salvo).
/// </summary>
public static class DefaultHotkeys
{
    // Códigos VK do Windows.
    public const int VK_F5 = 0x74, VK_F6 = 0x75, VK_F7 = 0x76, VK_F8 = 0x77;
    public const int VK_F9 = 0x78, VK_F10 = 0x79, VK_F11 = 0x7A, VK_F12 = 0x7B;
    public const int VK_OEM_PLUS = 0xBB, VK_OEM_MINUS = 0xBD;

    public static ObservableCollection<HotkeyBinding> Create() => new(new List<HotkeyBinding>
    {
        new(VK_F7,  HotkeyAction.ToggleSkeleton),
        new(VK_F8,  HotkeyAction.ToggleBox),
        new(VK_F9,  HotkeyAction.ToggleRadar),
        new(VK_F10, HotkeyAction.CleanMode),
        new(VK_F11, HotkeyAction.NextProfile),
        new(VK_OEM_PLUS,  HotkeyAction.DistanceUp),
        new(VK_OEM_MINUS, HotkeyAction.DistanceDown),
    });
}
