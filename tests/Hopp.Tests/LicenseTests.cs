using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Hopp.Tests;

public class LicenseTests
{
    /// <summary>Fails when a new package is shipped whose license notice is still missing.</summary>
    [Fact]
    public void Every_shipped_package_has_a_notice()
    {
        var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", ".."));
        var named = Regex.Matches(File.ReadAllText(Path.Combine(root, "THIRD-PARTY-NOTICES.txt")), "^Packages: (.+)$", RegexOptions.Multiline)
            .SelectMany(m => m.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries)).ToHashSet();

        using var assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "src", "Hopp", "obj", "project.assets.json")));
        var shipped = assets.RootElement.GetProperty("targets").EnumerateObject().First().Value.EnumerateObject()
            .Where(p => p.Value.GetProperty("type").GetString() == "package" && ShipsFiles(p.Value))
            .Select(p => p.Name.Split('/')[0]).ToList();

        Assert.Contains("Avalonia", shipped);
        Assert.Empty(shipped.Except(named));
    }

    private static bool ShipsFiles(JsonElement package) =>
        (package.TryGetProperty("runtime", out var files) && files.EnumerateObject().Any(f => !f.Name.EndsWith("_._")))
        || (package.TryGetProperty("runtimeTargets", out var native) && native.EnumerateObject().Any(f => f.Name.StartsWith("runtimes/win-x64/")));

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
