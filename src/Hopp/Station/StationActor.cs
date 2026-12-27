using Akka.Actor;
using Hopp.Headsets;

namespace Hopp.Station;

internal sealed record StationTimings
{
    public TimeSpan Silence { get; init; } = TimeSpan.FromSeconds(7);
    public TimeSpan Reopen { get; init; } = TimeSpan.FromSeconds(3);
    public TimeSpan ReconnectWait { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan WriteTimeout { get; init; } = TimeSpan.FromSeconds(1);
    public TimeSpan? Poll { get; init; } // null = Vorgabe des Headsets
}

/// <summary>Hält die Verbindung zur Station und meldet dem Elternaktor jeden gelesenen <see cref="HeadsetState"/>.</summary>
internal sealed class StationActor : ReceiveActor, IWithTimers
{
    private const int MaxReconnects = 3;

    private sealed record Open;
    private sealed record Poll;
    private sealed record Written(int Connection);
    private sealed record Received(int Connection, byte[] Report);
    private sealed record Lost(int Connection, string Reason);
    private sealed record ReconnectDone(bool Success);

    private readonly IStationFinder _finder;
    private readonly Func<Task<bool>> _reconnect;
    private readonly StationTimings _timings;
    private readonly Log _log;

    private IStation? _station;
    private int _connection; // Nachrichten einer alten Verbindung werden daran erkannt.
    private DateTime _lastReply;
    private DateTime _lastReconnect = DateTime.MinValue;
    private int _reconnects;

    public ITimerScheduler Timers { get; set; } = null!;

    public StationActor(IStationFinder finder, Func<Task<bool>> reconnect, StationTimings timings, Log log)
    {
        _finder = finder;
        _reconnect = reconnect;
        _timings = timings;
        _log = log;

        Receive<Open>(_ => OnOpen());
        Receive<Poll>(_ => OnPoll());
        Receive<Written>(_ => { });
        Receive<Received>(m => m.Connection == _connection, OnReceived);
        Receive<Received>(_ => { });
        Receive<Lost>(m => m.Connection == _connection, m => Retry(m.Reason));
        Receive<Lost>(_ => { });
        Receive<ReconnectDone>(m =>
        {
            if (!m.Success) _log.Write(Language.Text("Neu verbinden nicht möglich, ist die Aufgabe eingerichtet?", "Cannot reconnect, is the scheduled task set up?"));
        });
    }

    protected override void PreStart() => Self.Tell(new Open());

    protected override void PostStop() => Close();

    private void OnOpen()
    {
        try
        {
            _station = _finder.Open();
        }
        catch (IOException e)
        {
            Retry(e.Message);
            return;
        }
        if (_station is null)
        {
            Retry(Language.Text("Ladestation nicht gefunden", "Base station not found"));
            return;
        }

        _lastReply = DateTime.UtcNow;
        Read();
        Timers.StartPeriodicTimer("poll", new Poll(), TimeSpan.Zero, _timings.Poll ?? _station.Protocol.PollInterval);
    }

    private void OnPoll()
    {
        if (_station is null) return;
        if (DateTime.UtcNow - _lastReply > _timings.Silence)
        {
            _lastReply = DateTime.UtcNow;
            Report(new HeadsetState.Unknown(Language.Text("Station antwortet nicht", "Base station does not answer")));
            Reconnect();
        }

        var connection = _connection;
        _station.WriteAsync(_station.Protocol.Request).WaitAsync(_timings.WriteTimeout)
            .PipeTo(Self, success: () => new Written(connection), failure: e => new Lost(connection, e.Message));
    }

    private void OnReceived(Received message)
    {
        if (_station!.Protocol.Parse(message.Report) is { } state)
        {
            _lastReply = DateTime.UtcNow;
            _reconnects = 0;
            Report(state);
        }
        Read();
    }

    private void Read()
    {
        var connection = _connection;
        _station!.ReadAsync()
            .PipeTo(Self, success: r => new Received(connection, r), failure: e => new Lost(connection, e.Message));
    }

    private void Reconnect()
    {
        if (!_station!.Protocol.CanReconnect || _reconnects >= MaxReconnects) return;
        if (DateTime.UtcNow - _lastReconnect < _timings.ReconnectWait) return;
        _reconnects++;
        _lastReconnect = DateTime.UtcNow;
        _log.Write(Language.Text($"Station wird neu verbunden (Versuch {_reconnects} von {MaxReconnects})", $"Reconnecting base station (attempt {_reconnects} of {MaxReconnects})"));
        _reconnect().PipeTo(Self, success: ok => new ReconnectDone(ok), failure: _ => new ReconnectDone(false));
    }

    private void Retry(string reason)
    {
        Close();
        Report(new HeadsetState.Unknown(reason));
        Timers.StartSingleTimer("open", new Open(), _timings.Reopen);
    }

    private void Close()
    {
        Timers.Cancel("poll");
        _connection++;
        _station?.Dispose();
        _station = null;
    }

    private static void Report(HeadsetState state) => Context.Parent.Tell(state);
}
