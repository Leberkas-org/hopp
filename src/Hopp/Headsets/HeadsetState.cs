namespace Hopp.Headsets;

/// <summary>State of the headset, independent of the model.</summary>
internal abstract record HeadsetState
{
    /// <summary>Out of the dock (A50) or turned on (Nova).</summary>
    public sealed record InUse(int Battery) : HeadsetState;

    /// <summary>In the dock (A50) or turned off (Nova, which then reports no battery level).</summary>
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
