namespace Hopp.Headsets;

/// <summary>Astro A50 Gen 5. Protokoll nach HeadsetControl (logitech_astro_a50.hpp).</summary>
internal sealed class A50Protocol : HeadsetProtocol
{
    public override string Name => "Astro A50";
    public override byte[] Request { get; } = Pad(0x02, 0x0c, 0x03, 0x00, 0x06, 0x0c);
    public override TimeSpan PollInterval => TimeSpan.FromSeconds(2);

    // Nach einem PC-Neustart bleibt die Station manchmal stumm, bis sie neu verbunden wird.
    public override bool CanReconnect => true;

    public override bool Matches(string path, ushort usagePage) => path.Contains("vid_046d&pid_0b1c&mi_08");

    public override HeadsetState? Parse(ReadOnlySpan<byte> report)
    {
        // Die Station schickt auch andere Meldungen (Lautstärke usw.).
        if (report.Length < 9 || report[0] != 0x02 || report[1] != 0x0c || report[2] < 6 || report[4] != 0x06) return null;
        return report[8] != 0 ? new HeadsetState.NotInUse(report[6]) : new HeadsetState.InUse(report[6]);
    }
}
