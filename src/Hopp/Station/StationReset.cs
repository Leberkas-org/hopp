using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace Hopp.Station;

internal interface IStationReset
{
    /// <summary>Did the user allow the reset?</summary>
    bool IsOn { get; }

    /// <summary>Starts the reset. The station then disappears for some seconds.</summary>
    Task RunAsync();
}

/// <summary>
/// Resets the USB port of a silent A50 station. Windows only permits this with admin rights, so the user gives them
/// one time: Hopp then puts a copy of itself and a scheduled task in place. Hopp itself always runs without admin rights.
/// The copy is in "C:\Program Files", because other programs could change it in the folder of the user and get admin rights.
/// </summary>
internal sealed class StationReset(Log log) : IStationReset
{
    /// <summary>Arguments of the calls with admin rights. Older copies stay in use after an update, so Reset must not change.</summary>
    public const string Install = "--install-station-reset", Remove = "--remove-station-reset", Reset = "--reset-station";

    private const string Name = "Hopp station reset";
    private const int PrivilegeNotHeld = 1314;

    private bool _changing;

    private static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Name);
    private static string Copy => Path.Combine(Folder, "Hopp.exe");

    public bool IsOn => File.Exists(Copy);

    /// <summary>Without an A50 station there is nothing to choose.</summary>
    public bool IsOffered => IsOn || UsbPort.IsStationPresent();

    public async Task RunAsync()
    {
        var code = await ScheduleAsync("/run", "/tn", Name);
        if (code != 0) throw new IOException(Language.Text($"Aufgabe nicht gestartet ({code})", $"Task not started ({code})"));
    }

    /// <summary>Windows asks the user for admin rights. If the user refuses, nothing changes.</summary>
    public async Task SetAsync(bool on)
    {
        if (_changing) return;
        _changing = true;
        try
        {
            using var user = WindowsIdentity.GetCurrent();
            using var process = Process.Start(new ProcessStartInfo(Environment.ProcessPath!)
            {
                ArgumentList = { on ? Install : Remove, user.User!.Value },
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden,
            })!;
            await process.WaitForExitAsync();
            if (process.ExitCode != 0) throw new Win32Exception(process.ExitCode);
            log.Write(on
                ? Language.Text("Neuverbinden der A50-Station eingerichtet", "Reset of the A50 station installed")
                : Language.Text("Neuverbinden der A50-Station entfernt", "Reset of the A50 station removed"));
        }
        catch (Win32Exception e)
        {
            log.Write(Language.Text($"Neuverbinden der A50-Station nicht geändert: {e.Message}", $"Reset of the A50 station not changed: {e.Message}"));
        }
        finally
        {
            _changing = false;
        }
    }

    /// <summary>The part with admin rights. Returns the exit code, which is a Windows error code.</summary>
    public static int RunElevated(string command, string user)
    {
        try
        {
            if (command == Install) InstallCopy(user);
            else RemoveCopy();
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return e.HResult & 0xffff;
        }
    }

    /// <summary>Called by the scheduled task. The log is next to the copy.</summary>
    public static int RunReset()
    {
        var log = new Log(Path.Combine(AppContext.BaseDirectory, "reset.log"));
        try
        {
            var port = UsbPort.Reset();
            log.Write(Language.Text($"USB-Anschluss {port} neu verbunden", $"USB port {port} reset"));
            return 0;
        }
        catch (IOException e)
        {
            log.Write(Language.Text($"USB-Anschluss nicht neu verbunden: {WindowsError.Describe(e)}", $"USB port not reset: {WindowsError.Describe(e)}"));
            return 1;
        }
    }

    private static void InstallCopy(string user)
    {
        // A different administrator gave the password. The task would run without admin rights for this user.
        using var current = WindowsIdentity.GetCurrent();
        if (current.User?.Value != user) throw WindowsError.Create(PrivilegeNotHeld);

        Directory.CreateDirectory(Folder);
        var file = Path.Combine(Folder, "task.xml");
        File.WriteAllText(file, TaskXml(user, Copy), Encoding.Unicode);
        var code = ScheduleAsync("/create", "/f", "/tn", Name, "/xml", file).GetAwaiter().GetResult();
        File.Delete(file);
        if (code != 0) throw new IOException(Language.Text("Aufgabe nicht angelegt", "Task not created"));
        File.Copy(Environment.ProcessPath!, Copy, true); // last, because the copy shows that the reset is on
    }

    private static void RemoveCopy()
    {
        if (!Directory.Exists(Folder)) return;
        File.Delete(Copy);
        ScheduleAsync("/delete", "/f", "/tn", Name).GetAwaiter().GetResult();
        Directory.Delete(Folder, true);
    }

    /// <summary>A task without a trigger: only Hopp starts it.</summary>
    internal static string TaskXml(string user, string exe) => $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <RegistrationInfo>
            <Description>Resets the USB port of the A50 station when it does not answer.</Description>
          </RegistrationInfo>
          <Principals>
            <Principal id="Author">
              <UserId>{user}</UserId>
              <LogonType>InteractiveToken</LogonType>
              <RunLevel>HighestAvailable</RunLevel>
            </Principal>
          </Principals>
          <Settings>
            <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
            <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
            <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
            <ExecutionTimeLimit>PT1M</ExecutionTimeLimit>
          </Settings>
          <Actions Context="Author">
            <Exec>
              <Command>{System.Security.SecurityElement.Escape(exe)}</Command>
              <Arguments>{Reset}</Arguments>
            </Exec>
          </Actions>
        </Task>
        """;

    private static async Task<int> ScheduleAsync(params string[] arguments)
    {
        using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments)
        {
            CreateNoWindow = true,
        })!;
        await process.WaitForExitAsync().ConfigureAwait(false);
        return process.ExitCode;
    }
}

/// <summary>The USB port of the A50 station. Hub and port are found again each time, because the user can use a different port.</summary>
internal static partial class UsbPort
{
    private const string StationId = @"USB\VID_046D&PID_0B1C", HubInterface = "{f18a0e88-c30c-11d0-8815-00a0c906bed8}";
    private const int PresentDevices = 0x101; // CM_GETIDLIST_FILTER_PRESENT | CM_GETIDLIST_FILTER_ENUMERATOR
    private const int AddressProperty = 0x1D; // CM_DRP_ADDRESS, the number of the port
    private const uint Write = 0x40000000, ShareReadWrite = 3, OpenExisting = 3, CyclePort = 0x220444; // IOCTL_USB_HUB_CYCLE_PORT

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_ID_List_SizeW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetIdListSize(out int length, string filter, int flags);

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_ID_ListW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetIdList(string filter, [Out] char[] buffer, int length, int flags);

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Locate_DevNodeW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int LocateDevice(out uint device, string id, int flags);

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Get_DevNode_Registry_PropertyW")]
    private static partial int GetProperty(uint device, int property, out uint type, out uint value, ref int size, int flags);

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Get_Parent")]
    private static partial int GetParent(out uint parent, uint device, int flags);

    [LibraryImport("cfgmgr32.dll", EntryPoint = "CM_Get_Device_IDW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetId(uint device, [Out] char[] buffer, int length, int flags);

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint mode, uint flags, nint template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle handle, uint code, uint[] input, int inputSize, [Out] uint[] output, int outputSize, out int returned, nint overlapped);

    public static bool IsStationPresent() => Find() is not null;

    /// <summary>For Windows, this is the same as a replug. Needs admin rights. Returns the number of the port.</summary>
    public static uint Reset()
    {
        var id = Find() ?? throw new IOException(Language.Text("Ladestation nicht gefunden", "Station not found"));
        var size = sizeof(uint);
        Check(LocateDevice(out var device, id, 0));
        Check(GetProperty(device, AddressProperty, out _, out var port, ref size, 0));
        Check(GetParent(out var hub, device, 0));
        var name = new char[201]; // MAX_DEVICE_ID_LEN and the end
        Check(GetId(hub, name, name.Length, 0));

        var path = $@"\\?\{Text(name).Replace('\\', '#')}#{HubInterface}";
        using var handle = CreateFile(path, Write, ShareReadWrite, 0, OpenExisting, 0, 0);
        if (handle.IsInvalid) throw WindowsError.Create(Marshal.GetLastPInvokeError());
        uint[] data = [port, 0];
        if (!DeviceIoControl(handle, CyclePort, data, 8, data, 8, out _, 0)) throw WindowsError.Create(Marshal.GetLastPInvokeError());
        return port;
    }

    private static string? Find()
    {
        if (GetIdListSize(out var length, StationId, PresentDevices) != 0) return null;
        var buffer = new char[length];
        if (GetIdList(StationId, buffer, length, PresentDevices) != 0) return null;
        return Text(buffer) is { Length: > 0 } id ? id : null;
    }

    private static string Text(char[] buffer) => new string(buffer).Split('\0')[0];

    private static void Check(int result)
    {
        if (result != 0) throw new IOException(Language.Text($"Geräteverwaltung meldet Fehler {result}", $"Configuration Manager reports error {result}"));
    }
}
