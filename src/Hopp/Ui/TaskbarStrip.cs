using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace Hopp.Ui;

/// <summary>
/// A small window inside the taskbar. It has to be a child window of the taskbar: while the quick settings are open,
/// Windows raises the taskbar above all normal windows, topmost ones included, and often leaves it there afterwards.
/// Avalonia cannot create such a window. It is layered, otherwise the taskbar would paint over it.
/// </summary>
internal sealed unsafe partial class TaskbarStrip(Action clicked)
{
    private const string ClassName = "HoppTaskbarStrip";
    private const uint Child = 0x40000000, Visible = 0x10000000, ClipSiblings = 0x4000000, Popup = 0x80000000;
    private const uint ExTopmost = 0x8, ExLayered = 0x80000, ExNoActivate = 0x8000000;
    private const uint NoSize = 0x1, NoMove = 0x2, NoActivate = 0x10, Previous = 3, PerPixelAlpha = 2;
    private const uint MouseActivate = 0x21, MouseMove = 0x200, LeftUp = 0x202, RightUp = 0x205, MouseHover = 0x2A1, MouseLeave = 0x2A3;
    private const uint AddTool = 0x432, UpdateTipText = 0x439, ShowTip = 0x411, MoveTip = 0x412;
    private const uint IdIsWindow = 0x1, Track = 0x20, Absolute = 0x80, AlwaysTip = 0x1, NotifyHover = 0x1, NotifyLeave = 0x2;
    private const int HandCursor = 32649, HoverMilliseconds = 500;

    private static TaskbarStrip? _current;
    private static bool _registered;
    private nint _window, _tip;
    private bool _tracking, _wasClicked;
    private string? _tipText;

    public bool Exists => _window != 0 && IsWindow(_window);

    /// <summary>
    /// Makes sure the window exists. True if it is new and has to be drawn. Fails while the quick settings are open and
    /// has to be repeated after a restart of the Explorer, which destroys the window; so call it regularly.
    /// </summary>
    /// <param name="error">Windows error code, 0 if there is none.</param>
    public bool Ensure(out int error)
    {
        error = 0;
        var bar = Taskbar.Handle;
        if (bar == 0) return false;
        if (Exists)
        {
            KeepInFront(bar);
            return false;
        }
        Remove();
        if (!Register(out error)) return false;
        _current = this;
        _window = CreateWindowEx(ExLayered | ExNoActivate, ClassName, null, Child | Visible | ClipSiblings, 0, 0, 1, 1, bar, 0, 0, 0);
        if (_window == 0) error = Marshal.GetLastPInvokeError();
        return _window != 0;
    }

    public void Remove()
    {
        if (_tip != 0) DestroyWindow(_tip);
        if (_window != 0) DestroyWindow(_window);
        _window = _tip = 0;
        _tipText = null;
        _tracking = _wasClicked = false;
    }

    /// <summary>Shows the image at a position inside the taskbar.</summary>
    /// <returns>False if Windows refused.</returns>
    public bool Draw(RenderTargetBitmap image, int x, int y, out int error)
    {
        var drawn = false;
        error = 0;
        var size = image.PixelSize;
        var header = new BitmapHeader { Size = sizeof(BitmapHeader), Width = size.Width, Height = -size.Height, Planes = 1, BitCount = 32 };
        var context = CreateCompatibleDC(0);
        var bitmap = CreateDIBSection(context, header, 0, out var pixels, 0, 0);
        if (bitmap != 0)
        {
            image.CopyPixels(new PixelRect(size), pixels, size.Width * size.Height * 4, size.Width * 4);
            var old = SelectObject(context, bitmap);
            drawn = UpdateLayeredWindow(_window, 0, new Pair(x, y), new Pair(size.Width, size.Height), context, default, 0, 0x01FF0000, PerPixelAlpha);
            if (!drawn) error = Marshal.GetLastPInvokeError();
            SelectObject(context, old);
            DeleteObject(bitmap);
        }
        DeleteDC(context);
        return drawn;
    }

    public void SetTip(string text)
    {
        if (_window == 0 || text == _tipText) return;
        _tipText = text;
        var create = _tip == 0;
        if (create) _tip = CreateWindowEx(ExTopmost, "tooltips_class32", null, Popup | AlwaysTip, 0, 0, 0, 0, 0, 0, 0, 0);
        fixed (char* chars = text) SendTip(create ? AddTool : UpdateTipText, 0, (nint)chars);
    }

    private void SendTip(uint message, nint wide, nint text = 0)
    {
        var tool = new ToolInfo { Size = sizeof(ToolInfo), Flags = IdIsWindow | Track | Absolute, Window = _window, Id = _window, Text = text };
        SendMessage(_tip, message, wide, (nint)(&tool));
    }

