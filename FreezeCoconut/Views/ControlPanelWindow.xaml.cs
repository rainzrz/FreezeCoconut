using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using FreezeCoconut.Bridge;
using FreezeCoconut.State;

namespace FreezeCoconut.Views;

/// <summary>
/// Janela host do painel: title bar fina + WebView2 full-bleed carregando a UI
/// web (HTML/CSS/JS). A ponte PanelBridge liga a UI ao OverlaySettings.
/// </summary>
public partial class ControlPanelWindow : Window
{
    private readonly OverlaySettings _settings;
    private PanelBridge? _bridge;

    public ControlPanelWindow(OverlaySettings settings)
    {
        InitializeComponent();
        _settings = settings;

        TitleBar.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
        BtnMin.Click += (_, _) => WindowState = WindowState.Minimized;
        BtnClose.Click += (_, _) => Close();
        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        await Web.EnsureCoreWebView2Async();

        // Mapeia a pasta WebUI (copiada para a saída) a um host virtual e navega.
        string webDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "WebUI");
        Web.CoreWebView2.SetVirtualHostNameToFolderMapping(
            "app.local", webDir,
            Microsoft.Web.WebView2.Core.CoreWebView2HostResourceAccessKind.Allow);

        // Esconde menu de contexto/devtools para um look de app
        Web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        Web.CoreWebView2.Settings.IsZoomControlEnabled = false;

        _bridge = new PanelBridge(Web, _settings);
        Web.CoreWebView2.Navigate("https://app.local/index.html");
    }

    /// <summary>Empurra uma linha de log para a UI web (via ponte).</summary>
    public void PushLog(string line) => _bridge?.PushLog(line);
}
