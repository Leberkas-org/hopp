using System.Runtime.InteropServices;
using Avalonia;
using Hopp.Headsets;
using Hopp.Station;
using Velopack;

namespace Hopp;

/// <summary>
/// Schaltet die Tonausgabe danach um, ob das Headset benutzt wird.
///   Hopp          dauerhaft überwachen; läuft es schon, öffnet sich die Auswahl
///   Hopp --once   einmal abfragen, ohne umzuschalten (Exit-Code 0 = nicht in Benutzung, 1 = in Benutzung, 2 = unbekannt)
///   Hopp --stop   laufende Überwachung beenden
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
        // Muss zuerst laufen: Installation und Update rufen das Programm mit eigenen Argumenten auf und erwarten, dass es
        // sich gleich beendet. Ein wartendes Update spielt Hopp selbst ein, sonst würde schon ein zweiter Start oder
        // --once das laufende Programm neu starten.
        var firstRun = false;
        VelopackApp.Build()
            .SetAutoApplyOnStartup(false)
            .OnFirstRun(_ => firstRun = true)
            .OnBeforeUninstallFastCallback(_ => CreateAutostart(new Log(LogFile)).Set(false))
            .Run();

        switch (args)
        {
            case []:
                return Run(firstRun, null);
            case [Updater.AfterUpdate, var output]:
                return Run(false, output);
            case ["--once"]:
                var state = OneTimeQuery.RunAsync(new HidStationFinder(), TimeSpan.FromSeconds(7)).GetAwaiter().GetResult();
                Console.WriteLine(state.Describe());
                return OneTimeQuery.ExitCode(state);
            case ["--stop"]:
                var stopped = SingleInstance.Send(Name, SingleInstance.StopCommand);
                Console.WriteLine(stopped ? Language.Text("Die Überwachung wurde beendet.", "Monitoring was stopped.") : Language.Text("Die Überwachung läuft nicht.", "Monitoring is not running."));
                return 0;
            default:
                Console.WriteLine(Language.Text("Aufruf: Hopp [--once | --stop]", "Usage: Hopp [--once | --stop]"));
                return 2;
        }
    }

    private static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name);
    private static string LogFile => Path.Combine(Folder, "Hopp.log");

    // Installiert ist das ...\HoppApp\current\Hopp.exe, der Pfad bleibt bei Updates gleich.
    private static Autostart CreateAutostart(Log log) =>
        new(Name, Environment.ProcessPath!, () => Autostart.RemoveTask(Name), log);

    /// <param name="afterUpdate">Nach einem Update <see cref="Updater.Keep"/> oder <see cref="Updater.Switch"/>, sonst null.</param>
    private static int Run(bool firstRun, string? afterUpdate)
    {
        // Vor Windows 11 24H2 öffnet Windows trotz Manifest eine Konsole nur für dieses Programm.
        if (GetConsoleProcessList(new uint[2], 2) == 1) FreeConsole();

        using var instance = SingleInstance.TryAcquire(Name);
        if (instance is null)
        {
            AllowSetForegroundWindow(AnyProcess); // damit das laufende Programm sein Fenster nach vorn holen darf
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
