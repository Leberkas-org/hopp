using System.Text.Json;
using System.Text.Json.Serialization;

namespace Hopp;

internal sealed record OutputChoice(string Id, string Name);

internal sealed record Settings
{
    public OutputChoice? InUse { get; init; }
    public OutputChoice? NotInUse { get; init; }

    /// <summary>Also switch the Windows default device for communications (Teams, Discord etc.)?</summary>
    public bool SwitchCalls { get; init; }
    public OutputChoice? InUseCalls { get; init; } // null = same as sound
    public OutputChoice? NotInUseCalls { get; init; }

    public string? Color { get; init; }

    /// <summary>Show the battery level at the left edge of the taskbar instead of in the notification area?</summary>
    public bool LeftOfTaskbar { get; init; }

    /// <summary>Device for the state, null = do not switch.</summary>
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

/// <summary>Settings of this PC. Changed only by the user interface, read from everywhere.</summary>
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
            // Write next to it first, so that a crash does not leave the file half written.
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
