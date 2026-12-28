using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Hopp.Headsets;

namespace Hopp.Ui;

/// <summary>
/// Optional battery level at the left edge of the taskbar, instead of the icon in the notification area.
/// Windows allows no foreign content there, so a small transparent window lies above the taskbar.
/// It hides while something covers the taskbar, for example a game in full screen.
/// </summary>
internal sealed class TaskbarBattery : Window
{
    private const int MarginLeft = 14, SlotWidth = 90, IconWidth = 26;

    private readonly SettingsStore _settings;
    private readonly TextBlock _icon = new()
    {
        Text = "\uE7F6", FontFamily = "Segoe Fluent Icons", FontSize = 18, Width = IconWidth, VerticalAlignment = VerticalAlignment.Center,
    };
    private readonly TextBlock _percent = new()
    {
        FontFamily = "Segoe UI", FontSize = 15, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center,
    };
    private HeadsetState _state = new HeadsetState.Unknown(Language.Text("wird gelesen", "reading"));

    public TaskbarBattery(SettingsStore settings, Action toggleFlyout)
    {
        _settings = settings;
        WindowDecorations = WindowDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = SlotWidth;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        Cursor = new Cursor(StandardCursorType.Hand);
        Win32Properties.AddWindowStylesCallback(this, (style, exStyle) => (style, exStyle | Taskbar.ExToolWindow | Taskbar.ExNoActivate));
        var content = new StackPanel { Orientation = Orientation.Horizontal, Children = { _icon, _percent } };
        // Transparent, not empty, so that the whole area can be clicked.
        Content = new Border { Background = Brushes.Transparent, Child = content };
        PointerReleased += (_, _) => toggleFlyout();

        // The taskbar keeps coming back to the front, and its position, theme and the settings can change at any time.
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
        if (!_settings.Current.LeftOfTaskbar || Taskbar.Find() is not { } bar || !Taskbar.IsUncovered(bar.Bounds))
        {
            if (IsVisible) Hide();
            return;
        }

        var light = Taskbar.IsLight();
        var (text, percent, dimmed) = Describe(_state);
        var color = percent is { } p ? BatteryStyle.For(p, _settings.Current.Color, light) : BatteryStyle.Automatic(light);
        if ((_icon.Foreground as SolidColorBrush)?.Color != color) _icon.Foreground = _percent.Foreground = new SolidColorBrush(color);
        _icon.Opacity = _percent.Opacity = dimmed ? 0.55 : 1;
        _percent.Text = text;
        ToolTip.SetTip(this, $"Hopp: {_state.Describe()}");

        Height = (bar.Bounds.Bottom - bar.Bounds.Top) / bar.Scale;
        Position = new PixelPoint(bar.Bounds.Left + (int)(MarginLeft * bar.Scale), bar.Bounds.Top);
        if (!IsVisible) Show();
        if (TryGetPlatformHandle() is { } handle) Taskbar.BringAbove(handle.Handle);
    }
}
