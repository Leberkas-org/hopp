using Akka.Actor;
using Hopp.Audio;
using Hopp.Headsets;

namespace Hopp;

/// <summary>Passes the state of the station on to the log, the sound output and the display.</summary>
internal sealed class HeadsetActor : ReceiveActor
{
    private HeadsetState? _last;
    private bool? _lastInUse; // last state switched to; kept on Unknown, so that nothing is switched again afterwards

    public HeadsetActor(Props station, Props audio, Action<HeadsetState> display, Log log, bool? lastInUse = null)
    {
        _lastInUse = lastInUse;
        var audioActor = Context.ActorOf(audio, "audio");
        Context.ActorOf(station, "station");

        Receive<HeadsetState>(state =>
        {
            if (state == _last) return;
            _last = state;
            log.Write(state.Describe());
            display(state);

            if (state is HeadsetState.Unknown) return;
            var inUse = state is HeadsetState.InUse;
            if (inUse == _lastInUse) return;
            _lastInUse = inUse;
            audioActor.Tell(new AudioActor.Switch(inUse));
        });
    }
}
