using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Telha.Sound;

enum Flow { Output, Input }

/// Volume, dispositivos padrão e volume por app (Core Audio).
static class CoreAudio
{
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerator
    {
        void EnumAudioEndpoints();
        [PreserveSig] int GetDefaultAudioEndpoint(Flow flow, int role, out IDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice
    {
        [PreserveSig] int Activate(in Guid iid, int ctx, nint p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        void OpenPropertyStore();
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        void RegisterControlChangeNotify(); void UnregisterControlChangeNotify(); void GetChannelCount(); void SetMasterVolumeLevel();
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, nint context);
        void GetMasterVolumeLevel();
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        void SetChannelVolumeLevel(); void SetChannelVolumeLevelScalar(); void GetChannelVolumeLevel(); void GetChannelVolumeLevelScalar();
        [PreserveSig] int SetMute(int muted, nint context);
        [PreserveSig] int GetMute(out int muted);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessionManager
    {
        void GetAudioSessionControl(); void GetSimpleAudioVolume();
        [PreserveSig] int GetSessionEnumerator(out ISessions sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISessions
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISession
    {
        void GetState(); void GetDisplayName(); void SetDisplayName(); void GetIconPath(); void SetIconPath();
        void GetGroupingParam(); void SetGroupingParam(); void Register(); void Unregister();
        void GetSessionIdentifier(); void GetSessionInstanceIdentifier();
        [PreserveSig] int GetProcessId(out int pid);
        [PreserveSig] int IsSystemSoundsSession();
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleVolume
    {
        [PreserveSig] int SetMasterVolume(float level, nint context);
        [PreserveSig] int GetMasterVolume(out float level);
    }

    // Não documentada, mas é o que todo trocador de saída de som usa desde o Windows 7.
    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicy
    {
        void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
    }

    static T Create<T>(string clsid) => (T)Activator.CreateInstance(Type.GetTypeFromCLSID(new(clsid))!)!;

    static readonly IEnumerator Devices = Create<IEnumerator>("BCDE0395-E52F-467C-8E3D-C4579291692E");

    static T? Default<T>(Flow flow) where T : class =>
        Devices.GetDefaultAudioEndpoint(flow, 1, out var d) == 0 && d.Activate(typeof(T).GUID, 23, 0, out var o) == 0 ? (T)o : null;

    /// null se não há dispositivo (nenhum microfone, por exemplo).
    public static (int Level, bool Muted)? Read(Flow flow = Flow.Output)
    {
        if (Default<IVolume>(flow) is not { } v) return null;
        v.GetMasterVolumeLevelScalar(out float level);
        v.GetMute(out int muted);
        return ((int)Math.Round(level * 100), muted != 0);
    }

    public static void SetLevel(Flow flow, int level) => Default<IVolume>(flow)?.SetMasterVolumeLevelScalar(level / 100f, 0);

    public static void ToggleMute(Flow flow) { if (Read(flow) is { } now) Default<IVolume>(flow)?.SetMute(now.Muted ? 0 : 1, 0); }

    public static string? DefaultId(Flow flow) =>
        Devices.GetDefaultAudioEndpoint(flow, 1, out var d) == 0 && d.GetId(out var id) == 0 ? id : null;

    public static void SetDefault(string id)
    {
        var policy = Create<IPolicy>("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");
        for (int role = 0; role < 3; role++) Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(id, role));   // sistema, mídia e chamadas
    }

    /// Apps com som aberto. Um app com várias sessões (navegador) vira uma linha só.
    public static IReadOnlyList<(string Name, int Level, Action<int> Set)> Apps()
    {
        var found = new List<(string Name, ISimpleVolume Volume)>();
        if (Default<ISessionManager>(Flow.Output) is { } m && m.GetSessionEnumerator(out var sessions) == 0 && sessions.GetCount(out int count) == 0)
            for (int i = 0; i < count; i++)
            {
                if (sessions.GetSession(i, out var o) != 0 || o is not ISession s) continue;
                if (s.IsSystemSoundsSession() == 0) { found.Add((Languages.Text.T("System sounds"), (ISimpleVolume)o)); continue; }
                s.GetProcessId(out int pid);
                try { found.Add((Name(pid), (ISimpleVolume)o)); }
                catch (ArgumentException) { }   // o app já fechou
            }
        return found.GroupBy(f => f.Name).Select(g =>
        {
            g.First().Volume.GetMasterVolume(out float level);
            return (g.Key, (int)Math.Round(level * 100), (Action<int>)(v => { foreach (var f in g) f.Volume.SetMasterVolume(v / 100f, 0); }));
        }).ToList();
    }

    static string Name(int pid)
    {
        using var p = Process.GetProcessById(pid);
        try { if (p.MainModule?.FileVersionInfo.FileDescription is { Length: > 0 } d) return d; }
        catch (System.ComponentModel.Win32Exception) { }   // app de administrador não deixa ler
        return p.ProcessName;
    }
}
