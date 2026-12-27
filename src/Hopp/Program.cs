using System.Runtime.InteropServices;
using Avalonia;
using Hopp.Headsets;
using Hopp.Station;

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
        switch (args)
        {
            case []:
                return Run();
            case ["--once"]:
                var state = OneTimeQuery.RunAsync(new HidStationFinder(), TimeSpan.FromSeconds(7)).GetAwaiter().GetResult();
                Console.WriteLine(state.Describe());
                return OneTimeQuery.ExitCode(state);
            case ["--stop"]:
                var stopped = SingleInstance.Send(Name, SingleInstance.StopCommand);
                Console.WriteLine(stopped ? "Die Überwachung wurde beendet." : "Die Überwachung läuft nicht.");
                return 0;
            default:
                Console.WriteLine("Aufruf: Hopp [--once | --stop]");
                return 2;
        }
    }

    private static int Run()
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

        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Name);
        var log = new Log(Path.Combine(folder, "Hopp.log"));
        try
        {
            log.Write("Überwachung gestartet");
            var settings = new SettingsStore(Path.Combine(folder, "settings.json"), log);
            var result = AppBuilder.Configure(() => new App(instance, log, settings))
                .UsePlatformDetect()
                .StartWithClassicDesktopLifetime([]);
            log.Write("Überwachung beendet");
            return result;
        }
        catch (Exception e)
        {
            log.Write($"Abgebrochen: {e}");
            return 1;
        }
    }
}
