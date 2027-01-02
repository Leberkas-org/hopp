using System.ComponentModel;
using System.Diagnostics;
using Akka.Actor;
using Hopp.Headsets;

namespace Hopp.Station;

internal sealed record StationTimings
{
    public TimeSpan Silence { get; init; } = TimeSpan.FromSeconds(7);
    public TimeSpan Reopen { get; init; } = TimeSpan.FromSeconds(3);
    public TimeSpan WriteTimeout { get; init; } = TimeSpan.FromSeconds(1);
    public TimeSpan Pause { get; init; } = TimeSpan.FromSeconds(7); // a longer gap means the PC was asleep
    public TimeSpan? Poll { get; init; } // null = default of the headset
    public TimeProvider Clock { get; init; } = TimeProvider.System;
}

/// <summary>Keeps the connection to the station and reports every <see cref="HeadsetState"/> read to the parent actor.</summary>
internal sealed class StationActor : ReceiveActor, IWithTimers
{
    private const int LoggedBytes = 16;

    private sealed record Open;
    private sealed record Poll;
    private sealed record Written(int Connection, bool Control);
    private sealed record WriteFailed(int Connection, bool Control, Exception Error);
    private sealed record Received(int Connection, byte[] Report);
    private sealed record Lost(int Connection, string Reason);

    /// <param name="Error">null if the reset was started.</param>
    private sealed record ResetStarted(string? Error);

    private enum Step { Reopen, Control, Reset, AskUser }

    /// <summary>From the start of the silence until the station answers or is gone. Outlives the connection.</summary>
    private sealed class Outage(TimeSpan start)
    {
        public TimeSpan Start => start;
        public Step Step;
        public int Number = 1; // of the step, because the reset is not always permitted
        public bool Succeeded, FailureLogged; // result of the current step
    }

    private readonly IStationFinder _finder;
    private readonly StationTimings _timings;
    private readonly IStationReset _reset;
    private readonly Log _log;
    private readonly long _started;

    private IStation? _station;
    private int _connection; // identifies messages from an old connection
    private TimeSpan _opened;
    private bool _control; // send over the control endpoint
    private string? _path; // null while no station is found

    private Outage? _outage;
    private bool _resetTried; // since the last answer. Outlives the outage, because the reset ends it
    private TimeSpan _lastActive;
    private TimeSpan _silentSince; // restarts with every step
    private TimeSpan? _lastReply;

    // Since the last answer, only for the log.
    private int _sent, _failed, _others;
    private string _lastError = "", _lastOther = "";

    public ITimerScheduler Timers { get; set; } = null!;

    public StationActor(IStationFinder finder, StationTimings timings, IStationReset reset, Log log)
    {
        _finder = finder;
        _timings = timings;
        _reset = reset;
        _log = log;
        _started = timings.Clock.GetTimestamp();

        Receive<Open>(_ => OnOpen());
        Receive<Poll>(_ => OnPoll());
        Receive<Written>(m => m.Connection == _connection, m =>
        {
            if (m.Control) LogControlStep(null);
        });
        Receive<Written>(_ => { });
        Receive<WriteFailed>(m => m.Connection == _connection, OnWriteFailed);
        Receive<WriteFailed>(_ => { });
        Receive<ResetStarted>(m => LogOutage(
            $"Schritt 3, USB-Anschluss neu verbinden: {(m.Error is null ? "gestartet" : $"fehlgeschlagen, {m.Error}")}",
            $"step 3, reset the USB port: {(m.Error is null ? "started" : $"failed, {m.Error}")}"));
        Receive<Received>(m => m.Connection == _connection, OnReceived);
        Receive<Received>(_ => { });
        Receive<Lost>(m => m.Connection == _connection, m => Retry(m.Reason));
        Receive<Lost>(_ => { });
    }

    private TimeSpan Now => _timings.Clock.GetElapsedTime(_started);

    protected override void PreStart() => Self.Tell(new Open());

    protected override void PostStop() => Close();

