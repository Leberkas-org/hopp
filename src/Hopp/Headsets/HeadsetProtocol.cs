namespace Hopp.Headsets;

/// <summary>Alles, was sich zwischen den Headsets unterscheidet.</summary>
internal abstract class HeadsetProtocol
{
    /// <summary>Länge aller Meldungen, bei beiden Stationen gleich.</summary>
    public const int ReportSize = 64;

    public static readonly IReadOnlyList<HeadsetProtocol> All = [new A50Protocol(), new NovaProProtocol()];

    public abstract string Name { get; }

    /// <summary>Leseabfrage für den Akkustand. Einstellungen werden nie geändert.</summary>
    public abstract byte[] Request { get; }

    public abstract TimeSpan PollInterval { get; }

    /// <summary>Hilft es, den USB-Anschluss einer stummen Station neu zu verbinden?</summary>
    public virtual bool CanReconnect => false;

    /// <param name="path">Gerätepfad in Kleinbuchstaben.</param>
    public abstract bool Matches(string path, ushort usagePage);

    /// <summary>Liefert null bei Meldungen, die keine Antwort auf <see cref="Request"/> sind.</summary>
    public abstract HeadsetState? Parse(ReadOnlySpan<byte> report);

    protected static byte[] Pad(params ReadOnlySpan<byte> start)
    {
        var report = new byte[ReportSize];
        start.CopyTo(report);
        return report;
    }
}
