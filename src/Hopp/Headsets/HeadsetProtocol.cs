namespace Hopp.Headsets;

/// <summary>Everything that differs between the headsets.</summary>
internal abstract class HeadsetProtocol
{
    /// <summary>Length of all reports, the same for both stations.</summary>
    public const int ReportSize = 64;

    public static readonly IReadOnlyList<HeadsetProtocol> All = [new A50Protocol(), new NovaProProtocol()];

    public abstract string Name { get; }

    /// <summary>Read request for the battery level. Settings are never changed.</summary>
    public abstract byte[] Request { get; }

    public abstract TimeSpan PollInterval { get; }

    /// <summary>Does a connected station sometimes stay silent, so that recovery is worth trying?</summary>
    public virtual bool CanRecover => false;

    /// <param name="path">Device path in lower case.</param>
    public abstract bool Matches(string path, ushort usagePage);

    /// <summary>Returns null for reports that do not answer <see cref="Request"/>.</summary>
    public abstract HeadsetState? Parse(ReadOnlySpan<byte> report);

    protected static byte[] Pad(params ReadOnlySpan<byte> start)
    {
        var report = new byte[ReportSize];
        start.CopyTo(report);
        return report;
    }
}