    private void OnOpen()
    {
        CheckPause();
        try
        {
            _station = _finder.Open();
        }
        catch (IOException e)
        {
            _lastError = WindowsError.Describe(e);
            if (_outage is { Step: Step.Reopen, Succeeded: false, FailureLogged: false } failed)
            {
                failed.FailureLogged = true;
                LogOutage($"Schritt 1, Verbindung neu öffnen: fehlgeschlagen, {_lastError}", $"step 1, open the connection again: failed, {_lastError}");
            }
            Retry(e.Message);
            return;
        }
        if (_station is null)
        {
            EndOutage("die Station wird nicht mehr gefunden", "the station is no longer found");
            _path = null;
            Retry(Language.Text("Ladestation nicht gefunden", "Station not found"));
            return;
        }

        _opened = Now;
        if (_station.Path != _path) OnAppeared(_station);
        // Without recovery a failing station keeps the reason of the failure.
        else if (!_station.Protocol.CanRecover) _silentSince = Now;
        if (_outage is null) _control = false;
        if (_outage is { Step: Step.Reopen, Succeeded: false } outage)
        {
            outage.Succeeded = true;
            _silentSince = Now;
            LogOutage("Schritt 1, Verbindung neu öffnen: ausgeführt", "step 1, open the connection again: done");
        }
        Read();
        Timers.StartPeriodicTimer("poll", new Poll(), TimeSpan.Zero, _timings.Poll ?? _station.Protocol.PollInterval);
    }

    private void OnAppeared(IStation station)
    {
        EndOutage("die Station hat einen neuen Gerätepfad", "the station has a new device path");
        _path = station.Path;
        _lastReply = null;
        _silentSince = Now;
        ResetCounters();
        _log.Write(Language.Text($"{station.Protocol.Name} gefunden: {_path}", $"{station.Protocol.Name} found: {_path}"));
    }

    private void OnPoll()
    {
        if (_station is null) return;
        CheckPause();
        if (Now - _silentSince > _timings.Silence && !OnSilent(_station.Protocol)) return;

        // It is unknown which way a station replugged in the meantime answers, so try both in turn.
        if (_outage?.Step == Step.AskUser) _control = !_control;
        var (connection, control) = (_connection, _control);
        var request = _station.Protocol.Request;
        _sent++;
        (control ? _station.WriteControlAsync(request) : _station.WriteAsync(request)).WaitAsync(_timings.WriteTimeout)
            .PipeTo(Self, success: () => new Written(connection, control), failure: e => new WriteFailed(connection, control, e));
    }

    /// <summary>Starts the next recovery step. Returns false if the connection was closed for it.</summary>
    private bool OnSilent(HeadsetProtocol protocol)
    {
        if (!protocol.CanRecover)
        {
            _silentSince = Now;
            Report(new HeadsetState.Unknown(Silent));
            return true;
        }

        switch (_outage?.Step)
        {
            case null:
                LogStart(protocol);
                _outage = new Outage(_silentSince);
                _silentSince = Now;
                Report(new HeadsetState.Unknown(Silent));
                Close();
                Self.Tell(new Open());
                return false;
            case Step.Reopen:
                NextStep(Step.Control);
                _control = true;
                break;
            case Step.Control when _reset.IsOn && !_resetTried:
                NextStep(Step.Reset);
                _resetTried = true;
                _reset.RunAsync().PipeTo(Self, success: () => new ResetStarted(null), failure: e => new ResetStarted(e.Message));
                break;
            case Step.Control or Step.Reset:
                NextStep(Step.AskUser);
                LogOutage($"Schritt {_outage.Number}, um Neueinstecken bitten. {Counters}", $"step {_outage.Number}, ask the user to reconnect the station. {Counters}");
                Report(new HeadsetState.Unknown(Replug));
                break;
        }
        return true;
    }

    private void NextStep(Step step)
    {
        _outage!.Step = step;
        _outage.Number++;
        _outage.Succeeded = _outage.FailureLogged = false;
        _silentSince = Now;
    }

    private void OnWriteFailed(WriteFailed message)
    {
        _failed++;
        _lastError = WindowsError.Describe(message.Error);
        // The station may reject only this way, so the connection stays open.
        if (message.Control) LogControlStep(_lastError);
        else Retry(message.Error.Message);
    }

    private void OnReceived(Received message)
    {
        if (_station!.Protocol.Parse(message.Report) is { } state)
        {
            EndOutage("die Station antwortet wieder", "the station answers again");
            _lastReply = _silentSince = Now;
            _resetTried = false;
            ResetCounters();
            Report(state);
        }
        else
        {
            _others++;
            _lastOther = Convert.ToHexStringLower(message.Report.AsSpan(0, Math.Min(LoggedBytes, message.Report.Length)));
        }
        Read();
    }

    private void Read()
    {
        var connection = _connection;
        _station!.ReadAsync()
            .PipeTo(Self, success: r => new Received(connection, r), failure: e => new Lost(connection, e.Message));
    }

