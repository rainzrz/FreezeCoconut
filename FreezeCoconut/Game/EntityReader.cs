using System;
using System.Collections.Generic;
using System.Numerics;
using FreezeCoconut.Core;
using FreezeCoconut.Memory;

namespace FreezeCoconut.Game;

/// <summary>
/// Percorre a lista de entidades do CS2, resolve controller→pawn e produz
/// PlayerSnapshot imutáveis. Não depende de configurações de UI.
/// </summary>
public sealed class EntityReader
{
    public Action<string>? LogCallback;

    private const int HEAD_OFFSET_Z   = 72;
    private const int IDENTITY_STRIDE = 112;
    private const int SCAN_LIMIT      = 1024;

    private static long OFF_ENTITY_LIST       => OffsetUpdater.dwEntityList;
    private static long OFF_LOCAL_PLAYER_CTRL => OffsetUpdater.dwLocalPlayerController;
    private static int OFF_TEAM_NUM      => OffsetUpdater.m_iTeamNum;
    private static int OFF_HEALTH        => OffsetUpdater.m_iHealth;
    private static int OFF_SCENE_NODE    => OffsetUpdater.m_pGameSceneNode;
    private static int OFF_ABS_ORIGIN    => OffsetUpdater.m_vecAbsOrigin;
    private static int OFF_PLAYER_NAME   => OffsetUpdater.m_iszPlayerName;
    private static int OFF_PLAYER_PAWN   => OffsetUpdater.m_hPlayerPawn;
    private static int OFF_PAWN_IS_ALIVE => OffsetUpdater.m_bPawnIsAlive;
    private static int OFF_PAWN_HEALTH   => OffsetUpdater.m_iPawnHealth;
    private static int OFF_ARMOR         => OffsetUpdater.m_ArmorValue;
    private static int OFF_WEAPON_SERVICES => OffsetUpdater.m_pWeaponServices;
    private static int OFF_ACTIVE_WEAPON => OffsetUpdater.m_hActiveWeapon;

    // Faixa de ponteiros de modo usuário x64 plausíveis para objetos do jogo.
    private static bool IsUserPtr(IntPtr p) => (long)p >= 0x10000L && (long)p < 0x7FFF_FFFF_0000L;

    // Índices de bones do modelo de jogador do CS2 (game_bones padrão)
    public static class BoneIndex
    {
        public const int Head = 6, Neck = 5, SpineTop = 4, SpineMid = 2, Pelvis = 0;
        public const int ShoulderL = 8,  ElbowL = 9,  HandL = 10;
        public const int ShoulderR = 13, ElbowR = 14, HandR = 15;
        public const int HipL = 25, KneeL = 26, FootL = 27;
        public const int HipR = 22, KneeR = 23, FootR = 24;
    }

    public int LocalTeam { get; private set; }
    /// <summary>Índice do controller local na entity list; -1 se não achado nesta frame.</summary>
    public int LocalIndex { get; private set; } = -1;
    public Vector3 LocalPlayerPos { get; private set; }

    private static IntPtr GetEntityByIndex(IDataProvider prov, IntPtr entityList, int index)
    {
        int chunkIndex = (index & 0x7FFF) >> 9;
        int slotInChunk = index & 0x1FF;

        IntPtr listEntry = prov.ReadPtr((IntPtr)((long)entityList + 8L * chunkIndex + 16));
        if (listEntry == IntPtr.Zero) return IntPtr.Zero;

        long identityAddr = (long)listEntry + (long)IDENTITY_STRIDE * slotInChunk;
        return prov.ReadPtr((IntPtr)identityAddr);
    }

