using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hopp;

internal sealed record OutputChoice(string Id, string Name);

internal sealed record Settings
{
    public OutputChoice? InUse { get; init; }
    public OutputChoice? NotInUse { get; init; }

    /// <summary>Auch das Windows-Standardgerät für Kommunikation (Teams, Discord usw.) umschalten?</summary>
    public bool SwitchCalls { get; init; }
    public OutputChoice? InUseCalls { get; init; } // null = wie der Ton
    public OutputChoice? NotInUseCalls { get; init; }

    public string? Color { get; init; }

    /// <summary>Gerät für den Zustand, null = nicht umschalten.</summary>
    public OutputChoice? Output(bool inUse, bool calls)
    {
        var sound = inUse ? InUse : NotInUse;
        if (!calls) return sound;
        return SwitchCalls ? (inUse ? InUseCalls : NotInUseCalls) ?? sound : null;
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(Settings))]
internal sealed partial class SettingsJson : JsonSerializerContext;

/// <summary>Einstellungen dieses PCs. Geändert wird nur aus der Oberfläche, gelesen von überall.</summary>
internal sealed class SettingsStore
{
    private readonly string _file;
    private readonly Log _log;
    private volatile Settings _current;

    public SettingsStore(string file, Log log)
    {
        _file = file;
        _log = log;
        _current = Load();
    }

    public Settings Current => _current;

    public void Update(Func<Settings, Settings> change)
    {
        _current = change(_current);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            // Erst daneben schreiben, damit ein Absturz die Datei nicht halb geschrieben zurücklässt.
            File.WriteAllText(_file + ".neu", JsonSerializer.Serialize(_current, SettingsJson.Default.Settings));
            File.Move(_file + ".neu", _file, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _log.Write(Language.Text($"Einstellungen nicht gespeichert: {e.Message}", $"Settings not saved: {e.Message}"));
        }
    }

    private Settings Load()
    {
        try
        {
            if (!File.Exists(_file)) return new Settings();
            return JsonSerializer.Deserialize(File.ReadAllText(_file), SettingsJson.Default.Settings) ?? new Settings();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            _log.Write(Language.Text($"Einstellungen nicht lesbar: {e.Message}", $"Settings not readable: {e.Message}"));
            return new Settings();
        }
    }
}
