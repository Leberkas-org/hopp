namespace Hopp.Tests;

public sealed class UpdaterTests : IDisposable
{
    private static readonly UpdateTimings Fast = new()
    {
        Check = TimeSpan.FromSeconds(30), Tick = TimeSpan.FromMilliseconds(10), Quiet = TimeSpan.FromMilliseconds(100),
    };

    private readonly TempFolder _folder = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Log _log;
    private readonly FakeUpdates _updates = new();
    private volatile bool _quiet = true;
    private int _exits;

    public UpdaterTests() => _log = new Log(_folder.File("log.txt"));

    public void Dispose()
    {
        _stop.Cancel();
        _folder.Dispose();
    }

    private string LogText => File.Exists(_folder.File("log.txt")) ? File.ReadAllText(_folder.File("log.txt")) : "";

    private Task Start(UpdateTimings? timings = null, bool checkNow = true) =>
        new Updater(_updates, () => _quiet, () => Interlocked.Increment(ref _exits), timings ?? Fast, _log).RunAsync(checkNow, _stop.Token);

    private static async Task Until(Func<bool> condition)
    {
        for (var i = 0; i < 300 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition());
    }

    [Fact]
    public async Task Installs_a_new_version_and_keeps_the_output()
    {
        _updates.Results.Enqueue(() => true);
        await Start().WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Equal(["--after-update keep"], _updates.Installs);
        Assert.Equal(1, _exits);
    }

    [Fact]
    public async Task Waits_until_it_was_quiet_long_enough()
    {
        _quiet = false;
        _updates.Results.Enqueue(() => true);
        var run = Start(Fast with { Quiet = TimeSpan.FromMilliseconds(400) });
        await Task.Delay(600, TestContext.Current.CancellationToken);
        Assert.Empty(_updates.Installs);

        _quiet = true;
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.Empty(_updates.Installs);
        await run.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        Assert.Single(_updates.Installs);
    }

    [Fact]
    public async Task Looks_again_after_a_failure_and_logs_it()
    {
        _updates.Results.Enqueue(() => throw new HttpRequestException("kein Netz"));
        _updates.Results.Enqueue(() => false);
        _updates.Results.Enqueue(() => true);
        await Start(Fast with { Check = TimeSpan.FromMilliseconds(500) }).WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        Assert.Equal(3, _updates.Checks);
        Assert.Contains("kein Netz", LogText);
        Assert.Single(_updates.Installs);
    }

    [Fact]
    public async Task Does_not_look_without_installation()
    {
        _updates.Installed = false;
        await Start();
        Assert.Equal(0, _updates.Checks);
        Assert.False(Updater.InstallWaiting(_updates, _log));
    }

    [Fact]
    public async Task Does_not_look_right_after_an_update()
    {
        _updates.Results.Enqueue(() => true);
        _ = Start(checkNow: false);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Equal(0, _updates.Checks);
        Assert.Empty(_updates.Installs);
    }

    [Fact]
    public async Task Failed_installation_is_logged_and_not_repeated_before_the_next_check()
    {
        _updates.InstallError = new FileNotFoundException("Update.exe fehlt");
        _updates.Results.Enqueue(() => true);
        _ = Start();
        await Until(() => LogText.Contains("Update.exe fehlt"));
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Equal(1, _updates.InstallAttempts);
        Assert.Equal(0, _exits);
    }

    [Fact]
    public void Waiting_update_is_installed_at_start_and_sets_the_output()
    {
        Assert.False(Updater.InstallWaiting(_updates, _log));
        _updates.Waiting = true;
        Assert.True(Updater.InstallWaiting(_updates, _log));
        Assert.Equal(["--after-update switch"], _updates.Installs);

        _updates.InstallError = new FileNotFoundException("Update.exe fehlt");
        Assert.False(Updater.InstallWaiting(_updates, _log));
    }
}
