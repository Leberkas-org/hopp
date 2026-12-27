# Reconnects the USB port of the A50 station; to Windows this is like unplugging and plugging in.
# Needs administrator rights. The copy in "C:\Program Files\A50astro" is the one used,
# put there by install-reconnect.ps1; changes here only take effect after installing again.
$ErrorActionPreference = 'Stop'
# Load modules from the Windows folder only, because this script runs with administrator rights.
$env:PSModulePath = "$env:SystemRoot\System32\WindowsPowerShell\v1.0\Modules"

Add-Type -TypeDefinition @'
using System; using System.ComponentModel; using System.Runtime.InteropServices; using Microsoft.Win32.SafeHandles;
public static class UsbHub {
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string n, uint a, uint s, IntPtr p, uint d, uint f, IntPtr t);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool DeviceIoControl(SafeFileHandle h, uint code, uint[] i, int il, uint[] o, int ol, out int r, IntPtr ov);
    // 0x220444 = IOCTL_USB_HUB_CYCLE_PORT
    public static void Cycle(string hub, uint port) {
        using (var h = CreateFile(hub, 0x40000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) {
            if (h.IsInvalid) throw new Win32Exception();
            var b = new uint[] { port, 0 }; int r;
            if (!DeviceIoControl(h, 0x220444, b, 8, b, 8, out r, IntPtr.Zero)) throw new Win32Exception();
        }
    }
}
'@

# Look up hub and port every time, so that it also works after moving to another port.
$id = (Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -like 'USB\VID_046D&PID_0B1C\*' } | Select-Object -First 1).InstanceId
if (-not $id) { exit 2 }
$hub = (Get-PnpDeviceProperty -InstanceId $id -KeyName DEVPKEY_Device_Parent).Data
$port = [uint32](Get-PnpDeviceProperty -InstanceId $id -KeyName DEVPKEY_Device_Address).Data
[UsbHub]::Cycle('\\?\' + $hub.ToLower().Replace('\', '#') + '#{f18a0e88-c30c-11d0-8815-00a0c906bed8}', $port)
