using System.Collections.Generic;

namespace FreezeCoconut.Game;

/// <summary>
/// Mapeia m_iItemDefinitionIndex (índice estável de definição de item do CS2)
/// para um nome curto e legível da arma. Cobre as armas jogáveis; índices
/// desconhecidos retornam string vazia (a UI simplesmente não mostra nada).
/// </summary>
public static class WeaponNames
{
    private static readonly Dictionary<int, string> Map = new()
    {
        // Pistolas
        { 1, "Deagle" }, { 2, "Dual Berettas" }, { 3, "Five-SeveN" }, { 4, "Glock" },
        { 30, "Tec-9" }, { 32, "P2000" }, { 36, "P250" }, { 61, "USP-S" },
        { 63, "CZ75" }, { 64, "R8 Revolver" },
        // SMGs
        { 17, "MAC-10" }, { 19, "P90" }, { 23, "MP5-SD" }, { 24, "UMP-45" },
        { 26, "Bizon" }, { 33, "MP7" }, { 34, "MP9" },
        // Rifles
        { 7, "AK-47" }, { 8, "AUG" }, { 10, "FAMAS" }, { 13, "Galil AR" },
        { 16, "M4A4" }, { 60, "M4A1-S" }, { 39, "SG 553" },
        // Snipers
        { 9, "AWP" }, { 11, "G3SG1" }, { 38, "SCAR-20" }, { 40, "SSG 08" },
        // Heavy
        { 14, "M249" }, { 28, "Negev" }, { 25, "XM1014" }, { 27, "MAG-7" },
        { 29, "Sawed-Off" }, { 35, "Nova" },
        // Granadas / equip
        { 43, "Flashbang" }, { 44, "HE Grenade" }, { 45, "Smoke" }, { 46, "Molotov" },
        { 47, "Decoy" }, { 48, "Incendiary" }, { 49, "C4" }, { 31, "Taser" },
        // Facas (várias def indexes, agrupadas)
        { 42, "Faca" }, { 59, "Faca" }, { 41, "Faca" },
    };

    public static string Get(int defIndex)
        => Map.TryGetValue(defIndex, out var name) ? name : "";
}
