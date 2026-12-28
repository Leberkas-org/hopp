using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Hopp.Ui;

/// <summary>Position and look of the taskbar. All values in physical pixels.</summary>
internal static partial class Taskbar
{
    internal const uint ExToolWindow = 0x80, ExNoActivate = 0x8000000;
    private const uint RootWindow = 2, NoSize = 0x1, NoMove = 0x2, NoActivate = 0x10;
    private const nint TopmostLayer = -1;
    private const int SmallIconWidth = 49;
    private const string Personalize = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X, Y;
    }

    [LibraryImport("user32.dll")]
    private static partial nint WindowFromPoint(Point point);

    [LibraryImport("user32.dll")]
    private static partial nint GetAncestor(nint window, uint kind);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindow(string className, string? name);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Rect rect);

    [LibraryImport("user32.dll")]
    private static partial uint GetDpiForWindow(nint window);

    [LibraryImport("user32.dll")]
    private static partial int GetSystemMetricsForDpi(int index, uint dpi);

    public static (Rect Bounds, double Scale)? Find()
    {
        var bar = FindWindow("Shell_TrayWnd", null);
        return bar != 0 && GetWindowRect(bar, out var bounds) ? (bounds, GetDpiForWindow(bar) / 96.0) : null;
    }

    /// <summary>Checks a point in the free margin at the left edge. False in full screen or while the taskbar is hidden.</summary>
    public static bool IsUncovered(Rect bounds)
    {
        var bar = FindWindow("Shell_TrayWnd", null);
        var point = new Point { X = bounds.Left + 4, Y = (bounds.Top + bounds.Bottom) / 2 };
        return bar != 0 && GetAncestor(WindowFromPoint(point), RootWindow) == bar;
    }

    /// <summary>Puts a window above the taskbar without taking the focus.</summary>
    public static void BringAbove(nint window) => SetWindowPos(window, TopmostLayer, 0, 0, 0, 0, NoSize | NoMove | NoActivate);

    /// <summary>Windows shows exactly this size; any other would be scaled and blurry.</summary>
    public static int TrayIconSize()
    {
        var bar = FindWindow("Shell_TrayWnd", null);
        return GetSystemMetricsForDpi(SmallIconWidth, bar == 0 ? 96 : GetDpiForWindow(bar));
    }

    public static bool IsLight() => Registry.GetValue(Personalize, "SystemUsesLightTheme", 0) is 1;
}
