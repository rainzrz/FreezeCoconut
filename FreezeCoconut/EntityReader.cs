using System;
using System.Collections.Generic;

public static class EntityReader
{
    public static Action<string>? LogCallback;

    // ── Offsets (atualizados automaticamente via OffsetUpdater) ──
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
    private const int HEAD_OFFSET_Z      = 72;
    private const int IDENTITY_STRIDE    = 112;
    private const int SCAN_LIMIT         = 1024;

    // Índices de bones do CS2 (modelo padrão)
    public static class BoneIndex
    {
        public const int Head      = 6;
        public const int Neck      = 5;
        public const int SpineTop  = 4;
        public const int SpineMid  = 2;
        public const int Pelvis    = 0;
        public const int ShoulderL = 8;
        public const int ShoulderR = 13;
        public const int ElbowL    = 9;
        public const int ElbowR    = 14;
        public const int HandL     = 11;
        public const int HandR     = 16;
        public const int HipL      = 22;
        public const int HipR      = 25;
        public const int KneeL     = 23;
        public const int KneeR     = 26;
        public const int FootL     = 24;
        public const int FootR     = 27;
    }

    public class PlayerInfo
    {
        public string    Name;
        public Vector3   Origin;
        public Vector3   HeadPos;
        public int       Health;
        public int       Team;
        public bool      IsAlive;
        public Vector3[] Bones; // null se não foi possível ler

        public PlayerInfo(string name, Vector3 origin, int health, int team)
        {
            Name    = name;
            Origin  = origin;
            HeadPos = new Vector3(origin.X, origin.Y, origin.Z + HEAD_OFFSET_Z);
            Health  = health;
            Team    = team;
            IsAlive = health > 0;
        }
    }

    private static IntPtr GetEntityByIndex(IDataProvider prov, IntPtr entityList, int index)
    {
        int chunkIndex = (index & 0x7FFF) >> 9;
        int slotInChunk = index & 0x1FF;

        IntPtr listEntry = prov.ReadPtr((IntPtr)((long)entityList + 8L * chunkIndex + 16));
        if (listEntry == IntPtr.Zero) return IntPtr.Zero;

        long identityAddr = (long)listEntry + (long)IDENTITY_STRIDE * slotInChunk;
        return prov.ReadPtr((IntPtr)identityAddr);
    }

    public static int LocalTeam { get; private set; }
    public static Vector3 LocalPlayerPos { get; private set; }

    public static List<PlayerInfo> ReadPlayers(IDataProvider prov, bool logOnce = false)
    {
        var players = new List<PlayerInfo>();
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

        // Diagnóstico: conta em qual etapa cada slot é descartado
        int cNullCtrl = 0, cTeam = 0, cPawnH = 0, cNullPawn = 0, cSceneNode = 0, cPos = 0, cDead = 0, cOk = 0;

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

                var info = new PlayerInfo(name, pos, pawnHp, team);
                info.Bones = ReadBones(prov, sceneNode);
                players.Add(info);
                cOk++;
            }
            catch { }
        }

        if (logOnce)
        {
            LogCallback?.Invoke($"DIAG rejeicoes -> semCtrl:{cNullCtrl} timeInvalido:{cTeam} semPawnH:{cPawnH} semPawn:{cNullPawn} semSceneNode:{cSceneNode} posInvalida:{cPos} morto:{cDead} OK:{cOk}");
            LogCallback?.Invoke($"Players: {players.Count} encontrado(s)");
        }

        return players;
    }

    // Lê posições dos bones via CSkeletonInstance
    // sceneNode = ponteiro para CGameSceneNode (já desreferenciado)
    private static Vector3[] ReadBones(IDataProvider prov, IntPtr sceneNode)
    {
        try
        {
            // sceneNode é CSkeletonInstance; m_modelState é uma struct inline em sceneNode + 0x160
            // dentro de m_modelState, offset 0x80 é o ponteiro para o bone array
            long boneArrayPtrAddr = (long)sceneNode + OffsetUpdater.m_modelState + OffsetUpdater.m_pBoneArray;
            IntPtr boneArrayPtr = prov.ReadPtr((IntPtr)boneArrayPtrAddr);
            if (boneArrayPtr == IntPtr.Zero || (long)boneArrayPtr < 0x10000L) return null;

            int maxBone = 28;
            var bones = new Vector3[maxBone];
            int validos = 0;
            for (int b = 0; b < maxBone; b++)
            {
                // Cada bone = 32 bytes: X(4) Y(4) Z(4) + padding
                long boneAddr = (long)boneArrayPtr + b * 32L;
                Vector3 bonePos = prov.ReadVector3((IntPtr)boneAddr);
                // Bone inválido: marca com NaN e segue. NÃO descarta o esqueleto inteiro
                // (antes, um único bone ruim zerava todos os 28 -> esqueleto incompleto/ausente).
                if (!float.IsFinite(bonePos.X) || !float.IsFinite(bonePos.Y) || !float.IsFinite(bonePos.Z)
                    || MathF.Abs(bonePos.X) > 16384f || MathF.Abs(bonePos.Y) > 16384f || MathF.Abs(bonePos.Z) > 16384f)
                {
                    bones[b] = new Vector3(float.NaN, float.NaN, float.NaN);
                    continue;
                }
                bones[b] = bonePos;
                validos++;
            }
            // Se nenhum bone válido, não vale desenhar
            return validos > 0 ? bones : null;
        }
        catch { return null; }
    }
}
