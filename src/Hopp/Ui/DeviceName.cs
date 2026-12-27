using System.Text.RegularExpressions;

namespace Hopp.Ui;

/// <summary>Shortens the long device names of Windows, "Headphones (A50 Game)" becomes "A50 Game".</summary>
internal static partial class DeviceName
{
    // If only the kind of device comes first, the name in brackets says more. Windows uses its own language here.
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

    /// <summary>Short name, or the full one if it could be mistaken for another device.</summary>
    public static string In(IEnumerable<OutputChoice> devices, OutputChoice device)
    {
        var name = Short(device.Name);
        return devices.Any(d => d.Id != device.Id && Short(d.Name) == name) ? device.Name : name;
    }
}
