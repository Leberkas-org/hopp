using Velopack;
using Velopack.Sources;

namespace Hopp;

internal interface IUpdates
{
    /// <summary>False for self-built copies that the installer did not set up.</summary>
    bool Installed { get; }

    /// <summary>Is a downloaded update ready?</summary>
    bool Waiting { get; }

    /// <summary>Looks for the latest version and downloads it. True if an update is ready afterwards.</summary>
    Task<bool> DownloadAsync();

    /// <summary>Installs the update once this program has ended, then starts it again.</summary>
    void InstallAfterExit(params string[] restartArgs);
}

internal sealed class GithubUpdates : IUpdates
{
    private const string Repository = "https://github.com/Leberkas-org/hopp";

    private readonly UpdateManager _manager = new(new GithubSource(Repository, null, false));

    public bool Installed => _manager.IsInstalled;
    public bool Waiting => _manager.UpdatePendingRestart is not null;

    // Task.Run, because checksums and delta updates would block the user interface otherwise.
    public Task<bool> DownloadAsync() => Task.Run(async () =>
    {
        if (await _manager.CheckForUpdatesAsync() is { } update) await _manager.DownloadUpdatesAsync(update);
        return Waiting;
    });

    public void InstallAfterExit(params string[] restartArgs) =>
        _manager.WaitExitThenApplyUpdates(null, silent: true, restart: true, restartArgs);
}

internal sealed record UpdateTimings
{
    public TimeSpan Check { get; init; } = TimeSpan.FromDays(1);
    public TimeSpan Tick { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>How long it must be quiet. Also covers the retries when an output device is missing while switching.</summary>
    public TimeSpan Quiet { get; init; } = TimeSpan.FromMinutes(1);
}

/// <summary>Keeps the program up to date. It only restarts when that disturbs nobody.</summary>
internal sealed class Updater(IUpdates updates, Func<bool> isQuiet, Action exit, UpdateTimings timings, Log log)
{
    /// <summary>Marks a start after installing an update: Keep leaves the sound output as it is.</summary>
    public const string AfterUpdate = "--after-update", Keep = "keep", Switch = "switch";

    /// <param name="checkNow">False right after an update. If installing fails, Hopp would otherwise restart again and again.</param>
    public async Task RunAsync(bool checkNow, CancellationToken stop = default)
    {
        if (!updates.Installed) return;
        if (!checkNow) await Task.Delay(timings.Check, stop);
        while (true)
        {
            var nextCheck = Environment.TickCount64 + (long)timings.Check.TotalMilliseconds;
            if (await DownloadAsync() && await WaitForQuietAsync(nextCheck, stop) && Install(updates, Keep, log))
            {
                exit();
                return;
            }
            await Task.Delay(TimeSpan.FromMilliseconds(Math.Max(0, nextCheck - Environment.TickCount64)), stop);
        }
    }

    /// <summary>At program start: installs an update left over from before. True if Hopp should exit for it.</summary>
    public static bool InstallWaiting(IUpdates updates, Log log) => updates.Installed && updates.Waiting && Install(updates, Switch, log);

    private async Task<bool> DownloadAsync()
    {
        try
        {
            return await updates.DownloadAsync();
        }
        catch (Exception e) // Network, files and Velopack report errors with many different exceptions.
        {
            log.Write(Language.Text($"Kein Update geladen: {e.Message}", $"No update downloaded: {e.Message}"));
            return false;
        }
    }

    private async Task<bool> WaitForQuietAsync(long until, CancellationToken stop)
    {
        var since = Environment.TickCount64;
        while (Environment.TickCount64 < until)
        {
            await Task.Delay(timings.Tick, stop);
            if (!isQuiet()) since = Environment.TickCount64;
            else if (Environment.TickCount64 - since >= timings.Quiet.TotalMilliseconds) return true;
        }
        return false;
    }

    private static bool Install(IUpdates updates, string output, Log log)
    {
        try
        {
            updates.InstallAfterExit(AfterUpdate, output);
            log.Write(Language.Text("Update wird eingespielt", "Hopp installs the update"));
            return true;
        }
        catch (Exception e)
        {
            log.Write(Language.Text($"Update nicht eingespielt: {e.Message}", $"Update not installed: {e.Message}"));
            return false;
        }
    }
}
