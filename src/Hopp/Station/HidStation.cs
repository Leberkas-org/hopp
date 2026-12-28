using System.ComponentModel;
using System.Runtime.InteropServices;
using Hopp.Headsets;
using Microsoft.Win32.SafeHandles;

namespace Hopp.Station;

internal sealed partial class HidStation(HeadsetProtocol protocol, string path, SafeFileHandle handle) : IStation
{
    private readonly FileStream _stream = new(handle, FileAccess.ReadWrite, 0, true);
    private Task _control = Task.CompletedTask;

    [LibraryImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_SetOutputReport(SafeFileHandle handle, byte[] report, int length);

    public HeadsetProtocol Protocol => protocol;

    public string Path => path;

    public async Task<byte[]> ReadAsync()
    {
        var buffer = new byte[HeadsetProtocol.ReportSize];
        var length = await _stream.ReadAsync(buffer);
        if (length == 0) throw new IOException(Language.Text("Verbindung beendet", "Connection closed"));
        return buffer[..length];
    }

    public async Task WriteAsync(byte[] report) => await _stream.WriteAsync(report);

    public Task WriteControlAsync(byte[] report)
    {
        // The call blocks. A hanging one must not take up another thread with every poll.
        if (!_control.IsCompleted) return Task.FromException(new IOException(Language.Text("Vorheriger Aufruf läuft noch", "The previous call is not complete")));
        return _control = Task.Run(() =>
        {
            if (!HidD_SetOutputReport(handle, report, report.Length)) throw WindowsError.Create(Marshal.GetLastPInvokeError());
        });
    }

    public void Dispose() => _stream.Dispose();
}

/// <summary>Carries the Windows error code in an <see cref="IOException"/>, the way .NET does itself.</summary>
internal static class WindowsError
{
    private const int Win32 = unchecked((int)0x80070000), CodeMask = 0xffff;

    public static IOException Create(int code, string prefix = "") => new(prefix + new Win32Exception(code).Message, Win32 | code);

    /// <summary>The message with the error code, if Windows gave one.</summary>
    public static string Describe(Exception e) =>
        (e.HResult & ~CodeMask) == Win32 ? Language.Text($"{e.Message} (Fehler {e.HResult & CodeMask})", $"{e.Message} (error {e.HResult & CodeMask})") : e.Message;
}

internal sealed partial class HidStationFinder : IStationFinder
{
    private const uint ReadWrite = 0xC0000000, ShareReadWrite = 3, OpenExisting = 3, Overlapped = 0x40000000;
    private const int PresentOnly = 0, BufferSmall = 0x1A, HidpSuccess = 0x00110000;
    private static readonly Guid HidInterface = new("4d1e55b2-f16f-11cf-88cb-001111000030");

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_List_SizeW")]
    private static partial int GetInterfaceListSize(out int length, in Guid interfaceClass, nint deviceId, int flags);

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_Interface_ListW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetInterfaceList(in Guid interfaceClass, nint deviceId, [Out] char[] buffer, int length, int flags);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint mode, uint flags, nint template);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_GetPreparsedData(SafeFileHandle handle, out nint data);

    [LibraryImport("hid.dll")]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_FreePreparsedData(nint data);

    [LibraryImport("hid.dll")]
    private static partial int HidP_GetCaps(nint data, [Out] ushort[] caps);

    public IStation? Open()
    {
        foreach (var path in InterfacePaths())
        {
            var lower = path.ToLowerInvariant();
            foreach (var protocol in HeadsetProtocol.All)
            {
                // Filter roughly by path first, so that other devices are not opened at all.
                if (!lower.Contains("vid_046d&pid_0b1c") && !lower.Contains("vid_1038&pid_12e")) continue;
                if (Capabilities(path) is not { } caps) continue;
                if (caps.Input != HeadsetProtocol.ReportSize || caps.Output != HeadsetProtocol.ReportSize) continue;
                if (!protocol.Matches(lower, caps.UsagePage)) continue;

                var handle = CreateFile(path, ReadWrite, ShareReadWrite, 0, OpenExisting, Overlapped, 0);
                if (!handle.IsInvalid) return new HidStation(protocol, path, handle);
                var error = Marshal.GetLastPInvokeError();
                handle.Dispose();
                throw WindowsError.Create(error, Language.Text($"{protocol.Name} nicht lesbar: ", $"{protocol.Name} not readable: "));
            }
        }
        return null;
    }

    private static string[] InterfacePaths()
    {
        while (true)
        {
            var result = GetInterfaceListSize(out var length, HidInterface, 0, PresentOnly);
            if (result != 0) throw new IOException(Language.Text($"Geräteliste nicht lesbar ({result})", $"Device list not readable ({result})"));
            var buffer = new char[length];
            result = GetInterfaceList(HidInterface, 0, buffer, length, PresentOnly);
            if (result == BufferSmall) continue; // A device was added in the meantime.
            if (result != 0) throw new IOException(Language.Text($"Geräteliste nicht lesbar ({result})", $"Device list not readable ({result})"));
            return new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        }
    }

    private static (ushort UsagePage, ushort Input, ushort Output)? Capabilities(string path)
    {
        using var handle = CreateFile(path, 0, ShareReadWrite, 0, OpenExisting, 0, 0);
        if (handle.IsInvalid || !HidD_GetPreparsedData(handle, out var data)) return null;
        try
        {
            var caps = new ushort[32]; // HIDP_CAPS: usage, usage page, input, output, feature length, ...
            return HidP_GetCaps(data, caps) == HidpSuccess ? (caps[1], caps[2], caps[3]) : null;
        }
        finally
        {
            HidD_FreePreparsedData(data);
        }
    }
}
