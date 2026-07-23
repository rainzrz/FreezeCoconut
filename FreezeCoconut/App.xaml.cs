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
using FreezeCoconut.ViewModels;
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

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        InstallCrashHandlers();

        // ── Estado ──
        _store = new SettingsStore();
        var settings = _store.Load();

        // ── ViewModel + painel WPF ──
        var vm = new ControlPanelViewModel(settings);
        _panel = new ControlPanelWindow(vm);

        // ── Memória / leitura ──
        var provider = new RpmProvider();
        var memory = new GameMemory(provider);
        var reader = new EntityReader();
        _polling = new GamePollingService(memory, reader)
        {
            Log = msg => vm.AddLog(msg)
        };

        // ── Atualiza offsets em background ──
        Task.Run(() =>
        {
            OffsetUpdater.Update();
            Dispatcher.Invoke(() =>
            {
                foreach (var m in OffsetUpdater.Logs) vm.AddLog(m);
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
        vm.AddLog($"Resolucao: {sw}x{sh}");

        // ── Overlay (janela WinForms Direct2D) + cena + host ──
        _overlay = new OverlayWindow(sw, sh);
        _overlay.CloseRequested += () => Dispatcher.Invoke(Shutdown);
        var scene = new EspScene();
        _host = new OverlayHost(_overlay, scene, _polling, settings);

        _overlay.Shown += (_, _) => OnOverlayShown(csHwnd, vm);

        // Mostra o overlay (cria o handle → inicia Direct2D e hotkeys)
        _overlay.Show();
        _panel.Show();
    }

    private void OnOverlayShown(IntPtr csHwnd, ControlPanelViewModel vm)
    {
        if (csHwnd != IntPtr.Zero)
        {
            var pt = new System.Drawing.Point(0, 0);
            ClientToScreen(csHwnd, ref pt);
            if (pt.X > -30000 && pt.Y > -30000)
            {
                _overlay.Location = pt;
                vm.AddLog($"CS2 encontrado em ({pt.X},{pt.Y})");
            }
            else
            {
                vm.AddLog($"CS2 minimizado ({pt.X},{pt.Y}) - restaure a janela do jogo");
            }
        }
        else
        {
            vm.AddLog("CS2 nao encontrado");
        }

        if (!_polling.Attach()) vm.AddLog("Sem jogo — modo dummy");
        else vm.AddLog("Conectado ao CS2");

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

    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Stop();
        _polling?.Detach();
        _store?.SaveNow();
        try { _overlay?.Dispose(); } catch { }
        base.OnExit(e);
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
