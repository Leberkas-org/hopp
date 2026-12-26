# Verbindet den USB-Anschluss der A50-Station neu, fuer Windows wie Abziehen und Einstecken.
# Braucht Administratorrechte. Benutzt wird die Kopie in "C:\Program Files\A50astro",
# die install-reconnect.ps1 dort ablegt; Aenderungen hier wirken erst nach erneuter Installation.
$ErrorActionPreference = 'Stop'
# Nur Module aus dem Windows-Ordner laden, da dieses Skript mit Administratorrechten laeuft.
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

# Hub und Anschluss jedes Mal neu suchen, damit es auch nach Umstecken an einen anderen Port klappt.
$id = (Get-PnpDevice -PresentOnly | Where-Object { $_.InstanceId -like 'USB\VID_046D&PID_0B1C\*' } | Select-Object -First 1).InstanceId
if (-not $id) { exit 2 }
$hub = (Get-PnpDeviceProperty -InstanceId $id -KeyName DEVPKEY_Device_Parent).Data
$port = [uint32](Get-PnpDeviceProperty -InstanceId $id -KeyName DEVPKEY_Device_Address).Data
[UsbHub]::Cycle('\\?\' + $hub.ToLower().Replace('\', '#') + '#{f18a0e88-c30c-11d0-8815-00a0c906bed8}', $port)
