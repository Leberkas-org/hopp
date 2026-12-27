using System.ComponentModel;
using System.Diagnostics;

namespace Hopp.Station;

/// <summary>Startet die Aufgabe mit Administratorrechten, die install-reconnect.ps1 anlegt.</summary>
internal static class StationReset
{
    private const string TaskName = "A50 Station neu verbinden";

    public static async Task<bool> RunAsync()
    {
        try
        {
            var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"))
            {
                ArgumentList = { "/run", "/tn", TaskName },
                CreateNoWindow = true,
            };
            using var process = Process.Start(info)!;
            await process.WaitForExitAsync();
            return process.ExitCode == 0;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
