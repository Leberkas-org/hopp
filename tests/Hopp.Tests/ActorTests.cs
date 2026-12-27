using Akka.Actor;
using Akka.TestKit.Xunit;
using Hopp.Audio;
using Hopp.Headsets;
using Hopp.Station;

namespace Hopp.Tests;

public class ActorTests : TestKit
{
    private static readonly OutputChoice Headset = new("h", "Headset"), Speaker = new("s", "Lautsprecher");
    private static readonly StationTimings Fast = new()
    {
        Poll = TimeSpan.FromMilliseconds(20), Silence = TimeSpan.FromMilliseconds(100),
        Reopen = TimeSpan.FromMilliseconds(50), ReconnectWait = TimeSpan.Zero,
    };

    private readonly TempFolder _folder = new();
    private readonly Log _log;
    private readonly SettingsStore _settings;
    private int _reconnects;

    public ActorTests()
    {
        _log = new Log(_folder.File("log.txt"));
        _settings = new SettingsStore(_folder.File("settings.json"), _log);
        _settings.Update(s => s with { InUse = Headset, NotInUse = Speaker });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _folder.Dispose();
    }

    private void StartStation(StationTimings timings, params IStation?[] stations)
    {
        Func<Task<bool>> reconnect = () => { Interlocked.Increment(ref _reconnects); return Task.FromResult(true); };
        var finder = new FakeFinder(stations);
        var log = _log;
        var probe = TestActor;
        Sys.ActorOf(Props.Create(() => new Forwarder(Props.Create(() => new StationActor(finder, reconnect, timings, log)), probe)));
    }

    [Fact]
    public void Station_polls_and_reports_state()
    {
        var station = new FakeStation(new NovaProProtocol());
        station.Send(0x06, 0x10); // unrelated report
        station.Send(0x06, 0xb0, 0, 0, 1, 0, 8, 8, 8, 0, 2, 6, 3, 1, 8, 8);
        StartStation(Fast with { Silence = TimeSpan.FromMinutes(1) }, station);
        ExpectMsg(new HeadsetState.InUse(100));
        AwaitCondition(() => station.Writes >= 2);
    }

    [Fact]
    public void Station_is_found_later_and_after_unplugging()
    {
        var first = new FakeStation(new NovaProProtocol());
        var second = new FakeStation(new NovaProProtocol());
        second.Send(0x06, 0xb0, 0, 0, 1, 0, 0, 8, 8, 0, 2, 6, 3, 1, 4, 1);
        first.Unplug();
        StartStation(Fast with { Silence = TimeSpan.FromMinutes(1) }, null, first, second);
        ExpectMsg<HeadsetState.Unknown>();
        ExpectMsg<HeadsetState.Unknown>();
        ExpectMsg(new HeadsetState.NotInUse());
        Assert.True(first.Disposed);
    }

    [Fact]
    public void Silent_a50_is_reconnected_three_times_and_again_after_an_answer()
    {
        var station = new FakeStation(new A50Protocol());
        StartStation(Fast, station);
        for (var i = 0; i < 5; i++) ExpectMsg<HeadsetState.Unknown>();
        Assert.Equal(3, _reconnects);

        station.Send(0x02, 0x0c, 0x06, 0, 0x06, 0, 93, 0, 1);
        FishForMessage(m => m is HeadsetState.NotInUse);
        AwaitCondition(() => _reconnects == 6);
    }

    [Fact]
    public void Reconnects_keep_their_distance()
    {
        StartStation(Fast with { ReconnectWait = TimeSpan.FromMinutes(1) }, new FakeStation(new A50Protocol()));
        for (var i = 0; i < 4; i++) ExpectMsg<HeadsetState.Unknown>();
        Assert.Equal(1, _reconnects);
    }

    [Fact]
    public void Silent_nova_is_not_reconnected()
    {
        StartStation(Fast, new FakeStation(new NovaProProtocol()));
        for (var i = 0; i < 3; i++) ExpectMsg<HeadsetState.Unknown>();
        Assert.Equal(0, _reconnects);
    }

    [Fact]
    public void Audio_is_switched_only_when_use_changes()
    {
        var audio = CreateTestProbe();
        var states = new System.Collections.Concurrent.ConcurrentQueue<HeadsetState>();
        Action<HeadsetState> display = states.Enqueue;
        var log = _log;
        var idle = Props.Create(() => new Idle());
        var toProbe = Props.Create(() => new Forwarder(Props.Empty, audio.Ref));
        var headset = Sys.ActorOf(Props.Create(() => new HeadsetActor(idle, toProbe, display, log)));

        headset.Tell(new HeadsetState.InUse(100));
        audio.ExpectMsg(new AudioActor.Switch(true));
        headset.Tell(new HeadsetState.InUse(88)); // only the battery
        headset.Tell(new HeadsetState.Unknown("stumm"));
        headset.Tell(new HeadsetState.InUse(88)); // back to the same state
        audio.ExpectNoMsg(TimeSpan.FromMilliseconds(200));
        headset.Tell(new HeadsetState.NotInUse());
        audio.ExpectMsg(new AudioActor.Switch(false));
        Assert.Equal(5, states.Count);
    }

