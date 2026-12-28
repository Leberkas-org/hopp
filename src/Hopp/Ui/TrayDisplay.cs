using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Hopp.Headsets;

namespace Hopp.Ui;

/// <summary>
/// Icon in the notification area. The display at the left edge of the taskbar is only an option
/// (<see cref="TaskbarBattery"/>), because Windows does not officially support foreign windows there.
/// </summary>
internal sealed class TrayDisplay
{
    private readonly SettingsStore _settings;
    private readonly TaskbarBattery _left;
    private readonly TrayIcon _icon = new();
    private HeadsetState _state = new HeadsetState.Unknown(Language.Text("wird gelesen", "reading"));
    private (HeadsetState, Color, int, bool)? _drawn;

    public TrayDisplay(Application application, SettingsStore settings, TaskbarBattery left, Action toggleFlyout)
    {
        _left = left;
        _settings = settings;
        _icon.Clicked += (_, _) => toggleFlyout();
        Refresh();
        // Avalonia registers the icon with Windows only once it is attached to the application.
        TrayIcon.SetIcons(application, [_icon]);
        // Colour choice, theme and scaling of the taskbar can change at any time.
        new DispatcherTimer(TimeSpan.FromMilliseconds(500), DispatcherPriority.Background, (_, _) => Refresh()).Start();
    }

    public void Update(HeadsetState state)
    {
        _state = state;
        Refresh();
    }

    public void Hide() => _icon.IsVisible = false;

    private void Refresh()
    {
        var light = Taskbar.IsLight();
        var color = _state is HeadsetState.InUse s
            ? BatteryStyle.For(s.Battery, _settings.Current.Color, light)
            : BatteryStyle.Automatic(light);
        var next = (_state, color, Taskbar.TrayIconSize(), !_left.IsShown);
        if (next == _drawn) return;
        _drawn = next;
        _icon.IsVisible = next.Item4;
        using var image = TrayImage.Draw(_state, color, next.Item3);
        _icon.Icon = new WindowIcon(image);
        _icon.ToolTipText = _state switch
        {
            HeadsetState.InUse use => Language.Text($"Hopp: Akku {use.Battery} %", $"Hopp: battery {use.Battery}%"),
            HeadsetState.NotInUse => Language.Text("Hopp: Headset aus oder in der Station", "Hopp: Headset off or in its station"),
            _ => $"Hopp: {_state.Describe()}",
        };
    }
}
