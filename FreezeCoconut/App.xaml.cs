using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using FreezeCoconut.Game;
using FreezeCoconut.Memory;
using FreezeCoconut.Rendering;
using FreezeCoconut.Services;
using FreezeCoconut.State;
using FreezeCoconut.Views;

namespace FreezeCoconut;

/// <summary>
/// Composition root. Instancia e conecta todas as camadas (estado, memória,
/// leitura, render, UI), instala os crash handlers e gerencia o ciclo de vida.
/// </summary>
public partial class App : Application
{
    [DllImport("user32.dll")] private static extern IntPtr FindWindow(string? cls, string? title);
    [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out System.Drawing.Rectangle r);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd, ref System.Drawing.Point pt);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int nCmdShow);

    private SettingsStore _store = null!;
    private OverlayWindow _overlay = null!;
    private OverlayHost _host = null!;
    private GamePollingService _polling = null!;
    private ControlPanelWindow _panel = null!;
    private HotkeyService _hotkeys = null!;
    private ProfileStore _profiles = null!;
    private OverlaySettings _settings = null!;
    private string? _activeProfile;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        InstallCrashHandlers();

        // ── Estado ──
        _store = new SettingsStore();
        var settings = _store.Load();
        _settings = settings;
        _profiles = new ProfileStore();

        // ── Painel web (WebView2) ──
        _panel = new ControlPanelWindow(settings, _profiles);

        // ── Memória / leitura ──
        var provider = new RpmProvider();
        var memory = new GameMemory(provider);
        var reader = new EntityReader();
        _polling = new GamePollingService(memory, reader)
        {
            Log = Log
        };

        // ── Atualiza offsets em background ──
        Task.Run(() =>
        {
            OffsetUpdater.Update();
            Dispatcher.Invoke(() =>
            {
                foreach (var m in OffsetUpdater.Logs) Log(m);
            });
        });

        // ── Detecta tamanho da janela do CS2 ──
        int sw = 1920, sh = 1080;
        IntPtr csHwnd = FindWindow(null, "Counter-Strike 2");
        if (csHwnd != IntPtr.Zero && GetClientRect(csHwnd, out var rect) && rect.Width > 0)
        {
            sw = rect.Width;
            sh = rect.Height;
        }
        Log($"Resolucao: {sw}x{sh}");

        // ── Overlay (janela WinForms Direct2D) + cena + host ──
        _overlay = new OverlayWindow(sw, sh);
        _overlay.CloseRequested += () => Dispatcher.Invoke(Shutdown);
        var aim = new AimAssistService(settings) { Log = Log };
        var scene = new EspScene { Aim = aim };
        _host = new OverlayHost(_overlay, scene, _polling, settings, aim) { Log = Log };

        // ── Hotkeys customizáveis ──
        _hotkeys = new HotkeyService(_overlay, settings);
        _hotkeys.NextProfileRequested += () => Dispatcher.Invoke(CycleProfile);

        _overlay.Shown += (_, _) => OnOverlayShown(csHwnd);

        // Fechar o painel encerra TUDO (overlay + processo). OnExit faz a limpeza.
        _panel.Closed += (_, _) => Shutdown();

        // Mostra o overlay (cria o handle → inicia Direct2D e hotkeys)
        _overlay.Show();
        _panel.Show();
    }

    /// <summary>Empurra uma linha de log para o painel web (thread-safe).</summary>
    private void Log(string msg)
    {
        if (Dispatcher.CheckAccess()) _panel?.PushLog(msg);
        else Dispatcher.BeginInvoke(() => _panel?.PushLog(msg));
    }

    private void OnOverlayShown(IntPtr csHwnd)
    {
        if (csHwnd != IntPtr.Zero)
        {
            var pt = new System.Drawing.Point(0, 0);
            ClientToScreen(csHwnd, ref pt);
            if (pt.X > -30000 && pt.Y > -30000)
            {
                _overlay.Location = pt;
                Log($"CS2 encontrado em ({pt.X},{pt.Y})");
            }
            else
            {
                Log($"CS2 minimizado ({pt.X},{pt.Y}) - restaure a janela do jogo");
            }
        }
        else
        {
            Log("CS2 nao encontrado");
        }

        if (!_polling.Attach()) Log("Sem jogo — modo dummy");
        else Log("Conectado ao CS2");

        // Registra as hotkeys customizáveis (a HWND do overlay já existe aqui).
        _hotkeys.Rebind();

        _host.Start();

        // Restaura o foco no CS2 após o primeiro frame
        Task.Run(() =>
        {
            while (!_overlay.IsReady) System.Threading.Thread.Sleep(10);
            System.Threading.Thread.Sleep(80);
            if (csHwnd != IntPtr.Zero)
            {
                ShowWindow(csHwnd, 9); // SW_RESTORE
                SetForegroundWindow(csHwnd);
            }
        });
    }

    /// <summary>Cicla para o próximo perfil salvo (acionado pela hotkey NextProfile).</summary>
    private void CycleProfile()
    {
        string? next = _profiles.NextAfter(_activeProfile);
        if (next == null) { Log("Nenhum perfil salvo"); return; }
        if (_profiles.Apply(next, _settings))
        {
            _activeProfile = next;
            Log($"Perfil aplicado: {next}");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Stop();
        _hotkeys?.Dispose();
        _polling?.Detach();
        _store?.SaveNow();
        // Fecha e libera a janela do overlay (Form WinForms: unregistra hotkeys,
        // libera o handle e os recursos Direct2D).
        try { _overlay?.Close(); } catch { }
        try { _overlay?.Dispose(); } catch { }
        base.OnExit(e);

        // Backstop: garante que o processo morra mesmo que a Form WinForms
        // (overlay) mantenha algum contexto/pump vivo. Sem isso, o overlay
        // continuava exibido após fechar o painel.
        Environment.Exit(0);
    }

    private void InstallCrashHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, ev) =>
            CrashLog.Write("UnhandledException", ev.ExceptionObject as Exception);
        DispatcherUnhandledException += (_, ev) =>
        {
            CrashLog.Write("DispatcherUnhandledException", ev.Exception);
            ev.Handled = true;
        };
        TaskScheduler.UnobservedTaskException += (_, ev) =>
        {
            CrashLog.Write("UnobservedTask", ev.Exception);
            ev.SetObserved();
        };
    }
}
