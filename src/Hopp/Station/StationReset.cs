using System.ComponentModel;
using System.Diagnostics;

namespace Hopp.Station;

/// <summary>Starts the task with administrator rights that install-reconnect.ps1 sets up.</summary>
internal static class StationReset
{
    private const string TaskName = "Reconnect A50 station";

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
