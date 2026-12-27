using System.Collections.Concurrent;
using System.Threading.Channels;
using Hopp.Audio;
using Hopp.Headsets;
using Hopp.Station;

namespace Hopp.Tests;

internal sealed class FakeStation(HeadsetProtocol protocol) : IStation
{
    private readonly Channel<byte[]> _reports = Channel.CreateUnbounded<byte[]>();
    public int Writes;
    public volatile bool Disposed;

    public HeadsetProtocol Protocol => protocol;
    public void Send(params byte[] start)
    {
        var report = new byte[64];
        start.CopyTo(report, 0);
        _reports.Writer.TryWrite(report);
    }
    public void Unplug() => _reports.Writer.TryComplete(new IOException("abgezogen"));
    public async Task<byte[]> ReadAsync() => await _reports.Reader.ReadAsync();
    public Task WriteAsync(byte[] report) { Interlocked.Increment(ref Writes); return Task.CompletedTask; }
    public void Dispose() => Disposed = true;
}

internal sealed class FakeFinder(params IStation?[] results) : IStationFinder
{
    private int _calls;
    public IStation? Open() => results[Math.Min(_calls++, results.Length - 1)];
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
