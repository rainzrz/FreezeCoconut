using System;
using FreezeCoconut.Core;
using FreezeCoconut.Game;
using FreezeCoconut.Memory;

namespace FreezeCoconut.Services;

/// <summary>
/// Produz GameSnapshot imutáveis a partir da memória do jogo. Não conhece UI
/// nem Direct2D. Chamado a cada frame pelo OverlayHost.
/// </summary>
public sealed class GamePollingService
{
    private readonly GameMemory _memory;
    private readonly EntityReader _reader;
    private bool _loggedOnce;
    private int _globalsResolvedForPid = -1;

    public Action<string>? Log
    {
        get => _reader.LogCallback;
        set => _reader.LogCallback = value;
    }

    public GamePollingService(GameMemory memory, EntityReader reader)
    {
        _memory = memory;
        _reader = reader;
    }

    public bool Attach() => _memory.Attach();
    public void Detach() => _memory.Detach();
    public bool IsAttached => _memory.IsAttached;

    /// <summary>Lê uma frame completa e retorna o snapshot imutável.</summary>
    public GameSnapshot Poll()
    {
        if (!_memory.IsAttached)
            return GameSnapshot.Empty;

        // Uma vez por processo: globais por assinatura no client.dll carregado.
        // Roda depois de OffsetUpdater.Ready (OverlayHost espera), então prevalece sobre o JSON.
        int pid = _memory.Provider.ProcessId;
        if (_globalsResolvedForPid != pid)
        {
            _globalsResolvedForPid = pid;
            var log = Log ?? (_ => { });
            int n = GlobalResolver.Resolve(_memory.Provider, log);
            log($"Globais por assinatura: {n}/5 aplicados");
        }

        var view = _memory.ReadViewMatrix();
        var players = _reader.ReadPlayers(_memory.Provider, logOnce: !_loggedOnce);
        _loggedOnce = true;

        var bomb = EntityReader.ReadBomb(_memory.Provider);
        float curTime = EntityReader.ReadCurTime(_memory.Provider);

        return new GameSnapshot(
            players,
            view,
            _reader.LocalPlayerPos,
            _reader.LocalTeam,
            IsAttached: true,
            Bomb: bomb,
            CurTime: curTime,
            LocalIndex: _reader.LocalIndex);
    }
}