    public List<PlayerSnapshot> ReadPlayers(IDataProvider prov, bool logOnce = false)
    {
        var players = new List<PlayerSnapshot>();
        IntPtr clientBase = prov.ClientBase;

        IntPtr entityList = prov.ReadPtr((IntPtr)((long)clientBase + OFF_ENTITY_LIST));
        if (entityList == IntPtr.Zero)
        {
            if (logOnce)
                LogCallback?.Invoke($"FALHA: entityList NULO em clientBase(0x{(long)clientBase:X})+dwEntityList(0x{OFF_ENTITY_LIST:X}) -> dwEntityList provavelmente errado");
            return players;
        }

        // Lê time e posição do jogador local
        IntPtr myCtrl = prov.ReadPtr((IntPtr)((long)clientBase + OFF_LOCAL_PLAYER_CTRL));
        if (myCtrl != IntPtr.Zero)
        {
            LocalTeam = prov.ReadInt32((IntPtr)((long)myCtrl + OFF_TEAM_NUM)) & 0xFF;

            int myPawnHandle = prov.ReadInt32((IntPtr)((long)myCtrl + OFF_PLAYER_PAWN));
            if (myPawnHandle != 0 && myPawnHandle != -1)
            {
                IntPtr myPawn = GetEntityByIndex(prov, entityList, myPawnHandle & 0x7FFF);
                if (myPawn != IntPtr.Zero)
                {
                    IntPtr sn = prov.ReadPtr((IntPtr)((long)myPawn + OFF_SCENE_NODE));
                    if (sn != IntPtr.Zero)
                        LocalPlayerPos = prov.ReadVector3((IntPtr)((long)sn + OFF_ABS_ORIGIN));
                }
            }
        }

        if (logOnce)
            LogCallback?.Invoke($"entityList: 0x{entityList:X}, localCtrl: 0x{myCtrl:X}, LocalTeam={LocalTeam}");

        LocalIndex = -1;
        int cNullCtrl = 0, cTeam = 0, cPawnH = 0, cNullPawn = 0, cSceneNode = 0, cPos = 0, cDead = 0, cOk = 0, cBones = 0;

        for (int i = 1; i < SCAN_LIMIT; i++)
        {
            try
            {
                IntPtr controller = GetEntityByIndex(prov, entityList, i);
                if (controller == IntPtr.Zero) { cNullCtrl++; continue; }
                long ca = (long)controller;
                if (ca < 0x10000L) { cNullCtrl++; continue; }

                int team = prov.ReadInt32((IntPtr)(ca + OFF_TEAM_NUM)) & 0xFF;
                if (team != 2 && team != 3) { cTeam++; continue; }

                int hPawn = prov.ReadInt32((IntPtr)(ca + OFF_PLAYER_PAWN));
                if (hPawn == -1 || hPawn == 0) { cPawnH++; continue; }

                IntPtr pawn = GetEntityByIndex(prov, entityList, hPawn & 0x7FFF);
                if (pawn == IntPtr.Zero) { cNullPawn++; continue; }
                long pa = (long)pawn;
                if (pa < 0x10000L) { cNullPawn++; continue; }

                IntPtr sceneNode = prov.ReadPtr((IntPtr)(pa + OFF_SCENE_NODE));
                if (sceneNode == IntPtr.Zero) { cSceneNode++; continue; }
                long sna = (long)sceneNode;
                if (sna < 0x10000L) { cSceneNode++; continue; }

                Vector3 pos = prov.ReadVector3((IntPtr)(sna + OFF_ABS_ORIGIN));
                if (!float.IsFinite(pos.X) || !float.IsFinite(pos.Y) || !float.IsFinite(pos.Z)) { cPos++; continue; }
                if (MathF.Abs(pos.X) > 16384f || MathF.Abs(pos.Y) > 16384f || MathF.Abs(pos.Z) > 16384f) { cPos++; continue; }
                if (pos.X == 0f && pos.Y == 0f && pos.Z == 0f) { cPos++; continue; }

                string name = prov.ReadString((IntPtr)(ca + OFF_PLAYER_NAME));
                bool alive = prov.ReadBool((IntPtr)(ca + OFF_PAWN_IS_ALIVE));
                int pawnHp = prov.ReadInt32((IntPtr)(ca + OFF_PAWN_HEALTH));

                if (pawnHp <= 0 || pawnHp > 200)
                {
                    int directHp = prov.ReadInt32((IntPtr)(pa + OFF_HEALTH));
                    if (directHp > 0 && directHp <= 200) pawnHp = directHp;
                    else pawnHp = alive ? 100 : 0;
                }

                if (!alive) { cDead++; continue; }

                if (name.Length == 0)
                    name = team == 3 ? "CT" : "T";

                int armor = prov.ReadInt32((IntPtr)(pa + OFF_ARMOR));
                if (armor < 0 || armor > 100) armor = 0;
                string weapon = ReadActiveWeapon(prov, entityList, pawn);

                var head = new Vector3(pos.X, pos.Y, pos.Z + HEAD_OFFSET_Z);
                var bones = ReadBones(prov, sceneNode);
                if (bones != null) cBones++;

                bool isLocal = controller == myCtrl;
                if (isLocal) LocalIndex = i;

                ulong spotted = 0;
                bool spottedValid = false;
                if (OffsetUpdater.m_entitySpottedState >= 0 && OffsetUpdater.m_bSpottedByMask >= 0)
                {
                    long maskAddr = pa + OffsetUpdater.m_entitySpottedState + OffsetUpdater.m_bSpottedByMask;
                    spottedValid = prov.TryReadUInt64((IntPtr)maskAddr, out spotted);
                }

                players.Add(new PlayerSnapshot(name, pos, head, pawnHp, armor, weapon, team, alive, bones,
                    i, isLocal, spotted, spottedValid));
                cOk++;
            }
            catch { }
        }

        if (logOnce)
        {
            LogCallback?.Invoke($"DIAG rejeicoes -> semCtrl:{cNullCtrl} timeInvalido:{cTeam} semPawnH:{cPawnH} semPawn:{cNullPawn} semSceneNode:{cSceneNode} posInvalida:{cPos} morto:{cDead} OK:{cOk}");
            LogCallback?.Invoke($"Players: {players.Count} encontrado(s) | com skeleton: {cBones} (m_modelState={OffsetUpdater.m_modelState})");
        }

        return players;
    }

