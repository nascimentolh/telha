using System.Runtime.InteropServices;
using Telha.App;

namespace Telha.Tiling;

/// Esconde janelas como os desktops virtuais do Windows fazem (COM interno do shell, não documentado):
/// a janela some na hora e o app continua achando que está visível.
static class Cloak
{
    [ComImport, Guid("6D5140C1-7436-11CE-8034-00AA006009FA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IServiceProvider
    {
        [PreserveSig] int QueryService(in Guid service, in Guid iid, [MarshalAs(UnmanagedType.Interface)] out IViews views);
    }

    [ComImport, Guid("1841C6D7-4F9D-42C0-AF41-8747538F10E5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IViews
    {
        void GetViews(); void GetViewsByZOrder(); void GetViewsByAppUserModelId();
        [PreserveSig] int GetViewForHwnd(nint hwnd, [MarshalAs(UnmanagedType.Interface)] out IView view);
    }

    [ComImport, Guid("372E1D3B-38D3-42E4-A15B-8AB2B178F513"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IView
    {
        void Inspectable1(); void Inspectable2(); void Inspectable3();
        void SetFocus(); void SwitchTo(); void TryInvokeBack(); void GetThumbnailWindow(); void GetMonitor(); void GetVisibility();
        [PreserveSig] int SetCloak(int type, int flags);
    }

    static readonly Guid Shell = new("C2F03A33-21F5-47FA-B4BB-156362A2F239");
    static IViews? _views;

    static bool Set(nint h, bool hidden)
    {
        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                if (_views == null)
                {
                    var shell = (IServiceProvider)Activator.CreateInstance(Type.GetTypeFromCLSID(Shell)!)!;
                    Marshal.ThrowExceptionForHR(shell.QueryService(typeof(IViews).GUID, typeof(IViews).GUID, out _views));
                }
                return _views!.GetViewForHwnd(h, out var v) == 0 && v.SetCloak(1, hidden ? 2 : 0) == 0;
            }
            // Explorer reiniciou (ou mudou): reconecta uma vez.
            catch (Exception e) when (e is COMException or InvalidCastException) { _views = null; }
        }
        return false;
    }

    public static bool IsHidden(nint h) => State.Current.Hidden.Contains(h);

    public static void Hide(nint h)
    {
        if (!State.Current.Hidden.Add(h)) return;
        State.Current.Save();   // antes de esconder: se cairmos no meio, dá para recuperar
        if (!Set(h, true)) Native.ShowWindow(h, 0);
    }

    public static void Show(nint h)
    {
        if (!State.Current.Hidden.Remove(h)) return;
        if (Native.IsWindow(h))
        {
            Set(h, false);
            if (!Native.IsWindowVisible(h)) Native.ShowWindow(h, 8);
        }
        State.Current.Save();
    }

    public static void Forget(nint h) { if (State.Current.Hidden.Remove(h)) State.Current.Save(); }
    public static void ShowAll() { foreach (nint h in State.Current.Hidden.ToArray()) Show(h); }
}
