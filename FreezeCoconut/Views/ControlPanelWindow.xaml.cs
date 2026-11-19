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
    private readonly ProfileStore _profiles;
    private PanelBridge? _bridge;

    public ControlPanelWindow(OverlaySettings settings, ProfileStore profiles)
    {
        InitializeComponent();
        _settings = settings;
        _profiles = profiles;

        TitleBar.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed) return;
            if (e.ClickCount == 2) ToggleMaximize();   // duplo-clique maximiza/restaura
            else if (WindowState == WindowState.Normal) DragMove();
        };
        BtnMax.Click += (_, _) => ToggleMaximize();
        BtnMin.Click += (_, _) => WindowState = WindowState.Minimized;
        BtnClose.Click += (_, _) => Close();
        Loaded += OnLoaded;
    }

    private void ToggleMaximize()
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    protected override void OnStateChanged(System.EventArgs e)
    {
        base.OnStateChanged(e);
        // Evita que a janela borderless maximizada cubra a barra de tarefas
        // e ajusta os cantos (sem arredondamento quando maximizada).
        if (Content is System.Windows.Controls.Border b)
        {
            if (WindowState == WindowState.Maximized)
            {
                b.CornerRadius = new CornerRadius(0);
                b.Margin = new Thickness(8); // compensa a área do WindowChrome maximizado
            }
            else
            {
                b.CornerRadius = new CornerRadius(16);
                b.Margin = new Thickness(0);
            }
        }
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

        _bridge = new PanelBridge(Web, _settings, _profiles);

        // Modo dev (dev.bat): carrega o servidor do Vite com HMR em vez do WebUI buildado.
        bool dev = TryGetDevServerUrl(out var devUrl);
        string origin = dev ? devUrl.GetLeftPart(UriPartial.Authority) : "https://app.local";

        // O painel nunca sai da própria origem. Sem isto, o botão Voltar do mouse (Mouse 4,
        // tecla padrão da mira) levava o WebView2 ao about:blank inicial: tela preta.
        Web.CoreWebView2.Settings.IsSwipeNavigationEnabled = false;
        Web.CoreWebView2.NavigationStarting += (_, args) =>
        {
            if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out var target)
                || !string.Equals(target.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase))
                args.Cancel = true;
        };

        if (dev)
        {
            Web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = true; // "Inspecionar"
            Web.CoreWebView2.Settings.AreDevToolsEnabled = true;            // F12
            Web.CoreWebView2.Navigate(devUrl.AbsoluteUri);
        }
        else
        {
            Web.CoreWebView2.Navigate("https://app.local/index.html");
        }
    }

    // Só aceita http(s) em loopback: a ponte dá à página escrita total no OverlaySettings.
    private static bool TryGetDevServerUrl(out Uri url)
    {
        url = null!;
        string? raw = Environment.GetEnvironmentVariable("FC_DEV_URL");
        if (string.IsNullOrWhiteSpace(raw)) return false;
        if (!Uri.TryCreate(raw, UriKind.Absolute, out var u)) return false;
        if (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps) return false;
        if (!u.IsLoopback) return false;
        url = u;
        return true;
    }

    /// <summary>Empurra uma linha de log para a UI web (via ponte).</summary>
    public void PushLog(string line) => _bridge?.PushLog(line);
}