    /// <summary>Tooltips do not appear on their own over a child window of the taskbar, so they are switched here.</summary>
    private void HandleMouse(uint message)
    {
        switch (message)
        {
            case MouseMove when !_tracking:
                _tracking = TrackMouseEvent(new MouseTracking
                {
                    Size = sizeof(MouseTracking), Flags = NotifyHover | NotifyLeave, Window = _window, HoverTime = HoverMilliseconds,
                });
                break;
            case MouseHover when !_wasClicked && _tip != 0 && GetWindowRect(_window, out var area):
                var y = area.Top - (area.Bottom - area.Top) / 2;
                if (y < Taskbar.Screen().Top) y = area.Bottom; // taskbar at the top
                SendMessage(_tip, MoveTip, 0, y << 16 | area.Left & 0xFFFF);
                SendTip(ShowTip, 1);
                break;
            case MouseLeave:
                _tracking = _wasClicked = false;
                SendTip(ShowTip, 0);
                break;
            case LeftUp or RightUp:
                _wasClicked = true; // no tooltip below the open flyout
                SendTip(ShowTip, 0);
                Dispatcher.UIThread.Post(clicked);
                break;
        }
    }

    /// <summary>The content of the taskbar is a sibling window, which must not lie above this one.</summary>
    private void KeepInFront(nint bar)
    {
        var content = FindWindowEx(bar, 0, "Windows.UI.Composition.DesktopWindowContentBridge", null);
        if (content == 0) return;
        for (var above = GetWindow(_window, Previous); above != 0; above = GetWindow(above, Previous))
        {
            if (above != content) continue;
            SetWindowPos(_window, 0, 0, 0, 0, 0, NoSize | NoMove | NoActivate);
            return;
        }
    }

    private static bool Register(out int error)
    {
        error = 0;
        if (_registered) return true;
        fixed (char* name = ClassName)
        {
            var definition = new WindowClass
            {
                Size = sizeof(WindowClass), Procedure = &Procedure, Cursor = LoadCursor(0, HandCursor), Name = (nint)name,
            };
            _registered = RegisterClassEx(definition) != 0;
            if (!_registered) error = Marshal.GetLastPInvokeError();
        }
        return _registered;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static nint Procedure(nint window, uint message, nint wide, nint @long)
    {
        if (message == MouseActivate) return 3; // do not activate
        if (_current is { } strip && strip._window == window) strip.HandleMouse(message);
        return DefWindowProc(window, message, wide, @long);
    }

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct Pair(int x, int y)
    {
        public readonly int X = x, Y = y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public int Size, Width, Height;
        public short Planes, BitCount;
        public int Compression, ImageSize, XResolution, YResolution, ColorsUsed, ColorsImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowClass
    {
        public int Size;
        public uint Style;
        public delegate* unmanaged[Stdcall]<nint, uint, nint, nint, nint> Procedure;
        public int ClassExtra, WindowExtra;
        public nint Instance, Icon, Cursor, Background, Menu, Name, SmallIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ToolInfo
    {
        public int Size;
        public uint Flags;
        public nint Window, Id;
        public Taskbar.Rect Area;
        public nint Instance, Text;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseTracking
    {
        public int Size;
        public uint Flags;
        public nint Window;
        public int HoverTime;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TrackMouseEvent(in MouseTracking tracking);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint window, out Taskbar.Rect area);

    [LibraryImport("user32.dll", EntryPoint = "RegisterClassExW", SetLastError = true)]
    private static partial ushort RegisterClassEx(in WindowClass definition);

    [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateWindowEx(uint exStyle, string className, string? name, uint style,
        int x, int y, int width, int height, nint parent, nint menu, nint instance, nint parameter);

    [LibraryImport("user32.dll", EntryPoint = "DefWindowProcW")]
    private static partial nint DefWindowProc(nint window, uint message, nint wide, nint @long);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial nint SendMessage(nint window, uint message, nint wide, nint @long);

    [LibraryImport("user32.dll", EntryPoint = "LoadCursorW")]
    private static partial nint LoadCursor(nint instance, nint name);

    [LibraryImport("user32.dll", EntryPoint = "FindWindowExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint FindWindowEx(nint parent, nint after, string className, string? name);

    [LibraryImport("user32.dll")]
    private static partial nint GetWindow(nint window, uint relation);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DestroyWindow(nint window);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint window, nint after, int x, int y, int width, int height, uint flags);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UpdateLayeredWindow(nint window, nint screen, in Pair position, in Pair size,
        nint source, in Pair sourcePosition, uint key, in int blend, uint flags);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleDC(nint context);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateDIBSection(nint context, in BitmapHeader header, uint usage, out nint pixels, nint section, uint offset);

    [LibraryImport("gdi32.dll")]
    private static partial nint SelectObject(nint context, nint item);

    [LibraryImport("gdi32.dll")]
    private static partial int DeleteObject(nint item);

    [LibraryImport("gdi32.dll")]
    private static partial int DeleteDC(nint context);
}
