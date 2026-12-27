using Velopack;
using Velopack.Sources;

namespace Hopp;

internal interface IUpdates
{
    /// <summary>Falsch bei selbst gebauten Kopien, die das Installationsprogramm nicht eingerichtet hat.</summary>
    bool Installed { get; }

    /// <summary>Liegt ein geladenes Update bereit?</summary>
    bool Waiting { get; }

    /// <summary>Sucht und lädt die neueste Fassung. Wahr, wenn danach ein Update bereitliegt.</summary>
    Task<bool> DownloadAsync();

    /// <summary>Spielt das Update ein, sobald sich dieses Programm beendet hat, und startet es dann neu.</summary>
    void InstallAfterExit(params string[] restartArgs);
}

internal sealed class GithubUpdates : IUpdates
{
    private const string Repository = "https://github.com/Leberkas-org/hopp";

    private readonly UpdateManager _manager = new(new GithubSource(Repository, null, false));

    public bool Installed => _manager.IsInstalled;
    public bool Waiting => _manager.UpdatePendingRestart is not null;

    // Task.Run, weil Prüfsummen und Teilupdates sonst die Oberfläche aufhalten.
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

    /// <summary>So lange muss Ruhe sein. Deckt auch die Wiederholungen ab, wenn beim Umschalten ein Ausgabegerät fehlt.</summary>
    public TimeSpan Quiet { get; init; } = TimeSpan.FromMinutes(1);
}

/// <summary>Hält das Programm aktuell. Neu gestartet wird nur, wenn es niemanden stört.</summary>
internal sealed class Updater(IUpdates updates, Func<bool> isQuiet, Action exit, UpdateTimings timings, Log log)
{
    /// <summary>Kennzeichnet einen Start nach dem Einspielen: Keep lässt die Tonausgabe, wie sie ist.</summary>
    public const string AfterUpdate = "--after-update", Keep = "keep", Switch = "switch";

    /// <param name="checkNow">Falsch direkt nach einem Update. Schlägt das Einspielen fehl, startet Hopp sonst immer wieder neu.</param>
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

    /// <summary>Beim Programmstart: spielt ein liegen gebliebenes Update ein. Wahr, wenn sich Hopp dafür beenden soll.</summary>
    public static bool InstallWaiting(IUpdates updates, Log log) => updates.Installed && updates.Waiting && Install(updates, Switch, log);

    private async Task<bool> DownloadAsync()
    {
        try
        {
            return await updates.DownloadAsync();
        }
        catch (Exception e) // Netz, Dateien und Velopack melden Fehler mit vielen verschiedenen Ausnahmen.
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
            log.Write(Language.Text("Update wird eingespielt", "Installing update"));
            return true;
        }
        catch (Exception e)
        {
            log.Write(Language.Text($"Update nicht eingespielt: {e.Message}", $"Update not installed: {e.Message}"));
            return false;
        }
    }
}
