using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace FreezeCoconut.State;

/// <summary>
/// Perfis de configuração: salva/carrega presets nomeados em
/// %AppData%\FreezeCoconut\profiles\&lt;nome&gt;.json. Cada perfil é um snapshot
/// completo de OverlaySettings. Aplicar um perfil copia seus valores para a
/// instância viva de OverlaySettings (mantendo a mesma referência observável).
/// </summary>
public sealed class ProfileStore
{
    private static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FreezeCoconut", "profiles");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        IncludeFields = false,
    };

    public IReadOnlyList<string> List()
    {
        try
        {
            if (!Directory.Exists(Dir)) return Array.Empty<string>();
            return Directory.GetFiles(Dir, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(n => !string.IsNullOrEmpty(n))
                .Select(n => n!)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch { return Array.Empty<string>(); }
    }

    /// <summary>Salva os valores atuais de <paramref name="settings"/> como perfil.</summary>
    public void Save(string name, OverlaySettings settings)
    {
        string safe = Sanitize(name);
        if (safe.Length == 0) return;
        try
        {
            Directory.CreateDirectory(Dir);
            string json = JsonSerializer.Serialize(settings, JsonOpts);
            File.WriteAllText(Path.Combine(Dir, safe + ".json"), json);
        }
        catch { }
    }

    /// <summary>Carrega o perfil e copia seus valores para <paramref name="target"/>.</summary>
    public bool Apply(string name, OverlaySettings target)
    {
        string safe = Sanitize(name);
        string path = Path.Combine(Dir, safe + ".json");
        if (!File.Exists(path)) return false;
        try
        {
            var loaded = JsonSerializer.Deserialize<OverlaySettings>(File.ReadAllText(path), JsonOpts);
            if (loaded == null) return false;
            CopyInto(loaded, target);
            return true;
        }
        catch { return false; }
    }

    public void Delete(string name)
    {
        try
        {
            string path = Path.Combine(Dir, Sanitize(name) + ".json");
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }

    /// <summary>Nome do próximo perfil na lista (ciclo), ou null se não há perfis.</summary>
    public string? NextAfter(string? current)
    {
        var all = List();
        if (all.Count == 0) return null;
        if (current == null) return all[0];
        int idx = all.ToList().FindIndex(n => n.Equals(current, StringComparison.OrdinalIgnoreCase));
        return all[(idx + 1) % all.Count];
    }

    // Copia todas as propriedades gravaveis do source para o target vivo (dispara
    // PropertyChanged em cada uma → persistência + ponte reagem normalmente).
    private static void CopyInto(OverlaySettings src, OverlaySettings dst)
    {
        dst.ShowEnemies = src.ShowEnemies;
        dst.ShowAllies = src.ShowAllies;
        dst.ShowOverlay = src.ShowOverlay;
        dst.ShowHpBar = src.ShowHpBar;
        dst.ShowName = src.ShowName;
        dst.ShowDistance = src.ShowDistance;
        dst.ShowMarker = src.ShowMarker;
        dst.ShowSkeleton = src.ShowSkeleton;
        dst.ShowArmor = src.ShowArmor;
        dst.ShowWeapon = src.ShowWeapon;
        dst.DistanceFade = src.DistanceFade;
        dst.ShowRadar = src.ShowRadar;
        dst.RadarSize = src.RadarSize;
        dst.RadarScale = src.RadarScale;
        dst.ShowBombTimer = src.ShowBombTimer;
        dst.Marker = src.Marker;
        dst.ShowBox = src.ShowBox;
        dst.BoxStyle = src.BoxStyle;
        dst.BoxColorIndex = src.BoxColorIndex;
        dst.AccentColor = src.AccentColor;
        dst.DotRadius = src.DotRadius;
        dst.Opacity = src.Opacity;
        dst.VisDistMin = src.VisDistMin;
        dst.VisDistMax = src.VisDistMax;
        dst.EnemyColorIndex = src.EnemyColorIndex;
        dst.AllyColorIndex = src.AllyColorIndex;
        dst.SkeletonColorIndex = src.SkeletonColorIndex;
        dst.AimEnabled = src.AimEnabled;
        dst.AimKey = src.AimKey;
        dst.AimHitbox = src.AimHitbox;
        dst.AimHitboxMask = src.AimHitboxMask;
        dst.AimFov = src.AimFov;
        dst.AimSmooth = src.AimSmooth;
        dst.AimDynamicFov = src.AimDynamicFov;
        dst.AimFovCurve = src.AimFovCurve;
        dst.AimFovNear = src.AimFovNear;
        dst.AimFovFar = src.AimFovFar;
        dst.AimDrawFov = src.AimDrawFov;
        dst.AimSticky = src.AimSticky;
        dst.AimVisibleOnly = src.AimVisibleOnly;
        dst.AimSensitivity = src.AimSensitivity;
        // Hotkeys não fazem parte do perfil (são globais), então não são copiadas.
    }

    private static string Sanitize(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "";
        var invalid = Path.GetInvalidFileNameChars();
        var chars = name.Trim().Where(c => Array.IndexOf(invalid, c) < 0).ToArray();
        return new string(chars).Trim();
    }
}
