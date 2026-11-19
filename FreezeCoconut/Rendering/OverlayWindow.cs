using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SharpDX;
using SharpDX.Direct2D1;
using SharpDX.DirectWrite;
using SharpDX.DXGI;
using SharpDX.Mathematics.Interop;
using D2DFactory = SharpDX.Direct2D1.Factory;
using DWFactory = SharpDX.DirectWrite.Factory;

namespace FreezeCoconut.Rendering;

/// <summary>
/// Janela transparente click-through sobre o CS2, renderizada com Direct2D.
/// Mantida como janela Win32/WinForms dedicada (coexiste com o painel WPF).
/// </summary>
public sealed class OverlayWindow : Form
{
    // ── Win32 (click-through + layered) ──
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_TOPMOST = 0x00000008;
    private const int WM_NCHITTEST = 0x0084;
    private const int HTTRANSPARENT = -1;
    private const int WM_HOTKEY = 0x0312;
    private const int HOTKEY_CLOSE = 1;  // F6
    private const int HOTKEY_TOGGLE = 2; // F5
    private const int VK_F5 = 0x74;
    private const int VK_F6 = 0x75;
    private const uint LWA_COLORKEY = 0x1;

    [DllImport("user32.dll", SetLastError = true)] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", SetLastError = true)] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint crKey, byte bAlpha, uint dwFlags);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT r);
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private const uint SWP_NOACTIVATE = 0x0010, SWP_NOOWNERZORDER = 0x0200;

    // ── Direct2D ──
    private D2DFactory _d2dFactory = null!;
    private DWFactory _dwFactory = null!;
    private WindowRenderTarget _renderTarget = null!;
    private D2DResources _resources = null!;

    public bool OverlayVisible { get; private set; } = true;
    public bool IsReady { get; private set; }

    // Tamanho do render target em pixels físicos. Só a thread de render altera (SyncBounds).
    private volatile int _w, _h;
    private IntPtr _hwnd;
    public int ScreenW => _w;
    public int ScreenH => _h;
    public RawVector2 ScreenCenter => new(ScreenW / 2f, ScreenH / 2f);

    internal WindowRenderTarget RenderTarget => _renderTarget;
    internal D2DResources Resources => _resources;

    /// <summary>Invocado quando F6 é pressionado (fechar o app). Wired no composition root.</summary>
    public event Action? CloseRequested;

    /// <summary>Invocado quando uma hotkey dinâmica (id >= 100) é pressionada.</summary>
    public event Action<int>? HotkeyPressed;

    /// <summary>Registra uma hotkey global por id na HWND do overlay (thread-safe).</summary>
    public bool RegisterDynamicHotkey(int id, uint vk)
    {
        if (Handle == IntPtr.Zero) return false;
        if (InvokeRequired) return (bool)Invoke(new Func<bool>(() => RegisterHotKey(Handle, id, 0, vk)));
        return RegisterHotKey(Handle, id, 0, vk);
    }

    /// <summary>Remove uma hotkey global por id (thread-safe).</summary>
    public void UnregisterDynamicHotkey(int id)
    {
        if (Handle == IntPtr.Zero) return;
        if (InvokeRequired) { try { Invoke(new Action(() => UnregisterHotKey(Handle, id))); } catch { } return; }
        UnregisterHotKey(Handle, id);
    }

    public OverlayWindow(int screenWidth, int screenHeight)
    {
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Location = new System.Drawing.Point(0, 0);
        ClientSize = new System.Drawing.Size(screenWidth, screenHeight);
        _w = screenWidth;
        _h = screenHeight;
        BackColor = System.Drawing.Color.Black;
        TransparencyKey = System.Drawing.Color.Black;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_TOPMOST;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _hwnd = Handle;
        _w = ClientSize.Width;
        _h = ClientSize.Height;

        int style = GetWindowLong(Handle, GWL_EXSTYLE);
        SetWindowLong(Handle, GWL_EXSTYLE,
            style | WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_TOPMOST);
        SetLayeredWindowAttributes(Handle, 0x000000, 255, LWA_COLORKEY);

        InitDirect2D();

        RegisterHotKey(Handle, HOTKEY_CLOSE, 0, VK_F6);
        RegisterHotKey(Handle, HOTKEY_TOGGLE, 0, VK_F5);
    }

