namespace Hopp.Headsets;

/// <summary>
/// SteelSeries Arctis Nova Pro Wireless. Protokoll nach HeadsetControl
/// (steelseries_arctis_nova_pro_wireless.hpp), Zustände am Gerät nachgemessen.
/// </summary>
internal sealed class NovaProProtocol : HeadsetProtocol
{
    public override string Name => "Arctis Nova Pro Wireless";
    public override byte[] Request { get; } = Pad(0x06, 0xb0);
    public override TimeSpan PollInterval => TimeSpan.FromSeconds(1);

    // Schnittstelle 4 hat zwei Sammlungen, nur die mit ffc0 beantwortet die Abfrage.
    public override bool Matches(string path, ushort usagePage) =>
        usagePage == 0xffc0 &&
        (path.Contains("vid_1038&pid_12e0&mi_04") || path.Contains("vid_1038&pid_12e5&mi_04"));

    public override HeadsetState? Parse(ReadOnlySpan<byte> report)
    {
        // Auf demselben Weg kommen auch Antworten an SteelSeries GG an.
        if (report.Length < 16 || report[0] != 0x06 || report[1] != 0xb0) return null;
        return report[15] switch
        {
            0x01 => new HeadsetState.NotInUse(), // Akku ist dann immer 0
            // 08 = ohne Kabel, 04 = am Kabel und voll, 02 = lädt am Kabel (nur laut HeadsetControl)
            0x08 or 0x04 or 0x02 => new HeadsetState.InUse(Math.Min((int)report[6], 8) * 100 / 8),
            var other => new HeadsetState.Unknown(Language.Text($"unbekannter Wert 0x{other:x2}", $"unknown value 0x{other:x2}")),
        };
    }
}
