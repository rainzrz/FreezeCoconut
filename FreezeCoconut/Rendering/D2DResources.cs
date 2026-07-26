using System.Collections.Generic;
using SharpDX.Direct2D1;
using SharpDX.DirectWrite;
using SharpDX.Mathematics.Interop;
using DWFactory = SharpDX.DirectWrite.Factory;

namespace FreezeCoconut.Rendering;

/// <summary>
/// Cache de recursos Direct2D reutilizáveis (brushes por cor, text formats).
/// Evita alocar SolidColorBrush por chamada de desenho a cada frame.
/// Vinculado a um RenderTarget; recriado quando o target é recriado.
/// </summary>
public sealed class D2DResources : System.IDisposable
{
    private readonly RenderTarget _rt;
    private readonly DWFactory _dw;
    private readonly Dictionary<int, SolidColorBrush> _brushes = new();

    public TextFormat TextFormat { get; }
    public TextFormat HudFormat { get; }
    public TextFormat CenterFormat { get; }

    public D2DResources(RenderTarget rt, DWFactory dw)
    {
        _rt = rt;
        _dw = dw;

        TextFormat = new TextFormat(dw, "Consolas", 11f)
        {
            TextAlignment      = TextAlignment.Leading,
            ParagraphAlignment = ParagraphAlignment.Center
        };
        HudFormat = new TextFormat(dw, "Consolas", 11f)
        {
            TextAlignment      = TextAlignment.Leading,
            ParagraphAlignment = ParagraphAlignment.Near
        };
        CenterFormat = new TextFormat(dw, "Consolas", 12f)
        {
            TextAlignment      = TextAlignment.Center,
            ParagraphAlignment = ParagraphAlignment.Center
        };
    }

    /// <summary>Retorna um brush cacheado para a cor (chave quantizada por RGBA).</summary>
    public SolidColorBrush Brush(RawColor4 color)
    {
        int key = Key(color);
        if (!_brushes.TryGetValue(key, out var brush))
        {
            brush = new SolidColorBrush(_rt, color);
            _brushes[key] = brush;
        }
        else if (!Equal(brush.Color, color))
        {
            // Mesma chave quantizada, cor levemente diferente: atualiza
            brush.Color = color;
        }
        return brush;
    }

    private static int Key(RawColor4 c)
    {
        int r = (int)(c.R * 255) & 0xFF;
        int g = (int)(c.G * 255) & 0xFF;
        int b = (int)(c.B * 255) & 0xFF;
        int a = (int)(c.A * 255) & 0xFF;
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    private static bool Equal(RawColor4 a, RawColor4 b)
        => a.R == b.R && a.G == b.G && a.B == b.B && a.A == b.A;

    public void Dispose()
    {
        foreach (var b in _brushes.Values) b.Dispose();
        _brushes.Clear();
        TextFormat.Dispose();
        HudFormat.Dispose();
        CenterFormat.Dispose();
    }
}
