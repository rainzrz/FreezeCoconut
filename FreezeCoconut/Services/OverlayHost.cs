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
    private readonly AimAssistService? _aim;

    /// <summary>Log do alinhamento com a janela do jogo.</summary>
    public Action<string>? Log;

    private Thread? _thread;
    private volatile bool _running;

    public OverlayHost(OverlayWindow overlay, IOverlayScene scene,
        GamePollingService polling, OverlaySettings settings, AimAssistService? aim = null)
    {
        _aim = aim;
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
                // Re-alinha com a área cliente do CS2 a cada ~0,5 s
                if (syncCounter++ % 50 == 0)
                    SyncToGameWindow();

                var snapshot = _polling.Poll();
                _aim?.Update(snapshot);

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
        if (!GetClientRect(hw, out var r)) return;

        // GetClientRect preenche um RECT {left, top, right, bottom}; left/top são sempre 0,
        // então right/bottom (lidos em Width/Height) são a largura e a altura.
        int w = r.Width, h = r.Height;
        if (w <= 0 || h <= 0) return;

        var pt = new System.Drawing.Point(0, 0);
        if (!ClientToScreen(hw, ref pt)) return;
        if (pt.X <= -30000 || pt.Y <= -30000) return; // minimizado

        if (_overlay.SyncBounds(pt.X, pt.Y, w, h, out string before))
            Log?.Invoke($"Overlay alinhado ao CS2: area cliente ({pt.X},{pt.Y}) {w}x{h}; antes {before}");
    }
}
