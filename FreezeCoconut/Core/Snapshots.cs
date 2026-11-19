using System.Collections.Generic;
using System.Numerics;

namespace FreezeCoconut.Core;

/// <summary>
/// Estado imutável de um jogador lido em uma frame. Records são thread-safe
/// por serem imutáveis — o thread de leitura produz, a UI/render consome.
/// </summary>
public sealed record PlayerSnapshot(
    string    Name,
    Vector3   Origin,
    Vector3   HeadPos,
    int       Health,
    int       Armor,
    string    Weapon,
    int       Team,
    bool      IsAlive,
    Vector3[]? Bones,
    int       Index = 0,          // índice do controller na entity list (estável na partida)
    bool      IsLocal = false,
    ulong     SpottedMask = 0,    // EntitySpottedState_t.m_bSpottedByMask (uint32[2])
    bool      SpottedValid = false);

/// <summary>
/// Estado imutável da bomba plantada (C4) em uma frame. Null quando não há bomba.
/// </summary>
public sealed record BombSnapshot(
    float BlowTime,      // instante absoluto (curtime) em que a bomba explode
    float TimerLength,   // duração total do timer (p/ calcular fração)
    int   Site,          // 0 = A, 1 = B
    bool  BeingDefused,
    float DefuseEnd,     // instante absoluto em que o defuse termina
    float DefuseLength);

/// <summary>
/// Estado imutável do jogo em uma frame: jogadores + matriz de visão + info local.
/// Publicado pelo GamePollingService e consumido pelo OverlayHost.
/// </summary>
public sealed record GameSnapshot(
    IReadOnlyList<PlayerSnapshot> Players,
    Matrix4x4                     ViewMatrix,
    Vector3                       LocalPlayerPos,
    int                           LocalTeam,
    bool                          IsAttached,
    BombSnapshot?                 Bomb = null,
    float                         CurTime = 0f,
    int                           LocalIndex = -1)
{
    public static readonly GameSnapshot Empty = new(
        System.Array.Empty<PlayerSnapshot>(),
        Matrix4x4.Identity,
        Vector3.Zero,
        0,
        false);
}
