namespace Hopp.Headsets;

/// <summary>Zustand des Headsets, unabhängig vom Modell.</summary>
internal abstract record HeadsetState
{
    /// <summary>Draußen (A50) oder eingeschaltet (Nova).</summary>
    public sealed record InUse(int Battery) : HeadsetState;

    /// <summary>In der Ladestation (A50) oder ausgeschaltet (Nova, meldet dann keinen Akkustand).</summary>
    public sealed record NotInUse(int? Battery = null) : HeadsetState;

    public sealed record Unknown(string Reason) : HeadsetState;

    public string Describe() => this switch
    {
        InUse s => $"In Benutzung (Akku {s.Battery} %)",
        NotInUse { Battery: { } battery } => $"Nicht in Benutzung (Akku {battery} %)",
        NotInUse => "Nicht in Benutzung",
        Unknown s => $"Unbekannt ({s.Reason})",
        _ => throw new InvalidOperationException(),
    };
}