    /// <summary>
    /// Lê posições dos bones. Bones inválidos são marcados com NaN (não descarta
    /// o esqueleto inteiro). Retorna null se nenhum bone válido.
    /// </summary>
    private static Vector3[]? ReadBones(IDataProvider prov, IntPtr sceneNode)
    {
        try
        {
            long boneArrayPtrAddr = (long)sceneNode + OffsetUpdater.m_modelState + OffsetUpdater.m_pBoneArray;
            IntPtr boneArrayPtr = prov.ReadPtr((IntPtr)boneArrayPtrAddr);
            if (boneArrayPtr == IntPtr.Zero || (long)boneArrayPtr < 0x10000L) return null;

            const int maxBone = 28;
            var bones = new Vector3[maxBone];

            static bool Bad(Vector3 p) =>
                !float.IsFinite(p.X) || !float.IsFinite(p.Y) || !float.IsFinite(p.Z)
                || MathF.Abs(p.X) > 16384f || MathF.Abs(p.Y) > 16384f || MathF.Abs(p.Z) > 16384f
                || (p.X == 0f && p.Y == 0f && p.Z == 0f); // bone na origem = inválido (linhas fantasma)

            // Referência: pelvis (bone 0). Bones muito distantes dele são lixo.
            Vector3 pelvis = prov.ReadVector3((IntPtr)((long)boneArrayPtr + BoneIndex.Pelvis * 32L));
            bool hasPelvis = !Bad(pelvis);

            int validos = 0;
            for (int b = 0; b < maxBone; b++)
            {
                Vector3 bonePos = prov.ReadVector3((IntPtr)((long)boneArrayPtr + b * 32L));
                // Um jogador cabe em ~150 unidades; bone a >200u do pelvis é inválido
                if (Bad(bonePos) || (hasPelvis && Vector3.Distance(bonePos, pelvis) > 200f))
                {
                    bones[b] = new Vector3(float.NaN, float.NaN, float.NaN);
                    continue;
                }
                bones[b] = bonePos;
                validos++;
            }
            return validos > 0 ? bones : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// Resolve a arma ativa do pawn: m_pWeaponServices → m_hActiveWeapon (handle) →
    /// entidade da arma → m_AttributeManager.m_Item.m_iItemDefinitionIndex → nome.
    /// "" se não resolver.
    /// </summary>
    private static string ReadActiveWeapon(IDataProvider prov, IntPtr entityList, IntPtr pawn)
    {
        try
        {
            IntPtr services = prov.ReadPtr((IntPtr)((long)pawn + OFF_WEAPON_SERVICES));
            if (!IsUserPtr(services)) return "";

            int hWeapon = prov.ReadInt32((IntPtr)((long)services + OFF_ACTIVE_WEAPON));
            if (hWeapon == 0 || hWeapon == -1) return "";

            IntPtr weapon = GetEntityByIndex(prov, entityList, hWeapon & 0x7FFF);
            if (weapon == IntPtr.Zero || (long)weapon < 0x10000L) return "";

            long defIdxAddr = (long)weapon + OffsetUpdater.m_AttributeManager
                              + OffsetUpdater.m_Item + OffsetUpdater.m_iItemDefinitionIndex;
            int defIndex = prov.ReadUInt16((IntPtr)defIdxAddr);
            return WeaponNames.Get(defIndex);
        }
        catch { return ""; }
    }

    private const int MAX_PLANTED_C4 = 4;

    /// <summary>
    /// Lê a bomba plantada. dwPlantedC4 guarda o próprio C_PlantedC4* (cabeça de uma
    /// lista ligada, próxima em +OFF_PLANTEDC4_NEXT); usa a primeira com m_bBombTicking.
    /// Retorna null se não há bomba armada. Não lança — falha vira null.
    /// </summary>
    public static BombSnapshot? ReadBomb(IDataProvider prov)
    {
        try
        {
            IntPtr c4 = prov.ReadPtr((IntPtr)((long)prov.ClientBase + OffsetUpdater.dwPlantedC4));
            for (int i = 0; i < MAX_PLANTED_C4 && IsUserPtr(c4); i++)
            {
                if (prov.ReadBool((IntPtr)((long)c4 + OffsetUpdater.m_bBombTicking)))
                    return ReadBombFields(prov, c4);
                IntPtr next = prov.ReadPtr((IntPtr)((long)c4 + OffsetUpdater.OFF_PLANTEDC4_NEXT));
                if (next == c4) break; // lista corrompida/autorreferente
                c4 = next;
            }
            return null;
        }
        catch { return null; }
    }

    private static BombSnapshot? ReadBombFields(IDataProvider prov, IntPtr c4)
    {
        try
        {
            float blow      = prov.ReadFloat((IntPtr)((long)c4 + OffsetUpdater.m_flC4Blow));
            float timerLen  = prov.ReadFloat((IntPtr)((long)c4 + OffsetUpdater.m_flTimerLength));
            int   site      = prov.ReadInt32((IntPtr)((long)c4 + OffsetUpdater.m_nBombSite));
            bool  defusing  = prov.ReadBool((IntPtr)((long)c4 + OffsetUpdater.m_bBeingDefused));
            float defuseLen = prov.ReadFloat((IntPtr)((long)c4 + OffsetUpdater.m_flDefuseLength));
            float defuseEnd = prov.ReadFloat((IntPtr)((long)c4 + OffsetUpdater.m_flDefuseCountDown));

            if (!float.IsFinite(blow) || blow <= 0f) return null;
            return new BombSnapshot(blow, timerLen, site, defusing, defuseEnd, defuseLen);
        }
        catch { return null; }
    }

    /// <summary>Lê curtime (CGlobalVarsBase.m_flCurTime) via dwGlobalVars.</summary>
    public static float ReadCurTime(IDataProvider prov)
    {
        try
        {
            IntPtr gv = prov.ReadPtr((IntPtr)((long)prov.ClientBase + OffsetUpdater.dwGlobalVars));
            if (!IsUserPtr(gv)) return 0f;
            float t = prov.ReadFloat((IntPtr)((long)gv + OffsetUpdater.OFF_GLOBALVARS_CURTIME));
            // curtime de partida: finito, positivo e abaixo de ~1 ano de servidor ligado.
            return float.IsFinite(t) && t > 0f && t < 3.2e7f ? t : 0f;
        }
        catch { return 0f; }
    }
}
