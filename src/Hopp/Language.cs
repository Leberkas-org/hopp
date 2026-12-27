using System.Runtime.InteropServices;

namespace Hopp;

/// <summary>Deutsch auf einem deutschen Windows, sonst Englisch. Beide Fassungen stehen dort, wo der Text gebraucht wird.</summary>
internal static partial class Language
{
    private const int PrimaryMask = 0x3ff, German = 0x07;

    // Direkt bei Windows gefragt, weil .NET mit InvariantGlobalization keine Sprache kennt.
    [LibraryImport("kernel32.dll")]
    private static partial ushort GetUserDefaultUILanguage();

    public static bool IsGerman { get; set; } = Matches(GetUserDefaultUILanguage());

    /// <summary>Die unteren Bits sind die Sprache, die oberen das Land.</summary>
    public static bool Matches(int languageId) => (languageId & PrimaryMask) == German;

    public static string Text(string german, string english) => IsGerman ? german : english;
}
