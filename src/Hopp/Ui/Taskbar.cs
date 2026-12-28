using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Hopp.Ui;

/// <summary>Position and look of the taskbar. All values in physical pixels.</summary>
internal static partial class Taskbar
{
    internal const uint ExToolWindow = 0x80;
    private const int SmallIconWidth = 49;
    private const string Personalize = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string Advanced = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindow(string className, string? name);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Rect rect);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint window);

    [LibraryImport("user32.dll")]
    private static partial int GetSystemMetricsForDpi(int index, uint dpi);

    public static nint Handle => FindWindow("Shell_TrayWnd", null);

    public static (Rect Bounds, double Scale)? Find()
    {
        var bar = Handle;
        return bar != 0 && GetWindowRect(bar, out var bounds) ? (bounds, GetDpiForWindow(bar) / 96.0) : null;
    }

    /// <summary>Windows shows exactly this size; any other would be scaled and blurry.</summary>
    public static int TrayIconSize()
    {
        var bar = Handle;
        return GetSystemMetricsForDpi(SmallIconWidth, bar == 0 ? 96 : GetDpiForWindow(bar));
    }

    /// <summary>Is the left edge free? With left alignment the Start button is there, otherwise the widgets button if it is on.</summary>
    public static bool HasRoomOnTheLeft() =>
        HasRoomOnTheLeft(Registry.GetValue(Advanced, "TaskbarAl", null), Registry.GetValue(Advanced, "TaskbarDa", null));

    /// <summary>Windows centres the taskbar and shows the widgets button as long as nothing is stored.</summary>
    public static bool HasRoomOnTheLeft(object? alignment, object? widgets) => alignment is not 0 && widgets is 0;

    public static bool IsLight() => Registry.GetValue(Personalize, "SystemUsesLightTheme", 0) is 1;
}
