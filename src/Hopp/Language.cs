using System.Runtime.InteropServices;

namespace Hopp;

/// <summary>German on a German Windows, English otherwise. Both versions stand where the text is used.</summary>
internal static partial class Language
{
    private const int PrimaryMask = 0x3ff, German = 0x07;

    // Asks Windows directly, because .NET knows no language with InvariantGlobalization.
    [LibraryImport("kernel32.dll")]
    private static partial ushort GetUserDefaultUILanguage();

    public static bool IsGerman { get; set; } = Matches(GetUserDefaultUILanguage());

    /// <summary>The lower bits are the language, the upper ones the region.</summary>
    public static bool Matches(int languageId) => (languageId & PrimaryMask) == German;

    public static string Text(string german, string english) => IsGerman ? german : english;
}