    private void InitDirect2D()
    {
        _d2dFactory = new D2DFactory(SharpDX.Direct2D1.FactoryType.SingleThreaded);
        _dwFactory = new DWFactory(SharpDX.DirectWrite.FactoryType.Shared);

        var renderProps = new RenderTargetProperties(
            RenderTargetType.Default,
            new PixelFormat(Format.B8G8R8A8_UNorm, SharpDX.Direct2D1.AlphaMode.Premultiplied),
            96f, 96f, RenderTargetUsage.None, FeatureLevel.Level_DEFAULT);

        var hwndProps = new HwndRenderTargetProperties
        {
            Hwnd = Handle,
            PixelSize = new Size2(ScreenW, ScreenH),
            PresentOptions = PresentOptions.None
        };

        _renderTarget = new WindowRenderTarget(_d2dFactory, renderProps, hwndProps)
        {
            AntialiasMode = AntialiasMode.PerPrimitive,
            TextAntialiasMode = SharpDX.Direct2D1.TextAntialiasMode.Cleartype
        };

        _resources = new D2DResources(_renderTarget, _dwFactory);
        IsReady = true;
    }

    // ── Sincronização com a área cliente do CS2 (chamada pela thread de render) ──
    /// <summary>
    /// Põe a janela exatamente sobre o retângulo (pixels físicos de tela) e ajusta o render
    /// target. Retorna true se algo mudou. Roda na thread de render, entre frames, então o
    /// Resize não concorre com BeginDraw/EndDraw.
    /// </summary>
    public bool SyncBounds(int x, int y, int w, int h, out string before)
    {
        before = "";
        if (_hwnd == IntPtr.Zero || w <= 0 || h <= 0) return false;
        if (!GetWindowRect(_hwnd, out var r)) return false;
        bool sizeChanged = w != _w || h != _h;
        bool moved = r.Left != x || r.Top != y || r.Right - r.Left != w || r.Bottom - r.Top != h;
        if (!moved && !sizeChanged) return false;

        before = $"({r.Left},{r.Top}) {r.Right - r.Left}x{r.Bottom - r.Top}, RT {_w}x{_h}";
        if (moved) SetWindowPos(_hwnd, HWND_TOPMOST, x, y, w, h, SWP_NOACTIVATE | SWP_NOOWNERZORDER);
        if (sizeChanged)
        {
            _renderTarget?.Resize(new Size2(w, h));
            _w = w;
            _h = h;
        }
        return true;
    }

    // ── Frame control ──
    public void BeginFrame()
    {
        _renderTarget.BeginDraw();
        _renderTarget.Clear(new RawColor4(0f, 0f, 0f, 0f));
    }

    public void EndFrame()
    {
        DrawHud();
        try { _renderTarget.EndDraw(); }
        catch (SharpDXException) { /* device lost */ }
    }

    private void DrawHud()
    {
        var brush = _resources.Brush(new RawColor4(1f, 1f, 1f, 0.6f));
        _renderTarget.DrawText("[F6] Fechar  |  [F5] Toggle overlay",
            _resources.HudFormat, new RawRectangleF(8f, 8f, 500f, 28f), brush);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_NCHITTEST) { m.Result = (IntPtr)HTTRANSPARENT; return; }

        if (m.Msg == WM_HOTKEY)
        {
            switch (m.WParam.ToInt32())
            {
                case HOTKEY_CLOSE:
                    UnregisterHotKey(Handle, HOTKEY_CLOSE);
                    UnregisterHotKey(Handle, HOTKEY_TOGGLE);
                    CloseRequested?.Invoke();
                    return;
                case HOTKEY_TOGGLE:
                    OverlayVisible = !OverlayVisible;
                    if (InvokeRequired) Invoke(() => Visible = OverlayVisible);
                    else Visible = OverlayVisible;
                    return;
                default:
                    int id = m.WParam.ToInt32();
                    if (id >= 100) { HotkeyPressed?.Invoke(id); return; }
                    break;
            }
        }
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _resources?.Dispose();
            _renderTarget?.Dispose();
            _dwFactory?.Dispose();
            _d2dFactory?.Dispose();
        }
        base.Dispose(disposing);
    }
}
