using Akka.Actor;
using Akka.Configuration;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Hopp.Audio;
using Hopp.Headsets;
using Hopp.Station;
using Hopp.Ui;

namespace Hopp;

/// <summary>Connects the user interface and the actors. The actors report only through the dispatcher.</summary>
internal sealed class App(
    SingleInstance instance, Log log, SettingsStore settings, IUpdates updates, Autostart autostart,
    bool firstRun, string? afterUpdate) : Application
{
    private readonly WindowsAudioOutputs _outputs = new();

    public override void Initialize()
    {
        RequestedThemeVariant = ThemeVariant.Default;
        Styles.Add(new FluentTheme());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Start(desktop);
        }
        base.OnFrameworkInitializationCompleted();
    }

    private void Start(IClassicDesktopStyleApplicationLifetime desktop)
    {
        var reset = new StationReset(log);
        var flyout = new FlyoutWindow(settings, _outputs, autostart, reset, log);
        var left = new TaskbarBattery(settings, flyout.Toggle, log);
        flyout.IsLeft = left.Refresh;
        var tray = new TrayDisplay(this, settings, left, flyout.Toggle);
        HeadsetState? current = null;
        Action<HeadsetState> display = state => Dispatcher.UIThread.Post(() =>
        {
            current = state;
            left.Update(state);
            tray.Update(state);
            flyout.Update(state);
        });

        var system = ActorSystem.Create("headset", ConfigurationFactory.ParseString(
            "akka { loglevel = WARNING, stdout-loglevel = OFF, log-dead-letters = off }"));
        system.EventStream.Subscribe(
            system.ActorOf(Props.Create(() => new ErrorLogActor(log)), "errors"), typeof(Akka.Event.Error));

        var station = Props.Create(() => new StationActor(new HidStationFinder(), new StationTimings(), reset, log));
        var audio = Props.Create(() => new AudioActor(_outputs, settings, TimeSpan.FromSeconds(10), log));
        // Hopp only restarts itself while the headset is off. That state has already been switched.
        bool? lastInUse = afterUpdate == Updater.Keep ? false : null;
        system.ActorOf(Props.Create(() => new HeadsetActor(station, audio, display, log, lastInUse)), "headset");

        var updater = new Updater(updates, () => current is HeadsetState.NotInUse && !flyout.IsVisible,
            () => desktop.Shutdown(), new UpdateTimings(), log);
        _ = updater.RunAsync(checkNow: afterUpdate is null);
        // After installation the icon is usually hidden in the taskbar menu.
        if (firstRun) Dispatcher.UIThread.Post(() => flyout.Open());

        _ = instance.ListenAsync(command => Dispatcher.UIThread.Post(() =>
        {
            if (command == SingleInstance.SettingsCommand) flyout.Open();
            if (command == SingleInstance.StopCommand) desktop.Shutdown();
        }));
        desktop.Exit += (_, _) =>
        {
            tray.Hide(); // otherwise the icon stays until the mouse moves over it
            system.Terminate().Wait(TimeSpan.FromSeconds(3));
        };
    }
}

/// <summary>Writes errors from the actors to the log.</summary>
internal sealed class ErrorLogActor : ReceiveActor
{
    public ErrorLogActor(Log log) => Receive<Akka.Event.Error>(e => log.Write(Language.Text($"Fehler: {e.Message} {e.Cause?.Message}", $"Error: {e.Message} {e.Cause?.Message}")));
}
