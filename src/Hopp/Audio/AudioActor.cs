using Akka.Actor;

namespace Hopp.Audio;

/// <summary>Schaltet das Standardausgabegerät um und wiederholt fehlgeschlagene Versuche.</summary>
internal sealed class AudioActor : ReceiveActor, IWithTimers
{
    /// <summary>Kommt nur beim Wechsel, damit eine spätere Auswahl von Hand bestehen bleibt.</summary>
    internal sealed record Switch(bool InUse);

    private sealed record Attempt(bool InUse, bool Calls, int RetriesLeft);

    private const int Retries = 5;

    private readonly IAudioOutputs _outputs;
    private readonly SettingsStore _settings;
    private readonly TimeSpan _retryDelay;
    private readonly Log _log;

    public ITimerScheduler Timers { get; set; } = null!;

    public AudioActor(IAudioOutputs outputs, SettingsStore settings, TimeSpan retryDelay, Log log)
    {
        _outputs = outputs;
        _settings = settings;
        _retryDelay = retryDelay;
        _log = log;

        Receive<Switch>(m =>
        {
            Try(new Attempt(m.InUse, false, Retries));
            Try(new Attempt(m.InUse, true, Retries));
        });
        Receive<Attempt>(Try);
    }

    private void Try(Attempt attempt)
    {
        // Ton und Anrufe werden unabhängig wiederholt, damit nur das fehlende Gerät noch einmal gesetzt wird.
        var (timer, label) = attempt.Calls ? ("calls", Language.Text("Anrufe", "Calls")) : ("sound", Language.Text("Tonausgabe", "Sound output"));
        Timers.Cancel(timer);
        if (_settings.Current.Output(attempt.InUse, attempt.Calls) is not { } choice) return;
        try
        {
            var device = Find(choice);
            _outputs.SetDefault(device.Id, attempt.Calls);
            _log.Write($"{label}: {device.Name}");
        }
        catch (Exception e) // COM meldet Fehler mit vielen verschiedenen Ausnahmen.
        {
            _log.Write(Language.Text($"{label} nicht umgeschaltet: {e.Message}", $"{label} not switched: {e.Message}"));
            // Kurz nach dem Windows-Start fehlt das Audiogerät eventuell noch.
            if (attempt.RetriesLeft > 0)
                Timers.StartSingleTimer(timer, attempt with { RetriesLeft = attempt.RetriesLeft - 1 }, _retryDelay);
        }
    }

    private OutputChoice Find(OutputChoice choice)
    {
        var devices = _outputs.List();
        if (devices.FirstOrDefault(d => d.Id == choice.Id) is { } exact) return exact;
        // An einem anderen USB-Anschluss bekommt dasselbe Gerät eine neue ID.
        var sameName = devices.Where(d => d.Name == choice.Name).ToList();
        return sameName.Count == 1 ? sameName[0] : throw new InvalidOperationException(Language.Text($"{choice.Name} nicht gefunden", $"{choice.Name} not found"));
    }
}
