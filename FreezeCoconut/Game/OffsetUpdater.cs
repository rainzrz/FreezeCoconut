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

    // Offsets globais (RVA no client.dll). Ordem de precedência: assinatura no módulo
    // carregado (GlobalResolver, no attach) > JSON baixado/cache > estes defaults antigos.
    public static long dwEntityList = 0x21CCEC8;
    public static long dwLocalPlayerController = 0x22F5028;
    public static long dwViewMatrix = 0x2310F10;
    public static long dwGameEntitySystem_highestEntityIndex = 0x20A0;
    // dwPlantedC4: guarda o próprio C_PlantedC4* (cabeça de lista ligada), NÃO um CUtlVector.
    // Medido na build 2000946 (docs/re/c4-e-globalvars.md).
    public static long dwPlantedC4 = 0x236A758;
    // Próxima C4 da lista: *(c4 + 0x1280). Nó embutido em +0x1270. Não é campo de schema;
    // medido na build 2000946 em FUN_180ca3af0 (head = this[0x250]) e FUN_1807ddf20.
    public const int OFF_PLANTEDC4_NEXT = 0x1280;
    // dwGlobalVars: ponteiro para CGlobalVarsBase (curtime, etc.).
    public static long dwGlobalVars = 0x2091AE0;
    // curtime dentro de CGlobalVarsBase. Build 2000946: +0x30 = curtime (347 usos em
    // comparações/subtrações de prazo), +0x34 = frametime (multiplicações por Δt).
    // docs/re/c4-e-globalvars.md.
    public const int OFF_GLOBALVARS_CURTIME = 0x30;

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

    // ── Armadura + arma (pawn) ──
    public static int m_ArmorValue = 7324;      // C_CSPlayerPawn.m_ArmorValue
    public static int m_pWeaponServices = 0x12F0; // C_BasePlayerPawn.m_pWeaponServices (build 2000946)
    public static int m_hActiveWeapon = 0x60;    // CPlayer_WeaponServices.m_hActiveWeapon — offset DENTRO do weapon services
    public static int m_AttributeManager = 4520; // C_EconEntity.m_AttributeManager
    public static int m_Item = 80;              // C_AttributeContainer.m_Item
    public static int m_iItemDefinitionIndex = 442; // C_EconItemView.m_iItemDefinitionIndex (ushort)

    // ── Visibilidade (mira "Apenas visíveis") ──
    // Só vêm do client_dll.json baixado; -1 = não resolvido (o filtro de visibilidade
    // então descarta todos os alvos). Não medidos na build 2000946.
    public static int m_entitySpottedState = -1; // C_CSPlayerPawn.m_entitySpottedState
    public static int m_bSpottedByMask = -1;     // EntitySpottedState_t.m_bSpottedByMask (uint32[2])
    // Bit do jogador local na máscara = índice do controller local − SPOTTED_BIT_BASE.
    // ASSUMIDO (não medido): bit 0 = slot 1 da entity list. Confirmar no jogo com um bot
    // à vista: o log DIAG da mira mostra a máscara e o índice local.
    public const int SPOTTED_BIT_BASE = 1;

    // ── Bomba plantada (C_PlantedC4) ──
    public static int m_bBombTicking = 4512;
    public static int m_nBombSite = 4516;
    public static int m_flC4Blow = 4560;
    public static int m_flTimerLength = 4568;
    public static int m_bBeingDefused = 4572;
    public static int m_flDefuseLength = 4588;
    public static int m_flDefuseCountDown = 4592;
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
            dwPlantedC4 = ReadLong(clientDll, "dwPlantedC4", dwPlantedC4);
            dwGlobalVars = ReadLong(clientDll, "dwGlobalVars", dwGlobalVars);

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

            // Armadura + arma
            v = GetClassOffset(root, "C_CSPlayerPawn", "m_ArmorValue");           if (v.HasValue) m_ArmorValue = v.Value;
            v = GetClassOffset(root, "C_BasePlayerPawn", "m_pWeaponServices");    if (v.HasValue) m_pWeaponServices = v.Value;
            v = GetClassOffset(root, "CPlayer_WeaponServices", "m_hActiveWeapon"); if (v.HasValue) m_hActiveWeapon = v.Value;
            v = GetClassOffset(root, "C_EconEntity", "m_AttributeManager");       if (v.HasValue) m_AttributeManager = v.Value;
            v = GetClassOffset(root, "C_AttributeContainer", "m_Item");           if (v.HasValue) m_Item = v.Value;
            v = GetClassOffset(root, "C_EconItemView", "m_iItemDefinitionIndex"); if (v.HasValue) m_iItemDefinitionIndex = v.Value;

            // Visibilidade
            v = GetClassOffset(root, "C_CSPlayerPawn", "m_entitySpottedState");   if (v.HasValue) m_entitySpottedState = v.Value;
            v = GetClassOffset(root, "EntitySpottedState_t", "m_bSpottedByMask"); if (v.HasValue) m_bSpottedByMask = v.Value;

            // Bomba plantada
            v = GetClassOffset(root, "C_PlantedC4", "m_bBombTicking");      if (v.HasValue) m_bBombTicking = v.Value;
            v = GetClassOffset(root, "C_PlantedC4", "m_nBombSite");         if (v.HasValue) m_nBombSite = v.Value;
            v = GetClassOffset(root, "C_PlantedC4", "m_flC4Blow");         if (v.HasValue) m_flC4Blow = v.Value;
            v = GetClassOffset(root, "C_PlantedC4", "m_flTimerLength");     if (v.HasValue) m_flTimerLength = v.Value;
            v = GetClassOffset(root, "C_PlantedC4", "m_bBeingDefused");     if (v.HasValue) m_bBeingDefused = v.Value;
            v = GetClassOffset(root, "C_PlantedC4", "m_flDefuseLength");    if (v.HasValue) m_flDefuseLength = v.Value;
            v = GetClassOffset(root, "C_PlantedC4", "m_flDefuseCountDown"); if (v.HasValue) m_flDefuseCountDown = v.Value;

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
