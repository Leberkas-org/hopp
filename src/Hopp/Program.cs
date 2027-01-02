using System.Runtime.InteropServices;
using Avalonia;
using Hopp.Headsets;
using Hopp.Station;
using Velopack;

namespace Hopp;

/// <summary>
/// Switches the sound output depending on whether the headset is in use.
///   Hopp          monitor permanently; if already running, the flyout opens
///   Hopp --once   query once without switching (exit code 0 = not in use, 1 = in use, 2 = unknown)
///   Hopp --stop   end the running program
/// </summary>
internal static partial class Program
{
    private const string Name = "Hopp";
    private const uint AnyProcess = uint.MaxValue;

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllowSetForegroundWindow(uint process);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetConsoleProcessList([Out] uint[] processes, uint count);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool FreeConsole();

    [STAThread]
    private static int Main(string[] args)
    {
        // Must run first: installation and update call the program with their own arguments and expect it
        // to exit right away. Hopp installs a waiting update itself, otherwise a second start or
        // --once would already restart the running program.
        var firstRun = false;
        VelopackApp.Build()
            .SetAutoApplyOnStartup(false)
            .OnFirstRun(_ => firstRun = true)
            .OnBeforeUninstallFastCallback(_ => OnUninstall(new Log(LogFile)))
            .Run();

        switch (args)
        {
            case []:
                return Run(firstRun, null);
            case [Updater.AfterUpdate, var output]:
                return Run(false, output);
            case [StationReset.Install or StationReset.Remove, var user]:
                return StationReset.RunElevated(args[0], user);
            case [StationReset.Reset]:
                return StationReset.RunReset();
            case ["--once"]:
                var state = OneTimeQuery.RunAsync(new HidStationFinder(), TimeSpan.FromSeconds(7)).GetAwaiter().GetResult();
                Console.WriteLine(state.Describe());
                return OneTimeQuery.ExitCode(state);
            case ["--stop"]:
                var stopped = SingleInstance.Send(Name, SingleInstance.StopCommand);
                Console.WriteLine(stopped ? Language.Text("Die Überwachung wurde beendet.", "Monitoring stopped.") : Language.Text("Die Überwachung läuft nicht.", "Monitoring is off."));
                return 0;
            default:
                Console.WriteLine(Language.Text("Aufruf: Hopp [--once | --stop]", "Usage: Hopp [--once | --stop]"));
                return 2;
        }
    }

    private static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name);
    private static string LogFile => Path.Combine(Folder, "Hopp.log");

    // When installed this is ...\HoppApp\current\Hopp.exe; the path stays the same across updates.
    private static Autostart CreateAutostart(Log log) =>
        new(Name, Environment.ProcessPath!, () => Autostart.RemoveTask(Name), log);

    private static void OnUninstall(Log log)
    {
        CreateAutostart(log).Set(false);
        var reset = new StationReset(log);
        // Velopack ends this call after 30 seconds. What stays without the consent of the user never starts by itself.
        if (reset.IsOn) reset.SetAsync(false).Wait(TimeSpan.FromSeconds(25));
    }

    /// <param name="afterUpdate"><see cref="Updater.Keep"/> or <see cref="Updater.Switch"/> after an update, otherwise null.</param>
    private static int Run(bool firstRun, string? afterUpdate)
    {
        // Before Windows 11 24H2, Windows opens a console just for this program despite the manifest.
        if (GetConsoleProcessList(new uint[2], 2) == 1) FreeConsole();

        using var instance = SingleInstance.TryAcquire(Name);
        if (instance is null)
        {
            AllowSetForegroundWindow(AnyProcess); // so that the running program may bring its window to the front
            SingleInstance.Send(Name, SingleInstance.SettingsCommand);
            return 0;
        }

        var log = new Log(LogFile);
        try
        {
            var version = typeof(Program).Assembly.GetName().Version?.ToString(3);
            log.Write(Language.Text($"Überwachung gestartet, Version {version}", $"Monitoring started, version {version}"));
            var updates = new GithubUpdates();
            if (afterUpdate is null && Updater.InstallWaiting(updates, log)) return 0;

            var settings = new SettingsStore(Path.Combine(Folder, "settings.json"), log);
            var result = AppBuilder.Configure(() => new App(instance, log, settings, updates, CreateAutostart(log), firstRun, afterUpdate))
                .UsePlatformDetect()
                .StartWithClassicDesktopLifetime([]);
            log.Write(Language.Text("Überwachung beendet", "Monitoring ended"));
            return result;
        }
        catch (Exception e)
        {
            log.Write(Language.Text($"Abgebrochen: {e}", $"Aborted: {e}"));
            return 1;
        }
    }
}
