# Setzt das Windows-Standardausgabegeraet.
#   set-audio.ps1                    aktive Ausgabegeraete anzeigen (* = Standard, K = Kommunikation)
#   set-audio.ps1 -Name "A50 Voice"  Geraet als Standard setzen (Namensteil genuegt)
#   set-audio.ps1 -Id "{0.0.0...}"   Geraet ueber seine genaue ID setzen
param([string]$Name, [string]$Id)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8

Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace A50 {
    [StructLayout(LayoutKind.Sequential)]
    public struct PropertyKey { public Guid fmtid; public int pid; }

    [StructLayout(LayoutKind.Sequential)]
    public struct PropVariant { public short vt; public short r1, r2, r3; public IntPtr p; public IntPtr p2; }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPropertyStore {
        void GetCount(out int count);
        void GetAt(int index, out PropertyKey key);
        void GetValue(ref PropertyKey key, out PropVariant value);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice {
        void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        void OpenPropertyStore(int access, out IPropertyStore store);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection {
        void GetCount(out int count);
        void Item(int index, out IMMDevice device);
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator {
        void EnumAudioEndpoints(int flow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator { }

    // Nicht dokumentierte Windows-Schnittstelle; nur SetDefaultEndpoint wird benutzt.
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig {
        void Unused1(); void Unused2(); void Unused3(); void Unused4(); void Unused5();
        void Unused6(); void Unused7(); void Unused8(); void Unused9(); void Unused10();
        void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    }

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    class PolicyConfigClient { }

    public class Device { public string Id; public string Name; }

    public static class Audio {
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant v);

        public static List<Device> List() {
            var result = new List<Device>();
            IMMDeviceCollection devices;
            ((IMMDeviceEnumerator)new MMDeviceEnumerator()).EnumAudioEndpoints(0, 1, out devices);
            int count; devices.GetCount(out count);
            for (int i = 0; i < count; i++) {
                IMMDevice d; devices.Item(i, out d);
                string id; d.GetId(out id);
                IPropertyStore store; d.OpenPropertyStore(0, out store);
                var key = new PropertyKey { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
                PropVariant v; store.GetValue(ref key, out v);
                result.Add(new Device { Id = id, Name = Marshal.PtrToStringUni(v.p) });
                PropVariantClear(ref v);
            }
            return result;
        }

        public static string Default(int role) {
            IMMDevice d;
            int hr = ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, role, out d);
            if (hr != 0) return "";
            string id; d.GetId(out id);
            return id;
        }

        public static void Set(string id) {
            var policy = (IPolicyConfig)new PolicyConfigClient();
            for (int role = 0; role < 3; role++) policy.SetDefaultEndpoint(id, role);
        }
    }
}
'@

$devices = [A50.Audio]::List()

if (-not $Name -and -not $Id) {
    foreach ($d in $devices) {
        $mark = $(if ($d.Id -eq [A50.Audio]::Default(1)) { '*' } else { ' ' }) +
                $(if ($d.Id -eq [A50.Audio]::Default(2)) { 'K' } else { ' ' })
        "$mark $($d.Name)  $($d.Id)"
    }
    exit 0
}

$found = @($devices | Where-Object { if ($Id) { $_.Id -eq $Id } else { $_.Name -like "*$Name*" } })
if ($found.Count -ne 1) {
    "$($found.Count) passende Ausgabegeraete gefunden, erwartet war genau 1"
    exit 1
}

[A50.Audio]::Set($found[0].Id)
foreach ($role in 0..2) {
    if ([A50.Audio]::Default($role) -ne $found[0].Id) { 'Windows hat das Geraet nicht uebernommen'; exit 1 }
}
$found[0].Name
