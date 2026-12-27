using Avalonia.Media;

namespace Hopp.Ui;

internal static class BatteryStyle
{
    private const int LowPercent = 20;

    /// <summary>The English name is stored. Early versions stored the German one, which stays valid.</summary>
    public static readonly IReadOnlyList<(string Name, string German, Color Color)> Colors =
    [
        ("Black", "Schwarz", Color.FromRgb(26, 26, 26)),
        ("Red", "Rot", Color.FromRgb(220, 0, 0)),
        ("Yellow", "Gelb", Color.FromRgb(240, 180, 0)),
        ("Blue", "Blau", Color.FromRgb(0, 90, 220)),
        ("Pink", "Pink", Color.FromRgb(240, 30, 150)),
    ];

    public static Color For(int percent, string? choice, bool lightTaskbar)
    {
        if (percent <= LowPercent) return lightTaskbar ? Color.FromRgb(196, 0, 0) : Color.FromRgb(255, 110, 110);
        foreach (var (name, german, color) in Colors)
            if (choice == name || choice == german) return color;
        return Automatic(lightTaskbar);
    }

    /// <summary>Matches the taskbar.</summary>
    public static Color Automatic(bool lightTaskbar) =>
        lightTaskbar ? Color.FromRgb(26, 26, 26) : Color.FromRgb(255, 255, 255);
}
