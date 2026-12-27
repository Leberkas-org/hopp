using Akka.Actor;
using Hopp.Audio;
using Hopp.Headsets;

namespace Hopp;

/// <summary>Verteilt den Zustand der Station an Protokoll, Tonausgabe und Anzeige.</summary>
internal sealed class HeadsetActor : ReceiveActor
{
    private HeadsetState? _last;
    private bool? _lastInUse; // zuletzt umgeschaltet; bleibt bei Unknown erhalten, damit danach nicht erneut umgeschaltet wird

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
