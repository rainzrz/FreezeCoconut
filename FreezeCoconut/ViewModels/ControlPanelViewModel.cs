using System;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using FreezeCoconut.State;
using Brush = System.Windows.Media.Brush;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using Color = System.Windows.Media.Color;

namespace FreezeCoconut.ViewModels;

/// <summary>
/// ViewModel do painel de controle. Expõe o estado observável (OverlaySettings)
/// para binding direto e adiciona o log e listas auxiliares (cores, marcadores).
/// </summary>
public sealed class ControlPanelViewModel
{
    public OverlaySettings Settings { get; }

    public ObservableCollection<string> Log { get; } = new();

    public string[] MarkerNames { get; } = { "Círculo", "Cruz", "Losango", "Quadrado" };

    /// <summary>Presets de cor como Brushes WPF (para o seletor de cor).</summary>
    public Brush[] ColorSwatches { get; }

    private readonly Dispatcher _dispatcher;

    public ControlPanelViewModel(OverlaySettings settings)
    {
        Settings = settings;
        _dispatcher = Dispatcher.CurrentDispatcher;

        ColorSwatches = new Brush[ColorPresets.All.Length];
        for (int i = 0; i < ColorPresets.All.Length; i++)
        {
            var c = ColorPresets.All[i];
            ColorSwatches[i] = new SolidColorBrush(Color.FromRgb(
                (byte)(c.R * 255), (byte)(c.G * 255), (byte)(c.B * 255)));
        }
    }

    /// <summary>Adiciona uma linha ao log (thread-safe via dispatcher).</summary>
    public void AddLog(string msg)
    {
        void Add()
        {
            Log.Add($"{DateTime.Now:HH:mm:ss}  {msg}");
            while (Log.Count > 50) Log.RemoveAt(0);
        }

        if (_dispatcher.CheckAccess()) Add();
        else _dispatcher.BeginInvoke(Add);
    }
}
