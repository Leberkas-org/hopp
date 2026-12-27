using System.Text.RegularExpressions;

namespace Hopp.Ui;

/// <summary>Kürzt die langen Gerätenamen von Windows, "Kopfhörer (A50 Game)" wird zu "A50 Game".</summary>
internal static partial class DeviceName
{
    // Steht vorn nur die Geräteart, ist der Name in der Klammer der aussagekräftige.
    [GeneratedRegex(@"^(Headphones?|Headset( Earphone)?|Speakers?|Digital Audio|Line|Kopfhörer|Lautsprecher|Digitalaudio)$", RegexOptions.IgnoreCase)]
    private static partial Regex Kind();

    [GeneratedRegex(@"^(?<front>.+?) \((\d+- ?)?(?<device>.+)\)$")]
    private static partial Regex Parts();

    public static string Short(string name)
    {
        var parts = Parts().Match(name);
        if (!parts.Success) return name;
        var front = parts.Groups["front"].Value;
        return Kind().IsMatch(front) ? parts.Groups["device"].Value : front.Replace("SteelSeries Sonar - ", "Sonar ");
    }

    /// <summary>Kurzer Name, bei Verwechslungsgefahr mit einem anderen Gerät der volle.</summary>
    public static string In(IEnumerable<OutputChoice> devices, OutputChoice device)
    {
        var name = Short(device.Name);
        return devices.Any(d => d.Id != device.Id && Short(d.Name) == name) ? device.Name : name;
    }
}
