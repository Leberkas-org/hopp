using System.Collections.Concurrent;
using System.Threading.Channels;
using Hopp.Audio;
using Hopp.Headsets;
using Hopp.Station;

namespace Hopp.Tests;

internal sealed class FakeStation(HeadsetProtocol protocol) : IStation
{
    private readonly Channel<byte[]> _reports = Channel.CreateUnbounded<byte[]>();
    private CancellationTokenSource _closed = new();
    public int Writes, ControlWrites;
    public volatile bool Disposed, FailWrites, FailControl;
    public volatile byte[]? Answer, ControlAnswer; // sent back for every request, null = silent

    public HeadsetProtocol Protocol => protocol;
    public string Path { get; init; } = "fake";
    public void Send(params byte[] start)
    {
        var report = new byte[64];
        start.CopyTo(report, 0);
        _reports.Writer.TryWrite(report);
    }
    public void Unplug() => _reports.Writer.TryComplete(new IOException("abgezogen"));
    public async Task<byte[]> ReadAsync() => await _reports.Reader.ReadAsync(_closed.Token);
    public Task WriteAsync(byte[] report) => Write(ref Writes, FailWrites, Answer);
    public Task WriteControlAsync(byte[] report) => Write(ref ControlWrites, FailControl, ControlAnswer);
    private Task Write(ref int count, bool fail, byte[]? answer)
    {
        Interlocked.Increment(ref count);
        if (fail) return Task.FromException(WindowsError.Create(31));
        if (answer is not null) Send(answer);
        return Task.CompletedTask;
    }

    /// <summary>Ends the pending read. The station can be opened again afterwards.</summary>
    public void Dispose()
    {
        Disposed = true;
        Interlocked.Exchange(ref _closed, new CancellationTokenSource()).Cancel();
    }
}

internal sealed class FakeReset : IStationReset
{
    public int Runs;
    public volatile bool Fails;
    public Action OnRun { get; init; } = () => { };
    public bool IsOn { get; init; }
    public Task RunAsync()
    {
        Interlocked.Increment(ref Runs);
        if (Fails) return Task.FromException(new IOException("no task"));
        OnRun();
        return Task.CompletedTask;
    }
}

internal sealed class FakeFinder(params IStation?[] results) : IStationFinder
{
    private int _calls;
    public IStation? Open() => results[Math.Min(_calls++, results.Length - 1)];
}

/// <summary>The real clock, which can jump ahead as after sleep.</summary>
internal sealed class JumpingClock : TimeProvider
{
    private long _offset;
    public void Jump(TimeSpan time) => Interlocked.Add(ref _offset, (long)(time.TotalSeconds * TimestampFrequency));
    public override long GetTimestamp() => base.GetTimestamp() + Interlocked.Read(ref _offset);
}

internal sealed class FakeOutputs : IAudioOutputs
{
    public volatile OutputChoice[] Devices = [];
    public readonly ConcurrentQueue<string> Set = new(), Calls = new();
    public int Lists;
    public IReadOnlyList<OutputChoice> List() { Interlocked.Increment(ref Lists); return Devices; }
    public void SetDefault(string id, bool calls) => (calls ? Calls : Set).Enqueue(id);
}

internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("hopp").FullName;
    public string File(string name) => System.IO.Path.Combine(Path, name);
    public void Dispose() => Directory.Delete(Path, true);
}

internal sealed class FakeUpdates : IUpdates
{
    public readonly ConcurrentQueue<Func<bool>> Results = new();
    public readonly ConcurrentQueue<string> Installs = new();
    public volatile Exception? InstallError;
    public int Checks, InstallAttempts;

    public bool Installed { get; set; } = true;
    public bool Waiting { get; set; }
    public async Task<bool> DownloadAsync()
    {
        await Task.Yield();
        Interlocked.Increment(ref Checks);
        return Results.TryDequeue(out var result) && result();
    }
    public void InstallAfterExit(params string[] restartArgs)
    {
        Interlocked.Increment(ref InstallAttempts);
        if (InstallError is { } error) throw error;
        Installs.Enqueue(string.Join(' ', restartArgs));
    }
}
