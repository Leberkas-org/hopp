using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Hopp.Headsets;

namespace Hopp.Ui;

/// <summary>Optional battery level at the left edge of the taskbar, instead of the icon in the notification area.</summary>
internal sealed class TaskbarBattery
{
    private const int MarginLeft = 14, SlotWidth = 90, IconWidth = 26;
    private const double DimmedOpacity = 0.55;

    private static readonly Typeface IconFont = new("Segoe Fluent Icons");
    private static readonly Typeface TextFont = new("Segoe UI", FontStyle.Normal, FontWeight.SemiBold);

    private readonly SettingsStore _settings;
    private readonly TaskbarStrip _strip;
    private HeadsetState _state = new HeadsetState.Unknown(Language.Text("wird gelesen", "reading"));
    private (string, Color, bool, int, double)? _drawn;

    public TaskbarBattery(SettingsStore settings, Action toggleFlyout)
    {
        _settings = settings;
        _strip = new TaskbarStrip(toggleFlyout);
        // The taskbar, its size and theme, and the settings can change at any time.
        new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (_, _) => Refresh()).Start();
    }

    public void Update(HeadsetState state)
    {
        _state = state;
        Refresh();
    }

    /// <summary>Text and whether it is dimmed. In the dock the battery level stays readable, but steps back.</summary>
    public static (string Text, int? Percent, bool Dimmed) Describe(HeadsetState state)
    {
        int? percent = state switch
        {
            HeadsetState.InUse s => s.Battery,
            HeadsetState.NotInUse s => s.Battery,
            _ => null,
        };
        return (percent is null ? "–" : $"{percent} %", percent, state is not HeadsetState.InUse);
    }

    private void Refresh()
    {
        if (!_settings.Current.LeftOfTaskbar)
        {
            _strip.Remove();
            return;
        }
        if (Taskbar.Find() is not { } bar) return;
        if (_strip.Ensure()) _drawn = null;

        var light = Taskbar.IsLight();
        var (text, percent, dimmed) = Describe(_state);
        var color = percent is { } p ? BatteryStyle.For(p, _settings.Current.Color, light) : BatteryStyle.Automatic(light);
        _strip.SetTip($"Hopp: {_state.Describe()}");
        var next = (text, color, dimmed, bar.Bounds.Bottom - bar.Bounds.Top, bar.Scale);
        if (next == _drawn) return;
        _drawn = next;
        using var image = Draw(text, color, dimmed, next.Item4, bar.Scale);
        _strip.Draw(image, (int)(MarginLeft * bar.Scale), 0);
    }

    private static RenderTargetBitmap Draw(string text, Color color, bool dimmed, int height, double scale)
    {
        var bitmap = new RenderTargetBitmap(new PixelSize((int)(SlotWidth * scale), height));
        using var context = bitmap.CreateDrawingContext();
        // Almost invisible, so that the whole area can be clicked.
        context.FillRectangle(new SolidColorBrush(Color.FromArgb(1, 128, 128, 128)), new Rect(bitmap.Size));
        var brush = new SolidColorBrush(color, dimmed ? DimmedOpacity : 1);
        void Write(string value, Typeface font, double size, double x)
        {
            var line = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, font, size * scale, brush);
            // As in TrayImage: DrawText smooths in colour, which only works on an opaque background.
            context.DrawGeometry(brush, null, line.BuildGeometry(new Point(x * scale, (height - line.Height) / 2))!);
        }
        Write("\uE7F6", IconFont, 18, 0);
        Write(text, TextFont, 15, IconWidth);
        return bitmap;
    }
}
