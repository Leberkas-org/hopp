using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Hopp.Audio;

internal interface IAudioOutputs
{
    /// <summary>Aktive Ausgabegeräte.</summary>
    IReadOnlyList<OutputChoice> List();

    /// <summary>
    /// Macht das Gerät zum Standard für Ton oder für Anrufe. Windows führt beides getrennt.
    /// Wirft, wenn Windows es nicht übernimmt.
    /// </summary>
    void SetDefault(string id, bool calls);
}

internal sealed partial class WindowsAudioOutputs : IAudioOutputs
{
    private const int Render = 0, Active = 1, InProcess = 1;
    private static readonly int[] SoundRoles = [0, 1], CallRoles = [2]; // Konsole und Multimedia, Kommunikation
    private static readonly StrategyBasedComWrappers Wrappers = new();
    private static readonly PropertyKey FriendlyName = new() { Id = new("a45c254e-df1c-4efd-8020-67d146a850e0"), Pid = 14 };

    [LibraryImport("ole32.dll")]
    private static partial int CoCreateInstance(in Guid clsid, nint outer, int context, in Guid iid, out nint instance);

    [LibraryImport("ole32.dll")]
    private static partial int PropVariantClear(ref PropVariant value);

    public IReadOnlyList<OutputChoice> List()
    {
        var devices = Enumerator().EnumAudioEndpoints(Render, Active);
        var result = new List<OutputChoice>();
        for (var i = 0; i < devices.GetCount(); i++)
        {
            var device = devices.Item(i);
            device.OpenPropertyStore(0).GetValue(FriendlyName, out var name);
            result.Add(new OutputChoice(device.GetId(), Marshal.PtrToStringUni(name.Pointer) ?? ""));
            PropVariantClear(ref name);
        }
        return result;
    }

    public void SetDefault(string id, bool calls)
    {
        var roles = calls ? CallRoles : SoundRoles;
        var policy = Create<IPolicyConfig>("870af99c-171d-4f9e-af0d-e63df40c2bc9", "f8679f50-850a-41cf-9c72-430f290290c8");
        foreach (var role in roles) policy.SetDefaultEndpoint(id, role);

        var enumerator = Enumerator();
        foreach (var role in roles)
        {
            if (enumerator.GetDefaultAudioEndpoint(Render, role, out var device) != 0 || device!.GetId() != id)
                throw new InvalidOperationException(Language.Text("Windows hat das Gerät nicht übernommen", "Windows did not accept the device"));
        }
    }

    private static IMMDeviceEnumerator Enumerator() =>
        Create<IMMDeviceEnumerator>("BCDE0395-E52F-467C-8E3D-C4579291692E", "A95664D2-9614-4F35-A746-DE8DB63617E6");

    private static T Create<T>(string clsid, string iid)
    {
        Marshal.ThrowExceptionForHR(CoCreateInstance(new Guid(clsid), 0, InProcess, new Guid(iid), out var instance));
        try
        {
            return (T)Wrappers.GetOrCreateObjectForComInstance(instance, CreateObjectFlags.None);
        }
        finally
        {
            Marshal.Release(instance);
        }
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct PropertyKey
{
    public Guid Id;
    public int Pid;
}

[StructLayout(LayoutKind.Sequential)]
internal struct PropVariant
{
    public short Type, Reserved1, Reserved2, Reserved3;
    public nint Pointer, Pointer2;
}

// Von den COM-Schnittstellen sind nur die benutzten Methoden vollständig deklariert, die Reihenfolge zählt.

[GeneratedComInterface, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
internal partial interface IPropertyStore
{
    int GetCount();
    PropertyKey GetAt(int index);
    void GetValue(in PropertyKey key, out PropVariant value);
}

[GeneratedComInterface, Guid("D666063F-1587-4E43-81F1-B948E807363F")]
internal partial interface IMMDevice
{
    nint Activate(in Guid iid, int context, nint parameters);
    IPropertyStore OpenPropertyStore(int access);
    [return: MarshalAs(UnmanagedType.LPWStr)]
    string GetId();
}

[GeneratedComInterface, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
internal partial interface IMMDeviceCollection
{
    int GetCount();
    IMMDevice Item(int index);
}

[GeneratedComInterface, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
internal partial interface IMMDeviceEnumerator
{
    IMMDeviceCollection EnumAudioEndpoints(int flow, int stateMask);
    [PreserveSig]
    int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice? device);
}

// Nicht dokumentierte Windows-Schnittstelle; nur SetDefaultEndpoint wird benutzt.
[GeneratedComInterface, Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
internal partial interface IPolicyConfig
{
    void Unused1();
    void Unused2();
    void Unused3();
    void Unused4();
    void Unused5();
    void Unused6();
    void Unused7();
    void Unused8();
    void Unused9();
    void Unused10();
    void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
}