    private void Retry(string reason)
    {
        Close();
        // During an outage the display must not alternate between two reasons.
        if (_outage is not null) reason = _outage.Step == Step.AskUser ? Replug : Silent;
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

    /// <summary>Time asleep is not silence.</summary>
    private void CheckPause()
    {
        var gap = Now - _lastActive;
        _lastActive = Now;
        if (gap <= _timings.Pause) return;
        _silentSince = Now;
        _log.Write(Language.Text($"Pause von {Format(gap)}, vermutlich Energiesparmodus", $"Pause of {Format(gap)}, probably sleep mode"));
    }

    private void LogStart(HeadsetProtocol protocol)
    {
        var reply = _lastReply is { } last
            ? Language.Text($"letzte Antwort vor {Format(Now - last)}", $"last answer {Format(Now - last)} ago")
            : Language.Text("noch keine Antwort", "no answer so far");
        var opened = Format(Now - _opened);
        var windows = Format(TimeSpan.FromMilliseconds(Environment.TickCount64));
        LogOutage(
            $"{protocol.Name} antwortet nicht, {reply}. Verbindung offen seit {opened}, Windows läuft seit {windows}. {Counters}. G HUB: {GHub()}. Pfad: {_path}",
            $"{protocol.Name} does not answer, {reply}. Connection open for {opened}, Windows running for {windows}. {Counters}. G HUB: {GHub()}. Path: {_path}");
    }

    /// <param name="error">null if the request was sent.</param>
    private void LogControlStep(string? error)
    {
        if (_outage is not { Step: Step.Control, Succeeded: false } outage) return;
        if (error is null)
        {
            outage.Succeeded = true;
            LogOutage("Schritt 2, Anfrage über den Steuerkanal: gesendet", "step 2, request over the control endpoint: sent");
        }
        else if (!outage.FailureLogged)
        {
            outage.FailureLogged = true;
            LogOutage($"Schritt 2, Anfrage über den Steuerkanal: fehlgeschlagen, {error}", $"step 2, request over the control endpoint: failed, {error}");
        }
    }

    private void EndOutage(string german, string english)
    {
        if (_outage is null) return;
        var (length, step) = (Format(Now - _outage.Start), _outage.Number);
        LogOutage($"beendet nach {length}, {german}. Letzter Schritt: {step}. {Counters}", $"ended after {length}, {english}. Last step: {step}. {Counters}");
        _outage = null;
    }

    private void LogOutage(string german, string english) => _log.Write(Language.Text($"Ausfall: {german}", $"Outage: {english}"));

    private string Counters
    {
        get
        {
            var error = _lastError == "" ? "" : Language.Text($", letzter Fehler: {_lastError}", $", last error: {_lastError}");
            var other = _others == 0 ? "" : Language.Text($", zuletzt {_lastOther}", $", last {_lastOther}");
            return Language.Text(
                $"Anfragen: {_sent}, fehlgeschlagen: {_failed}{error}, andere Meldungen: {_others}{other}",
                $"Requests: {_sent}, failed: {_failed}{error}, other reports: {_others}{other}");
        }
    }

    private void ResetCounters()
    {
        _sent = _failed = _others = 0;
        _lastError = _lastOther = "";
    }

    /// <summary>G HUB talks to the station too. Its update service always runs and does not count.</summary>
    private static string GHub()
    {
        try
        {
            var processes = ((string[])["lghub", "lghub_agent"]).SelectMany(Process.GetProcessesByName).ToArray();
            foreach (var process in processes) process.Dispose();
            return processes.Length > 0 ? Language.Text("läuft", "running") : Language.Text("läuft nicht", "not running");
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            return Language.Text("unbekannt", "unknown");
        }
    }

    private static string Format(TimeSpan time) =>
        time < TimeSpan.FromMinutes(2) ? FormattableString.Invariant($"{time.TotalSeconds:F0} s") : time.ToString(@"d\.hh\:mm\:ss");

    private static string Silent => Language.Text("Station antwortet nicht", "Station does not answer");

    private static string Replug => Language.Text(
        "Die A50-Station antwortet nicht. USB-Kabel der Station kurz abziehen und wieder einstecken.",
        "The A50 station does not answer. Disconnect its USB cable. After a few seconds, connect it again.");

    private static void Report(HeadsetState state) => Context.Parent.Tell(state);
}
