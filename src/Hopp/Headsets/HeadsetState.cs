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
        InUse s => Language.Text($"In Benutzung (Akku {s.Battery} %)", $"In use (battery {s.Battery}%)"),
        NotInUse { Battery: { } battery } => Language.Text($"Nicht in Benutzung (Akku {battery} %)", $"Not in use (battery {battery}%)"),
        NotInUse => Language.Text("Nicht in Benutzung", "Not in use"),
        Unknown s => Language.Text($"Unbekannt ({s.Reason})", $"Unknown ({s.Reason})"),
        _ => throw new InvalidOperationException(),
    };
}
