using Akka.Actor;
using Akka.TestKit.Xunit;
using Hopp.Headsets;
using Hopp.Station;

namespace Hopp.Tests;

/// <summary>Starts a station actor and reads its log.</summary>
public abstract class RecoveryTestBase : TestKit
{
    private protected const string Replug = "The A50 station does not answer. Disconnect its USB cable. After a few seconds, connect it again.";
    private protected static readonly byte[] Docked = [0x02, 0x0c, 0x06, 0, 0x06, 0, 93, 0, 1];
    private protected static readonly HeadsetState Silent = new HeadsetState.Unknown("Station does not answer");
    private protected static readonly StationTimings Fast = new()
    {
        Poll = TimeSpan.FromMilliseconds(20), Silence = TimeSpan.FromMilliseconds(200),
        Reopen = TimeSpan.FromMilliseconds(20), Pause = TimeSpan.FromMinutes(1),
    };

    private readonly TempFolder _folder = new();
    private readonly Log _log;

    protected RecoveryTestBase() => _log = new Log(_folder.File("log.txt"));

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _folder.Dispose();
    }

    private protected void Start(Func<IStation?> open, StationTimings? timings = null, FakeReset? reset = null)
    {
        var (log, probe, times, resets) = (_log, TestActor, timings ?? Fast, reset ?? new FakeReset());
        var finder = new FuncFinder(open);
        Sys.ActorOf(Props.Create(() => new Parent(Props.Create(() => new StationActor(finder, times, resets, log)), probe)));
    }

    private protected string[] LogLines(string part = "Outage: ")
    {
        if (!File.Exists(_folder.File("log.txt"))) return [];
        // The actor may be writing at the same time.
        using var file = new FileStream(_folder.File("log.txt"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return new StreamReader(file).ReadToEnd().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Where(l => l.Contains(part)).ToArray();
    }

    private sealed class FuncFinder(Func<IStation?> open) : IStationFinder
    {
        public IStation? Open() => open();
    }

    private sealed class Parent : ReceiveActor
    {
        public Parent(Props child, IActorRef target)
        {
            Context.ActorOf(child);
            ReceiveAny(target.Tell);
        }
    }
}

public class RecoveryTests : RecoveryTestBase
{
    private void WaitForReplug() => FishForMessage(m => m is HeadsetState.Unknown { Reason: Replug });

    private void WaitForAnswer() => FishForMessage(m => m is HeadsetState.NotInUse);

    [Fact]
    public void Steps_run_in_order_and_are_logged()
    {
        var station = new FakeStation(new A50Protocol()) { Path = "usb-path" };
        station.Send(0x02, 0x0c, 0x01, 0xab);
        var opened = 0;
        Start(() => { opened++; return station; });

        ExpectMsg(Silent);
        Assert.Equal(0, station.ControlWrites);
        WaitForReplug();
        Assert.Equal(2, opened);
        Assert.True(station.ControlWrites > 0);

        var lines = LogLines();
        Assert.Equal(4, lines.Length);
        Assert.Contains("Astro A50 does not answer, no answer so far", lines[0]);
        Assert.Contains("Connection open for 0 s, Windows running for ", lines[0]);
        Assert.Matches(@"Requests: [1-9]\d*, failed: 0, other reports: 1, last 020c01ab0+\. G HUB: (not )?running\. Path: usb-path$", lines[0]);
        Assert.EndsWith("step 1, open the connection again: done", lines[1]);
        Assert.EndsWith("step 2, request over the control endpoint: sent", lines[2]);
        Assert.Contains("step 3, ask the user to reconnect the station. Requests: ", lines[3]);
    }

    [Fact]
    public void Opening_again_helps_and_a_later_outage_starts_with_the_first_step()
    {
        var first = new FakeStation(new A50Protocol());
        var second = new FakeStation(new A50Protocol()) { Answer = Docked };
        var opened = 0;
        Start(() => opened++ == 0 ? first : second);
        WaitForAnswer();
        AwaitCondition(() => LogLines().Length == 3);
        Assert.Matches("ended after .+, the station answers again. Last step: 1", LogLines()[2]);
        Assert.Equal(0, second.ControlWrites);

        second.Answer = null;
        FishForMessage(m => m.Equals(Silent));
        AwaitCondition(() => LogLines().Length >= 5);
        Assert.Contains("last answer 0 s ago", LogLines()[3]);
        Assert.Contains("step 1", LogLines()[4]);
        Assert.Equal(3, opened);
    }

    [Fact]
    public async Task Control_endpoint_helps_and_stays_in_use()
    {
        var station = new FakeStation(new A50Protocol()) { ControlAnswer = Docked };
        Start(() => station);
        WaitForAnswer();
        AwaitCondition(() => LogLines("ended").Length == 1);
        Assert.Contains("Last step: 2", LogLines("ended")[0]);
        var writes = station.Writes;
        await Task.Delay(500, TestContext.Current.CancellationToken);
        Assert.Equal(writes, station.Writes);
        Assert.Single(LogLines("does not answer,"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Late_answer_is_noticed_on_both_ways(bool control)
    {
        var station = new FakeStation(new A50Protocol());
        Start(() => station);
        WaitForReplug();
        if (control) station.ControlAnswer = Docked;
        else station.Answer = Docked;
        WaitForAnswer();
        AwaitCondition(() => LogLines("Last step: 3").Length == 1);
    }

    [Fact]
    public async Task Failing_requests_reach_the_last_step_without_flooding_the_log()
    {
        var station = new FakeStation(new A50Protocol()) { FailWrites = true, FailControl = true };
        Start(() => station);
        FishForMessage(m => m.Equals(Silent));
        WaitForReplug();
        Assert.Contains("(error 31)", LogLines()[0]);
        Assert.Matches(@"step 2, .+: failed, .+ \(error 31\)", LogLines()[2]);

        while (HasMessages) ExpectMsg<HeadsetState>();
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        Assert.Equal(4, LogLines().Length);
        while (HasMessages) ExpectMsg(new HeadsetState.Unknown(Replug)); // no change between reasons
    }

    [Fact]
    public async Task Long_silence_adds_no_lines()
    {
        Start(() => new FakeStation(new A50Protocol()));
        WaitForReplug();
        var lines = LogLines("").Length;
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        Assert.Equal(lines, LogLines("").Length);
    }

    [Fact]
    public void Failed_reopening_is_logged_once()
    {
        var station = new FakeStation(new A50Protocol());
        var opened = 0;
        Start(() => opened++ is > 0 and < 4 ? throw WindowsError.Create(5) : station);
        WaitForReplug();
        Assert.Matches(@"step 1, .+: failed, .+ \(error 5\)", LogLines()[1]);
        Assert.EndsWith("step 1, open the connection again: done", LogLines()[2]);
        Assert.Equal(5, LogLines().Length);
    }

    [Fact]
    public void Replugging_after_the_last_step_ends_the_outage()
    {
        var old = new FakeStation(new A50Protocol());
        IStation? current = old;
        Start(() => current);
        WaitForReplug();
        current = null;
        old.Unplug();
        FishForMessage(m => m is HeadsetState.Unknown { Reason: "Station not found" });
        Assert.Contains("the station is no longer found. Last step: 3", LogLines()[^1]);

        var replugged = new FakeStation(new A50Protocol());
        current = replugged;
        FishForMessage(m => m.Equals(Silent)); // still silent: from the first step again
        AwaitCondition(() => LogLines("step 1").Length == 2);
        replugged.Answer = Docked;
        WaitForAnswer();
    }

    [Fact]
    public void Reset_wakes_the_station()
    {
        var silent = new FakeStation(new A50Protocol());
        IStation? current = silent;
        var reset = new FakeReset { IsOn = true, OnRun = () => { current = null; silent.Unplug(); } };
        Start(() => current, reset: reset);
        FishForMessage(m => m is HeadsetState.Unknown { Reason: "Station not found" });
        AwaitCondition(() => LogLines("step 3, reset the USB port: started").Length == 1);
        Assert.Single(LogLines("the station is no longer found. Last step: 3"));
        Assert.True(silent.ControlWrites > 0); // the steps without admin rights come first

        current = new FakeStation(new A50Protocol()) { Answer = Docked };
        WaitForAnswer();
        Assert.Equal(1, reset.Runs);
        Assert.Empty(LogLines("ask the user"));
    }

    [Fact]
    public void Reset_runs_once_until_the_station_answers()
    {
        var old = new FakeStation(new A50Protocol());
        var replugged = new FakeStation(new A50Protocol()) { Path = "new" };
        IStation current = old;
        var reset = new FakeReset { IsOn = true, OnRun = () => { current = replugged; old.Unplug(); } };
        Start(() => current, reset: reset);
        WaitForReplug();
        Assert.Equal(1, reset.Runs);

        replugged.Answer = Docked;
        WaitForAnswer();
        replugged.Answer = null;
        AwaitCondition(() => reset.Runs == 2);
    }

    [Fact]
    public void Failed_reset_leads_to_the_request_to_the_user()
    {
        Start(() => new FakeStation(new A50Protocol()), reset: new FakeReset { IsOn = true, Fails = true });
        WaitForReplug();
        Assert.Single(LogLines("step 3, reset the USB port: failed, no task"));
        Assert.Single(LogLines("step 4, ask the user"));
    }

    [Fact]
    public void Reset_does_not_run_without_consent()
    {
        var reset = new FakeReset();
        Start(() => new FakeStation(new A50Protocol()), reset: reset);
        WaitForReplug();
        Assert.Equal(0, reset.Runs);
    }

    [Fact]
    public void Task_runs_only_the_reset_and_only_when_hopp_starts_it()
    {
        var task = System.Xml.Linq.XDocument.Parse(StationReset.TaskXml("S-1-5-21-1", @"C:\A & B\Hopp.exe")).Root!;
        string Value(string name) => Assert.Single(task.Descendants(task.Name.Namespace + name)).Value;
        Assert.Equal("S-1-5-21-1", Value("UserId"));
        Assert.Equal(@"C:\A & B\Hopp.exe", Value("Command"));
        Assert.Equal("--reset-station", Value("Arguments"));
        Assert.Empty(task.Descendants(task.Name.Namespace + "Triggers"));
    }

    [Fact]
    public async Task Silent_nova_is_not_recovered()
    {
        var station = new FakeStation(new NovaProProtocol());
        var opened = 0;
        Start(() => { opened++; return station; });
        ExpectMsg(Silent);
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        Assert.Equal(1, opened);
        Assert.Equal(0, station.ControlWrites);
        Assert.Empty(LogLines());
    }

    [Fact]
    public async Task Sleep_is_not_silence_but_silence_afterwards_is()
    {
        var clock = new JumpingClock();
        var station = new FakeStation(new A50Protocol()) { Answer = Docked };
        Start(() => station, Fast with { Silence = TimeSpan.FromSeconds(1), Clock = clock });
        WaitForAnswer();
        clock.Jump(TimeSpan.FromHours(8));
        AwaitCondition(() => LogLines("Pause of 0.08:00:").Length == 1);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Empty(LogLines());

        station.Answer = null;
        clock.Jump(TimeSpan.FromHours(1));
        AwaitCondition(() => LogLines("Pause of ").Length == 2);
        Assert.Empty(LogLines());
        FishForMessage(m => m.Equals(Silent));
        Assert.Contains("last answer 0.01:00:", LogLines()[0]);
    }
}

[Collection("Language")]
public class GermanRecoveryTests : RecoveryTestBase
{
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        Language.IsGerman = false;
    }

    [Fact]
    public void Outage_in_german()
    {
        Language.IsGerman = true;
        Start(() => new FakeStation(new A50Protocol()));
        FishForMessage(m => m is HeadsetState.Unknown { Reason: "Die A50-Station antwortet nicht. USB-Kabel der Station kurz abziehen und wieder einstecken." });
        var lines = LogLines("Ausfall: ");
        Assert.Equal(4, lines.Length);
        Assert.Contains("Astro A50 antwortet nicht, noch keine Antwort. Verbindung offen seit", lines[0]);
        Assert.EndsWith("Schritt 1, Verbindung neu öffnen: ausgeführt", lines[1]);
        Assert.EndsWith("Schritt 2, Anfrage über den Steuerkanal: gesendet", lines[2]);
        Assert.Contains("Schritt 3, um Neueinstecken bitten", lines[3]);
    }
}
