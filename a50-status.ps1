# Liest Akku- und Dock-Status direkt von der A50-Ladestation (Gen 5, USB 046d:0b1c), ohne G HUB.
# Gesendet wird nur die Leseabfrage "Akku" (Befehl 0x06), es werden keine Einstellungen geaendert.
# Protokoll nach HeadsetControl: https://github.com/Sapd/HeadsetControl (logitech_astro_a50.hpp)
#
# Ausgabe, eine Zeile je Meldung:
#   OK <Akku %> <1 = in der Station, 0 = draussen> <Rohdaten>
#   KEINE_ANTWORT      Station vorhanden, antwortet aber nicht
#   KEIN_GERAET        Station nicht gefunden oder nicht lesbar
param(
    [int]$Seconds = 0,  # 0 = dauerhaft
    [int]$ParentId = 0  # endet zusammen mit diesem Prozess
)

$ErrorActionPreference = 'Stop'

Add-Type -TypeDefinition @'
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

public static class A50Hid {
    const int Size = 64, PollMs = 2000, SilentMs = 7000;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint mode, uint flags, IntPtr template);

    public static Process Parent;
    public static bool Done(DateTime end) { return DateTime.UtcNow >= end || (Parent != null && Parent.HasExited); }

    static void Emit(string line) { Console.Out.WriteLine(line); Console.Out.Flush(); }

    // Laeuft bis zum Zeitlimit oder bis die Verbindung abbricht (dann Ausnahme).
    public static void Run(string path, DateTime end) {
        var handle = CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
        if (handle.IsInvalid) throw new IOException("Fehler " + Marshal.GetLastWin32Error());

        using (var stream = new FileStream(handle, FileAccess.ReadWrite, 1, true)) {
            var request = new byte[Size];
            request[0] = 0x02; request[1] = 0x0c; request[2] = 0x03; request[4] = 0x06; request[5] = 0x0c;

            var buffer = new byte[Size];
            var read = stream.ReadAsync(buffer, 0, Size);
            var nextPoll = DateTime.UtcNow;
            var lastReply = DateTime.UtcNow;

            while (!Done(end)) {
                if (DateTime.UtcNow >= nextPoll) {
                    if (!stream.WriteAsync(request, 0, Size).Wait(1000)) throw new IOException("Schreiben blockiert");
                    nextPoll = DateTime.UtcNow.AddMilliseconds(PollMs);
                }
                if (read.Wait(200)) {
                    // Die Station schickt auch andere Meldungen (Lautstaerke usw.), nur Akku zaehlt.
                    if (read.Result >= 9 && buffer[0] == 0x02 && buffer[1] == 0x0c && buffer[4] == 0x06 && buffer[2] >= 6) {
                        lastReply = DateTime.UtcNow;
                        Emit("OK " + buffer[6] + " " + (buffer[8] != 0 ? 1 : 0) + " " + BitConverter.ToString(buffer, 0, 12));
                    }
                    buffer = new byte[Size];
                    read = stream.ReadAsync(buffer, 0, Size);
                }
                if ((DateTime.UtcNow - lastReply).TotalMilliseconds > SilentMs) {
                    Emit("KEINE_ANTWORT");
                    lastReply = DateTime.UtcNow;
                }
            }
        }
    }
}
'@

$end = if ($Seconds -gt 0) { [DateTime]::UtcNow.AddSeconds($Seconds) } else { [DateTime]::MaxValue }
if ($ParentId) { [A50Hid]::Parent = Get-Process -Id $ParentId }
while (-not [A50Hid]::Done($end)) {
    try {
        $id = (Get-PnpDevice -PresentOnly -Class HIDClass |
            Where-Object { $_.InstanceId -like 'HID\VID_046D&PID_0B1C&MI_08*' } | Select-Object -First 1).InstanceId
        if (-not $id) { throw 'nicht gefunden' }
        [A50Hid]::Run('\\?\' + $id.ToLower().Replace('\', '#') + '#{4d1e55b2-f16f-11cf-88cb-001111000030}', $end)
    } catch {
        [Console]::Out.WriteLine('KEIN_GERAET')
        [Console]::Out.Flush()
        Start-Sleep 3
    }
}