    [Fact]
    public void Restart_for_an_update_keeps_the_output_while_not_in_use()
    {
        var audio = CreateTestProbe();
        Action<HeadsetState> display = _ => { };
        var log = _log;
        var idle = Props.Create(() => new Idle());
        var toProbe = Props.Create(() => new Forwarder(Props.Empty, audio.Ref));
        var headset = Sys.ActorOf(Props.Create(() => new HeadsetActor(idle, toProbe, display, log, false)));

        headset.Tell(new HeadsetState.Unknown("reading"));
        headset.Tell(new HeadsetState.NotInUse());
        audio.ExpectNoMsg(TimeSpan.FromMilliseconds(200));
        headset.Tell(new HeadsetState.InUse(100));
        audio.ExpectMsg(new AudioActor.Switch(true));
    }

    private IActorRef StartAudio(FakeOutputs outputs, int retryMs = 50)
    {
        var retry = TimeSpan.FromMilliseconds(retryMs);
        var (settings, log) = (_settings, _log);
        return Sys.ActorOf(Props.Create(() => new AudioActor(outputs, settings, retry, log)));
    }

    [Fact]
    public void Audio_uses_the_configured_outputs()
    {
        var outputs = new FakeOutputs { Devices = [Headset, Speaker] };
        var audio = StartAudio(outputs);
        audio.Tell(new AudioActor.Switch(true));
        audio.Tell(new AudioActor.Switch(false));
        AwaitCondition(() => outputs.Set.Count == 2);
        Assert.Equal(["h", "s"], outputs.Set);
        Assert.Empty(outputs.Calls);
    }

    [Fact]
    public void Calls_follow_their_own_choice_or_the_sound()
    {
        var chat = new OutputChoice("c", "Chat");
        _settings.Update(s => s with { SwitchCalls = true, InUseCalls = chat });
        var outputs = new FakeOutputs { Devices = [Headset, Speaker, chat] };
        var audio = StartAudio(outputs);
        audio.Tell(new AudioActor.Switch(true));
        audio.Tell(new AudioActor.Switch(false));
        AwaitCondition(() => outputs.Calls.Count == 2);
        Assert.Equal(["h", "s"], outputs.Set);
        Assert.Equal(["c", "s"], outputs.Calls);
    }

    [Fact]
    public void A_missing_call_device_does_not_repeat_the_sound_switch()
    {
        var chat = new OutputChoice("c", "Chat");
        _settings.Update(s => s with { SwitchCalls = true, InUseCalls = chat });
        var outputs = new FakeOutputs { Devices = [Headset, Speaker] };
        StartAudio(outputs, retryMs: 300).Tell(new AudioActor.Switch(true));
        AwaitCondition(() => outputs.Lists >= 3);
        outputs.Devices = [Headset, Speaker, chat];
        AwaitCondition(() => outputs.Calls.Count == 1);
        Assert.Equal(["h"], outputs.Set);
    }

    [Fact]
    public void Audio_waits_for_a_late_device_and_accepts_a_new_id()
    {
        var outputs = new FakeOutputs();
        StartAudio(outputs, retryMs: 500).Tell(new AudioActor.Switch(true));
        AwaitCondition(() => outputs.Lists >= 1);
        outputs.Devices = [new OutputChoice("neu", Headset.Name)];
        AwaitCondition(() => outputs.Set.Count == 1);
        Assert.Equal(["neu"], outputs.Set);
    }

    [Fact]
    public async Task Audio_gives_up_after_five_retries()
    {
        var outputs = new FakeOutputs();
        StartAudio(outputs).Tell(new AudioActor.Switch(true));
        AwaitCondition(() => outputs.Lists == 6);
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Equal(6, outputs.Lists);
    }

    [Fact]
    public async Task Audio_drops_the_old_retry_when_use_changes()
    {
        var outputs = new FakeOutputs { Devices = [Speaker] };
        var audio = StartAudio(outputs);
        audio.Tell(new AudioActor.Switch(true)); // headset missing
        audio.Tell(new AudioActor.Switch(false));
        AwaitCondition(() => outputs.Set.Count == 1);
        outputs.Devices = [Headset, Speaker];
        await Task.Delay(300, TestContext.Current.CancellationToken);
        Assert.Equal(["s"], outputs.Set);
    }

    [Fact]
    public async Task Audio_stays_unchanged_without_a_choice()
    {
        _settings.Update(_ => new Settings());
        var outputs = new FakeOutputs { Devices = [Headset, Speaker] };
        StartAudio(outputs).Tell(new AudioActor.Switch(true));
        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.Empty(outputs.Set);
    }

    /// <summary>Starts a child and forwards everything to the test.</summary>
    private sealed class Forwarder : ReceiveActor
    {
        public Forwarder(Props child, IActorRef target)
        {
            if (!child.Equals(Props.Empty)) Context.ActorOf(child);
            ReceiveAny(target.Tell);
        }
    }

    private sealed class Idle : ReceiveActor;
}
