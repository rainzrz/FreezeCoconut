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
    int       Team,
    bool      IsAlive,
    Vector3[] Bones);

/// <summary>
/// Estado imutável do jogo em uma frame: jogadores + matriz de visão + info local.
/// Publicado pelo GamePollingService e consumido pelo OverlayHost.
/// </summary>
public sealed record GameSnapshot(
    IReadOnlyList<PlayerSnapshot> Players,
    Matrix4x4                     ViewMatrix,
    Vector3                       LocalPlayerPos,
    int                           LocalTeam,
    bool                          IsAttached)
{
    public static readonly GameSnapshot Empty = new(
        System.Array.Empty<PlayerSnapshot>(),
        Matrix4x4.Identity,
        Vector3.Zero,
        0,
        false);
}
