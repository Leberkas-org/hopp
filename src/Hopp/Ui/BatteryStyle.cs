using Avalonia.Media;

namespace Hopp.Ui;

internal static class BatteryStyle
{
    private const int LowPercent = 20;

    public static readonly IReadOnlyList<(string Name, Color Color)> Colors =
    [
        ("Schwarz", Color.FromRgb(26, 26, 26)),
        ("Rot", Color.FromRgb(220, 0, 0)),
        ("Gelb", Color.FromRgb(240, 180, 0)),
        ("Blau", Color.FromRgb(0, 90, 220)),
        ("Pink", Color.FromRgb(240, 30, 150)),
    ];

    public static Color For(int percent, string? choice, bool lightTaskbar)
    {
        if (percent <= LowPercent) return lightTaskbar ? Color.FromRgb(196, 0, 0) : Color.FromRgb(255, 110, 110);
        foreach (var (name, color) in Colors)
            if (name == choice) return color;
        return Automatic(lightTaskbar);
    }

    /// <summary>Passend zur Taskleiste.</summary>
    public static Color Automatic(bool lightTaskbar) =>
        lightTaskbar ? Color.FromRgb(26, 26, 26) : Color.FromRgb(255, 255, 255);
}
