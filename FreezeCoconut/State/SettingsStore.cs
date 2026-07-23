using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;

namespace FreezeCoconut.State;

/// <summary>
/// Persiste OverlaySettings em %AppData%\FreezeCoconut\settings.json.
/// Salva de forma debounced sempre que uma propriedade muda, evitando I/O a
/// cada tick de slider.
/// </summary>
public sealed class SettingsStore
{
    private static readonly string Dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FreezeCoconut");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        IncludeFields = false,
    };

    private readonly DispatcherTimer _saveDebounce;
    private OverlaySettings? _settings;

    public SettingsStore()
    {
        _saveDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _saveDebounce.Tick += (_, _) => { _saveDebounce.Stop(); SaveNow(); };
    }

    /// <summary>Carrega do disco (ou defaults) e passa a auto-salvar em mudanças.</summary>
    public OverlaySettings Load()
    {
        OverlaySettings settings;
        try
        {
            if (File.Exists(FilePath))
            {
                string json = File.ReadAllText(FilePath);
                settings = JsonSerializer.Deserialize<OverlaySettings>(json, JsonOpts) ?? new OverlaySettings();
            }
            else
            {
                settings = new OverlaySettings();
            }
        }
        catch
        {
            settings = new OverlaySettings();
        }

        _settings = settings;
        settings.PropertyChanged += OnSettingsChanged;
        return settings;
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Reinicia o debounce a cada mudança
        _saveDebounce.Stop();
        _saveDebounce.Start();
    }

    public void SaveNow()
    {
        if (_settings == null) return;
        try
        {
            Directory.CreateDirectory(Dir);
            string json = JsonSerializer.Serialize(_settings, JsonOpts);
            File.WriteAllText(FilePath, json);
        }
        catch { /* falha de persistência não deve derrubar o app */ }
    }
}
