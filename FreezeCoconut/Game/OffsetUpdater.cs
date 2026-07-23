using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace FreezeCoconut.Game;

public static class OffsetUpdater
{
    private static readonly string[][] SOURCES = new[]
    {
        // a2x/cs2-dumper costuma ser atualizado mais rápido após patches do CS2.
        new[] {
            "https://raw.githubusercontent.com/a2x/cs2-dumper/main/output/offsets.json",
            "https://raw.githubusercontent.com/a2x/cs2-dumper/main/output/client_dll.json"
        },
        new[] {
            "https://raw.githubusercontent.com/the-anxiety-dev/CS2Offsets/main/offsets.json",
            "https://raw.githubusercontent.com/the-anxiety-dev/CS2Offsets/main/client_dll.json"
        },
    };
    private static readonly string CacheDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "offsets_cache");
    private static readonly string OffsetsCache = Path.Combine(CacheDir, "offsets.json");
    private static readonly string ClientDllCache = Path.Combine(CacheDir, "client_dll.json");

    public static List<string> Logs = new();

    // Sinaliza que Update() já rodou (offsets carregados de rede ou cache).
    public static volatile bool Ready = false;

    // Offsets globais (defaults como fallback)
    public static long dwEntityList = 0x21CCEC8;
    public static long dwLocalPlayerController = 0x22F5028;
    public static long dwViewMatrix = 0x2310F10;
    public static long dwGameEntitySystem_highestEntityIndex = 0x20A0;

    // Offsets de classe
    public static int m_iTeamNum = 1011;
    public static int m_iHealth = 852;
    public static int m_pGameSceneNode = 824;
    public static int m_vecAbsOrigin = 208;
    public static int m_iszPlayerName = 1784;
    public static int m_hPlayerPawn = 2316;
    public static int m_bPawnIsAlive = 2324;
    public static int m_iPawnHealth = 2328;
    public static int m_hController = 5536;
    // m_modelState: offset de CModelState dentro de CSkeletonInstance.
    // Atualizado do dump (CSkeletonInstance.m_modelState). Default = 320 (0x140) do build atual.
    public static int m_modelState = 320;
    // m_pBoneArray: offset do ponteiro do array de bones dentro de CModelState.
    // Não é campo de schema (o dumper documenta à parte); estável em 0x80.
    public static int m_pBoneArray = 0x80;

    private static void L(string msg) => Logs.Add(msg);

    public static bool Update()
    {
        bool updated = false;

        try
        {
            Directory.CreateDirectory(CacheDir);

            using var http = new HttpClient();
            http.Timeout = TimeSpan.FromSeconds(10);

            string? offsetsJson = null;
            string? clientJson = null;

            foreach (var source in SOURCES)
            {
                try
                {
                    offsetsJson = http.GetStringAsync(source[0]).Result;
                    clientJson = http.GetStringAsync(source[1]).Result;
                    File.WriteAllText(OffsetsCache, offsetsJson);
                    File.WriteAllText(ClientDllCache, clientJson);
                    L("Offsets baixados OK");
                    break;
                }
                catch
                {
                    // Tenta próxima fonte
                }
            }

            if (offsetsJson == null && File.Exists(OffsetsCache))
            {
                offsetsJson = File.ReadAllText(OffsetsCache);
                L("Usando cache local");
            }
            if (clientJson == null && File.Exists(ClientDllCache))
                clientJson = File.ReadAllText(ClientDllCache);

            if (offsetsJson != null)
                updated |= ParseOffsets(offsetsJson);
            if (clientJson != null)
            {
                bool cls = ParseClientDll(clientJson);
                updated |= cls;
                L(cls
                    ? $"Offsets de classe OK (m_iTeamNum={m_iTeamNum}, m_hPlayerPawn={m_hPlayerPawn}, m_pGameSceneNode={m_pGameSceneNode}, m_modelState={m_modelState})"
                    : "AVISO: offsets de classe NAO parseados - usando defaults (pode dar Players: 0)");
            }
            else
            {
                L("AVISO: client_dll.json indisponivel - offsets de classe usando defaults");
            }

            if (!updated)
                L("Falha ao atualizar offsets - usando defaults");
        }
        catch (Exception ex)
        {
            L($"Erro: {ex.Message}");
        }

        Ready = true;
        return updated;
    }

    private static bool ParseOffsets(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("client.dll", out var clientDll))
                return false;

            dwEntityList = ReadLong(clientDll, "dwEntityList", dwEntityList);
            dwLocalPlayerController = ReadLong(clientDll, "dwLocalPlayerController", dwLocalPlayerController);
            dwViewMatrix = ReadLong(clientDll, "dwViewMatrix", dwViewMatrix);
            dwGameEntitySystem_highestEntityIndex = ReadLong(clientDll, "dwGameEntitySystem_highestEntityIndex", dwGameEntitySystem_highestEntityIndex);

            L($"EntityList=0x{dwEntityList:X} LocalPlayer=0x{dwLocalPlayerController:X} ViewMatrix=0x{dwViewMatrix:X}");
            return true;
        }
        catch (Exception ex)
        {
            L($"Erro parse offsets: {ex.Message}");
        }
        return false;
    }

    private static bool ParseClientDll(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            int? v;
            v = GetClassOffset(root, "C_BaseEntity", "m_iTeamNum");       if (v.HasValue) m_iTeamNum = v.Value;
            v = GetClassOffset(root, "C_BaseEntity", "m_iHealth");        if (v.HasValue) m_iHealth = v.Value;
            v = GetClassOffset(root, "C_BaseEntity", "m_pGameSceneNode"); if (v.HasValue) m_pGameSceneNode = v.Value;
            v = GetClassOffset(root, "CGameSceneNode", "m_vecAbsOrigin"); if (v.HasValue) m_vecAbsOrigin = v.Value;
            v = GetClassOffset(root, "CBasePlayerController", "m_iszPlayerName"); if (v.HasValue) m_iszPlayerName = v.Value;
            v = GetClassOffset(root, "CCSPlayerController", "m_hPlayerPawn");     if (v.HasValue) m_hPlayerPawn = v.Value;
            v = GetClassOffset(root, "CCSPlayerController", "m_bPawnIsAlive");    if (v.HasValue) m_bPawnIsAlive = v.Value;
            v = GetClassOffset(root, "CCSPlayerController", "m_iPawnHealth");     if (v.HasValue) m_iPawnHealth = v.Value;
            v = GetClassOffset(root, "C_BasePlayerPawn", "m_hController");        if (v.HasValue) m_hController = v.Value;
            // CModelState dentro de CSkeletonInstance — necessário para o skeleton (bones)
            v = GetClassOffset(root, "CSkeletonInstance", "m_modelState");        if (v.HasValue) m_modelState = v.Value;

            return true;
        }
        catch { }
        return false;
    }

    private static int? GetClassOffset(JsonElement root, string className, string fieldName)
    {
        try
        {
            if (root.TryGetProperty("client.dll", out var clientDll)
                && clientDll.TryGetProperty("classes", out var classes)
                && classes.TryGetProperty(className, out var cls)
                && cls.TryGetProperty("fields", out var fields)
                && fields.TryGetProperty(fieldName, out var field))
            {
                return field.GetInt32();
            }
        }
        catch { }
        return null;
    }

    private static long ReadLong(JsonElement parent, string key, long defaultVal)
    {
        try
        {
            if (parent.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.Number)
                return prop.GetInt64();
        }
        catch { }
        return defaultVal;
    }
}
