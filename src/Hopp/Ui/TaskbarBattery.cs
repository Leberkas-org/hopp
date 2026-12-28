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
    private readonly Log _log;
    private bool _failed;
    private HeadsetState _state = new HeadsetState.Unknown(Language.Text("wird gelesen", "reading"));
    private (string, Color, bool, int, double)? _drawn;

    public TaskbarBattery(SettingsStore settings, Action toggleFlyout, Log log)
    {
        _settings = settings;
        _log = log;
        _strip = new TaskbarStrip(toggleFlyout);
        Refresh();
        // The taskbar, its size and theme, and the settings can change at any time.
        new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (_, _) => Refresh()).Start();
    }

    public bool IsShown { get; private set; }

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

    /// <summary>Brings the display up to date. False if it cannot be seen, then the icon in the notification area is needed.</summary>
    public bool Refresh()
    {
        if (!_settings.Current.LeftOfTaskbar || !Taskbar.HasRoomOnTheLeft())
        {
            _strip.Remove();
            _failed = false;
            return IsShown = false;
        }
        return IsShown = Show();
    }

    private bool Show()
    {
        if (Taskbar.Find() is not { } bar) return false;
        if (_strip.Ensure(out var error)) _drawn = null;
        if (!_strip.Exists) return Failed(error);

        var light = Taskbar.IsLight();
        var (text, percent, dimmed) = Describe(_state);
        var color = percent is { } p ? BatteryStyle.For(p, _settings.Current.Color, light) : BatteryStyle.Automatic(light);
        _strip.SetTip($"Hopp: {_state.Describe()}");
        var next = (text, color, dimmed, bar.Bounds.Bottom - bar.Bounds.Top, bar.Scale);
        if (next == _drawn) return true;
        using var image = Draw(text, color, dimmed, next.Item4, bar.Scale);
        if (!_strip.Draw(image, (int)(MarginLeft * bar.Scale), 0, out error))
        {
            _drawn = null;
            return Failed(error);
        }
        _drawn = next;
        _failed = false;
        return true;
    }

    /// <summary>Logged once, although it is tried again and again.</summary>
    private bool Failed(int error)
    {
        if (!_failed && error != 0)
        {
            _failed = true;
            _log.Write(Language.Text($"Akkuanzeige links zurzeit nicht möglich, Symbol neben der Uhr bleibt (Windows-Fehler {error})",
                $"Windows cannot show the battery display on the left now. The icon next to the clock stays (Windows error {error})"));
        }
        return false;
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
