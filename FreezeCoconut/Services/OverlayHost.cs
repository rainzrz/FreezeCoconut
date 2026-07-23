using System;
using System.Runtime.InteropServices;
using System.Threading;
using FreezeCoconut.Game;
using FreezeCoconut.Rendering;
using FreezeCoconut.State;

namespace FreezeCoconut.Services;

/// <summary>
/// Orquestra o loop de render: sincroniza a janela do overlay com o CS2, pede
/// snapshots ao GamePollingService e desenha a cena. Roda em thread própria,
/// desacoplada das UIs.
/// </summary>
public sealed class OverlayHost
{
    [DllImport("user32.dll")] private static extern IntPtr FindWindow(string? cls, string? title);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd, ref System.Drawing.Point pt);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out System.Drawing.Rectangle r);

    private readonly OverlayWindow _overlay;
    private readonly IOverlayScene _scene;
    private readonly GamePollingService _polling;
    private readonly OverlaySettings _settings;

    private Thread? _thread;
    private volatile bool _running;

    public OverlayHost(OverlayWindow overlay, IOverlayScene scene,
        GamePollingService polling, OverlaySettings settings)
    {
        _overlay = overlay;
        _scene = scene;
        _polling = polling;
        _settings = settings;
    }

    public void Start()
    {
        if (_running) return;
        _running = true;
        _thread = new Thread(Loop) { IsBackground = true, Name = "OverlayRender" };
        _thread.Start();
    }

    public void Stop() => _running = false;

    private void Loop()
    {
        while (!_overlay.IsReady && _running) Thread.Sleep(10);

        // Espera os offsets carregarem antes de ler entidades (evita race).
        while (!OffsetUpdater.Ready && _running) Thread.Sleep(10);

        int syncCounter = 0;
        var rng = new Random();

        while (_running && !_overlay.IsDisposed)
        {
            try
            {
                // Re-sincroniza tamanho/posição da janela do CS2 a cada ~2s
                if (syncCounter++ % 250 == 0)
                    SyncToGameWindow();

                var snapshot = _polling.Poll();

                _overlay.BeginFrame();
                _scene.Draw(_overlay, snapshot, _settings);
                _overlay.EndFrame();
            }
            catch (Exception ex)
            {
                FreezeCoconut.CrashLog.Write("OverlayHost.Loop", ex);
                Thread.Sleep(50);
            }

            Thread.Sleep(6 + rng.Next(7));
        }
    }

    private void SyncToGameWindow()
    {
        IntPtr hw = FindWindow(null, "Counter-Strike 2");
        if (hw == IntPtr.Zero) return;

        if (GetClientRect(hw, out var r) && r.Width > 0 && r.Height > 0)
            _overlay.SyncSize(r.Width, r.Height);

        var pt = new System.Drawing.Point(0, 0);
        ClientToScreen(hw, ref pt);
        // Ignora posição de janela minimizada (~ -32000)
        if (pt.X > -30000 && pt.Y > -30000)
            _overlay.SyncPosition(pt);
    }
}
