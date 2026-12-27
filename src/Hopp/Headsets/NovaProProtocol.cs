namespace Hopp.Headsets;

/// <summary>
/// SteelSeries Arctis Nova Pro Wireless. Protocol based on HeadsetControl
/// (steelseries_arctis_nova_pro_wireless.hpp), states verified on the device.
/// </summary>
internal sealed class NovaProProtocol : HeadsetProtocol
{
    public override string Name => "Arctis Nova Pro Wireless";
    public override byte[] Request { get; } = Pad(0x06, 0xb0);
    public override TimeSpan PollInterval => TimeSpan.FromSeconds(1);

    // Interface 4 has two collections, only the one with ffc0 answers the request.
    public override bool Matches(string path, ushort usagePage) =>
        usagePage == 0xffc0 &&
        (path.Contains("vid_1038&pid_12e0&mi_04") || path.Contains("vid_1038&pid_12e5&mi_04"));

    public override HeadsetState? Parse(ReadOnlySpan<byte> report)
    {
        // Replies to SteelSeries GG arrive the same way.
        if (report.Length < 16 || report[0] != 0x06 || report[1] != 0xb0) return null;
        return report[15] switch
        {
            0x01 => new HeadsetState.NotInUse(), // the battery is always 0 then
            // 08 = wireless, 04 = wired and full, 02 = charging by cable (only according to HeadsetControl)
            0x08 or 0x04 or 0x02 => new HeadsetState.InUse(Math.Min((int)report[6], 8) * 100 / 8),
            var other => new HeadsetState.Unknown(Language.Text($"unbekannter Wert 0x{other:x2}", $"unknown value 0x{other:x2}")),
        };
    }
}
