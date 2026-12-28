using System.Runtime.InteropServices;
using Avalonia;
using Microsoft.Win32;

namespace Hopp.Ui;

/// <summary>Position and look of the taskbar. All values in physical pixels.</summary>
internal static partial class Taskbar
{
    internal const uint ExToolWindow = 0x80;
    private const int SmallIconWidth = 49;
    private const uint NearestMonitor = 2;
    private const int ClickRange = 300; // the menu with the hidden icons lies next to the taskbar
    private const string Personalize = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string Advanced = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    [StructLayout(LayoutKind.Sequential)]
    internal struct Rect
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public Rect Monitor, WorkArea;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X, Y;
    }

    [LibraryImport("user32.dll")]
    private static partial nint MonitorFromWindow(nint window, uint fallback);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfo(nint monitor, ref MonitorInfo info);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetCursorPos(out Point point);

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

    public static Rect Screen()
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        GetMonitorInfo(MonitorFromWindow(Handle, NearestMonitor), ref info);
        return info.Monitor;
    }

    /// <summary>The mouse if it is at the taskbar, null if it is elsewhere, for example after use of the keyboard.</summary>
    public static PixelPoint? Click(Rect bounds, double scale)
    {
        var range = (int)(ClickRange * scale);
        return GetCursorPos(out var p) && p.X >= bounds.Left - range && p.X < bounds.Right + range
            && p.Y >= bounds.Top - range && p.Y < bounds.Bottom + range ? new PixelPoint(p.X, p.Y) : null;
    }

    public static bool IsVertical(Rect bounds) => bounds.Bottom - bounds.Top > bounds.Right - bounds.Left;

    /// <summary>Position of a window next to the taskbar, at any edge of the screen, centred on a point but never beyond the taskbar.</summary>
    /// <param name="gap">Distance to the taskbar and the edges of the screen; negative if the window has a transparent margin.</param>
    public static PixelPoint Beside(Rect bounds, Rect screen, PixelSize size, int gap, PixelPoint point)
    {
        static int Along(int center, int length, int start, int end, int gap) =>
            Math.Max(start + gap, Math.Min(center - length / 2, end - length - gap));
        if (IsVertical(bounds))
        {
            var isLeft = bounds.Left - screen.Left < screen.Right - bounds.Right;
            return new PixelPoint(isLeft ? bounds.Right + gap : bounds.Left - size.Width - gap,
                Along(point.Y, size.Height, bounds.Top, bounds.Bottom, gap));
        }
        var isTop = bounds.Top - screen.Top < screen.Bottom - bounds.Bottom;
        return new PixelPoint(Along(point.X, size.Width, bounds.Left, bounds.Right, gap),
            isTop ? bounds.Bottom + gap : bounds.Top - size.Height - gap);
    }

    /// <summary>
    /// Is the left edge free? With left alignment the Start button is there, otherwise the widgets button if it is on.
    /// A taskbar at the side of the screen is too narrow.
    /// </summary>
    public static bool HasRoomOnTheLeft() => Find() is { } bar && !IsVertical(bar.Bounds) &&
        HasRoomOnTheLeft(Registry.GetValue(Advanced, "TaskbarAl", null), Registry.GetValue(Advanced, "TaskbarDa", null));

    /// <summary>Windows centres the taskbar and shows the widgets button as long as nothing is stored.</summary>
    public static bool HasRoomOnTheLeft(object? alignment, object? widgets) => alignment is not 0 && widgets is 0;

    public static bool IsLight() => Registry.GetValue(Personalize, "SystemUsesLightTheme", 0) is 1;
}
