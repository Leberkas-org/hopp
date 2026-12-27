using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Hopp.Headsets;

namespace Hopp.Ui;

/// <summary>
/// Symbol im Infobereich. Ein eigenes Fenster über der Taskleiste geht nicht: Windows hebt sie bei offenen
/// Schnelleinstellungen über alle Fenster und lässt fremde Fenster in der Taskleiste nicht zu.
/// </summary>
internal sealed class TrayDisplay
{
    private readonly SettingsStore _settings;
    private readonly TrayIcon _icon = new();
    private HeadsetState _state = new HeadsetState.Unknown(Language.Text("wird gelesen", "reading"));
    private (HeadsetState, Color, int)? _drawn;

    public TrayDisplay(Application application, SettingsStore settings, Action toggleFlyout)
    {
        _settings = settings;
        _icon.Clicked += (_, _) => toggleFlyout();
        Refresh();
        // Erst an die Anwendung gehängt meldet Avalonia das Symbol bei Windows an.
        TrayIcon.SetIcons(application, [_icon]);
        // Farbwahl, Design und Skalierung der Taskleiste können sich jederzeit ändern.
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
        var next = (_state, color, Taskbar.TrayIconSize());
        if (next == _drawn) return;
        _drawn = next;
        using var image = TrayImage.Draw(_state, color, next.Item3);
        _icon.Icon = new WindowIcon(image);
        _icon.ToolTipText = _state switch
        {
            HeadsetState.InUse use => Language.Text($"Hopp: Akku {use.Battery} %", $"Hopp: battery {use.Battery}%"),
            HeadsetState.NotInUse => Language.Text("Hopp: Headset aus oder in der Station", "Hopp: Headset off or in its dock"),
            _ => $"Hopp: {_state.Describe()}",
        };
    }
}
