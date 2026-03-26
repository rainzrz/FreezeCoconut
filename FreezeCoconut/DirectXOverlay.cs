// NuGet packages required:
//   SharpDX
//   SharpDX.Direct2D1
//   SharpDX.DXGI
//   SharpDX.Mathematics
//   SharpDX.DirectWrite

using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SharpDX;
using SharpDX.Direct2D1;
using SharpDX.DirectWrite;
using SharpDX.DXGI;
using SharpDX.Mathematics.Interop;

using D2DFactory    = SharpDX.Direct2D1.Factory;
using DWFactory     = SharpDX.DirectWrite.Factory;
using D2DRenderTarget = SharpDX.Direct2D1.WindowRenderTarget;

public sealed class DirectXOverlay : Form
{
    // -------------------------------------------------------------------------
    // Win32 helpers for click-through + layered window
    // -------------------------------------------------------------------------
    private const int GWL_EXSTYLE       = -20;
    private const int WS_EX_LAYERED     = 0x00080000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW  = 0x00000080;
    private const int WS_EX_TOPMOST     = 0x00000008;
    private const int WM_NCHITTEST      = 0x0084;
    private const int HTTRANSPARENT    = -1;
    private const int WM_HOTKEY        = 0x0312;
    private const int HOTKEY_CLOSE      = 1;  // F6  → fechar
    private const int HOTKEY_TOGGLE     = 2;  // F5  → mostrar/ocultar overlay
    private const int VK_END            = 0x23;
    private const int VK_F5             = 0x74;
    private const int VK_F6             = 0x75;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint crKey, byte bAlpha, uint dwFlags);
    private const uint LWA_ALPHA    = 0x2;
    private const uint LWA_COLORKEY = 0x1;

    // -------------------------------------------------------------------------
    // Direct2D / DirectWrite objects
    // -------------------------------------------------------------------------
    private D2DFactory      _d2dFactory;
    private DWFactory       _dwFactory;
    private D2DRenderTarget _renderTarget;
    private TextFormat      _textFormat;

    // Reusable brushes (recycled each frame via color overloads)
    private SolidColorBrush _dotBrush;
    private SolidColorBrush _tracerBrush;
    private SolidColorBrush _outlineBrush;
    private SolidColorBrush _labelBrush;
    private SolidColorBrush _hudBrush;
    private TextFormat       _hudFormat;

    public bool PointsVisible { get; private set; } = true;
    public bool IsReady       { get; private set; } = false;

    // -------------------------------------------------------------------------
    // Properties
    // -------------------------------------------------------------------------
    public int ScreenW => ClientSize.Width;
    public int ScreenH => ClientSize.Height;

    // Center of screen — used as tracer origin when no explicit origin is given
    public RawVector2 ScreenCenter => new RawVector2(ScreenW / 2f, ScreenH / 2f);

    // -------------------------------------------------------------------------
    // Constructor
    // -------------------------------------------------------------------------
    public DirectXOverlay(int screenWidth, int screenHeight)
    {
        FormBorderStyle = FormBorderStyle.None;
        TopMost         = true;
        ShowInTaskbar   = false;
        StartPosition   = FormStartPosition.Manual;
        Location        = new System.Drawing.Point(0, 0);
        ClientSize      = new System.Drawing.Size(screenWidth, screenHeight);
        BackColor       = System.Drawing.Color.Black;
        TransparencyKey = System.Drawing.Color.Black;
    }

    // Garante WS_EX_TRANSPARENT desde a criação da janela
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_TOPMOST;
            return cp;
        }
    }

    // -------------------------------------------------------------------------
    // Window creation — apply extended styles and init D2D
    // -------------------------------------------------------------------------
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        // Reforça os estilos (caso WinForms tenha resetado)
        int style = GetWindowLong(Handle, GWL_EXSTYLE);
        SetWindowLong(Handle, GWL_EXSTYLE,
            style | WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_TOPMOST);

        // Garante que a janela layered seja visível sem precisar de foco
        // ColorKey = preto (0x000000) → transparente; sem alpha global
        SetLayeredWindowAttributes(Handle, 0x000000, 255, LWA_COLORKEY);

        InitDirect2D();

        // Hotkeys globais — funcionam mesmo com a janela click-through
        RegisterHotKey(Handle, HOTKEY_CLOSE,  0, VK_F6);
        RegisterHotKey(Handle, HOTKEY_TOGGLE, 0, VK_F5);
    }

    private void InitDirect2D()
    {
        _d2dFactory = new D2DFactory(SharpDX.Direct2D1.FactoryType.SingleThreaded);
        _dwFactory  = new DWFactory(SharpDX.DirectWrite.FactoryType.Shared);

        var renderProps = new RenderTargetProperties(
            RenderTargetType.Default,
            new PixelFormat(Format.B8G8R8A8_UNorm, SharpDX.Direct2D1.AlphaMode.Premultiplied),
            96f, 96f,
            RenderTargetUsage.None,
            FeatureLevel.Level_DEFAULT
        );

        var hwndProps = new HwndRenderTargetProperties
        {
            Hwnd           = Handle,
            PixelSize      = new Size2(ScreenW, ScreenH),
            PresentOptions = PresentOptions.None
        };

        _renderTarget = new WindowRenderTarget(_d2dFactory, renderProps, hwndProps);
        _renderTarget.AntialiasMode        = AntialiasMode.PerPrimitive;
        _renderTarget.TextAntialiasMode    = SharpDX.Direct2D1.TextAntialiasMode.Cleartype;

        // Default brushes
        _dotBrush     = new SolidColorBrush(_renderTarget, new RawColor4(0f,   1f,   1f,   1f));   // cyan
        _tracerBrush  = new SolidColorBrush(_renderTarget, new RawColor4(1f,   0.25f,0.25f,0.85f));// red
        _outlineBrush = new SolidColorBrush(_renderTarget, new RawColor4(0f,   0f,   0f,   0.8f)); // dark outline
        _labelBrush   = new SolidColorBrush(_renderTarget, new RawColor4(1f,   1f,   1f,   1f));   // white

        _textFormat = new TextFormat(_dwFactory, "Consolas", 11f)
        {
            TextAlignment      = TextAlignment.Leading,
            ParagraphAlignment = ParagraphAlignment.Center
        };

        _hudBrush  = new SolidColorBrush(_renderTarget, new RawColor4(1f, 1f, 1f, 0.6f));
        IsReady = true;
        _hudFormat = new TextFormat(_dwFactory, "Consolas", 11f)
        {
            TextAlignment      = TextAlignment.Leading,
            ParagraphAlignment = ParagraphAlignment.Near
        };
    }

    // -------------------------------------------------------------------------
    // Dynamic resize — called from render thread when CS2 window changes
    // -------------------------------------------------------------------------
    public void SyncSize(int newW, int newH)
    {
        if (newW == ScreenW && newH == ScreenH) return;
        if (InvokeRequired)
        {
            try { Invoke(new Action(() => SyncSize(newW, newH))); } catch { }
            return;
        }
        ClientSize = new System.Drawing.Size(newW, newH);
        _renderTarget?.Resize(new SharpDX.Size2(newW, newH));
        Console.WriteLine($"[Overlay] Redimensionado para {newW}x{newH}");
    }

    public void SyncPosition(System.Drawing.Point pt)
    {
        if (Location == pt) return;
        if (InvokeRequired)
        {
            try { Invoke(new Action(() => SyncPosition(pt))); } catch { }
            return;
        }
        Location = pt;
    }

    // -------------------------------------------------------------------------
    // Frame control
    // -------------------------------------------------------------------------
    public void BeginFrame()
    {
        _renderTarget.BeginDraw();
        _renderTarget.Clear(new RawColor4(0f, 0f, 0f, 0f)); // fully transparent
    }

    public void EndFrame()
    {
        // HUD fixo no canto superior esquerdo
        DrawHud();
        try { _renderTarget.EndDraw(); }
        catch (SharpDXException) { /* device lost — handle restart if needed */ }
    }

    private void DrawHud()
    {
        string text   = $"[F6] Fechar  |  [F5] Toggle overlay";
        var rect = new RawRectangleF(8f, 8f, 500f, 28f);
        _renderTarget.DrawText(text, _hudFormat, rect, _hudBrush);
    }

    // Recebe hotkeys mesmo sendo click-through; bloqueia todo hit-test
    protected override void WndProc(ref Message m)
    {
        // Qualquer hit-test retorna "transparente" — cliques passam direto
        if (m.Msg == WM_NCHITTEST)
        {
            m.Result = (IntPtr)HTTRANSPARENT;
            return;
        }

        if (m.Msg == WM_HOTKEY)
        {
            switch (m.WParam.ToInt32())
            {
                case HOTKEY_CLOSE:
                    UnregisterHotKey(Handle, HOTKEY_CLOSE);
                    UnregisterHotKey(Handle, HOTKEY_TOGGLE);
                    Application.Exit();
                    return;
                case HOTKEY_TOGGLE:
                    PointsVisible = !PointsVisible;
                    if (InvokeRequired)
                        Invoke(() => Visible = PointsVisible);
                    else
                        Visible = PointsVisible;
                    return;
            }
        }
        base.WndProc(ref m);
    }

    // -------------------------------------------------------------------------
    // Draw calls — delegated to OverlayRenderer
    // -------------------------------------------------------------------------
    internal D2DRenderTarget RenderTarget => _renderTarget;
    internal SolidColorBrush DotBrush     => _dotBrush;
    internal SolidColorBrush TracerBrush  => _tracerBrush;
    internal SolidColorBrush OutlineBrush => _outlineBrush;
    internal SolidColorBrush LabelBrush   => _labelBrush;
    internal TextFormat       TextFormat  => _textFormat;

    // -------------------------------------------------------------------------
    // Dispose
    // -------------------------------------------------------------------------
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _textFormat?.Dispose();
            _hudFormat?.Dispose();
            _dotBrush?.Dispose();
            _tracerBrush?.Dispose();
            _outlineBrush?.Dispose();
            _labelBrush?.Dispose();
            _hudBrush?.Dispose();
            _renderTarget?.Dispose();
            _dwFactory?.Dispose();
            _d2dFactory?.Dispose();
        }
        base.Dispose(disposing);
    }
}
