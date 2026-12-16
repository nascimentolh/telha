using System.Runtime.InteropServices;
using System.Text;

namespace Telha.App;

/// Win32 cru. Única porta de saída para o Windows.
static partial class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct MSG { public nint H; public uint M; public nint W, L; public uint T; public POINT P; }
    [StructLayout(LayoutKind.Sequential)] public struct KBD { public int Vk, Scan, Flags, Time; public nint Extra; }
    [StructLayout(LayoutKind.Sequential)] public struct APPBARDATA { public int Size; public nint H; public uint Msg, Edge; public RECT Rc; public nint LParam; }
    // INPUT x64: 40 bytes; a união começa no offset 8.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    public struct INPUT
    {
        [FieldOffset(0)] public int Type;
        [FieldOffset(8)] public ushort Vk;
        [FieldOffset(12)] public uint KeyFlags;
    }

    [StructLayout(LayoutKind.Sequential)] public struct MOUSE { public POINT P; public int Data, Flags, Time; public nint Extra; }
    [StructLayout(LayoutKind.Sequential)] public struct COPYDATA { public nint Kind; public int Size; public nint Data; }
    [StructLayout(LayoutKind.Sequential)] public struct MEMORY { public int Size, Load; public ulong Total, Free, A, B, C, D, E; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WNDCLASS
    {
        public uint Style; public nint Proc; public int ClsExtra, WndExtra; public nint Instance, Icon, Cursor, Brush;
        public string? Menu; public string Name;
    }
    [StructLayout(LayoutKind.Sequential)] public struct PLACEMENT { public int Size, Flags, Cmd; public POINT Min, Max; public RECT Normal; }

    // Pack 1: no cabeçalho do DWM esta estrutura não tem preenchimento.
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct THUMBNAIL { public int Flags; public RECT Dest, Source; public byte Opacity; public int Visible, ClientOnly; }

    public delegate bool EnumProc(nint h, nint l);
    public delegate void WinEventProc(nint hook, uint ev, nint h, int obj, int child, uint thread, uint time);
    public delegate nint HookProc(int code, nint w, nint l);

    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc p, nint l);
    [DllImport("user32.dll")] public static extern nint SetWinEventHook(uint min, uint max, nint mod, WinEventProc p, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern nint SetWindowsHookExW(int id, HookProc p, nint mod, uint tid);
    [DllImport("user32.dll")] public static extern nint CallNextHookEx(nint h, int code, nint w, nint l);
    [DllImport("user32.dll")] public static extern int GetMessageW(out MSG m, nint h, uint a, uint b);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] i, int size);
    [DllImport("user32.dll")] public static extern bool IsWindow(nint h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] public static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] public static extern bool IsZoomed(nint h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(nint h, int cmd);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int hh, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(nint h, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetWindowPlacement(nint h, ref PLACEMENT p);
    [DllImport("user32.dll")] public static extern bool SetWindowPlacement(nint h, ref PLACEMENT p);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] public static extern nint GetShellWindow();
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(nint h);
    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] public static extern nint GetWindow(nint h, uint cmd);
    [DllImport("user32.dll")] public static extern nint GetAncestor(nint h, uint flags);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll")] public static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport("user32.dll")] public static extern nint SetWindowLongPtrW(nint h, int i, nint v);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(nint h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern nint FindWindowW(string? cls, string? title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern nint FindWindowExW(nint parent, nint after, string? cls, string? title);
    [DllImport("user32.dll")] public static extern bool PostMessageW(nint h, uint m, nint w, nint l);
    [DllImport("user32.dll")] public static extern nint MonitorFromWindow(nint h, uint flags);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] public static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] public static extern bool LockWorkStation();
    [DllImport("user32.dll")] public static extern bool SystemParametersInfoW(uint a, uint p, out RECT r, uint f);
    [DllImport("user32.dll")] public static extern nint WindowFromPoint(POINT p);
    [DllImport("user32.dll")] public static extern int SetWindowRgn(nint h, nint rgn, bool redraw);
    [DllImport("gdi32.dll")] public static extern nint CreateRectRgn(int l, int t, int r, int b);
    [DllImport("gdi32.dll")] public static extern int CombineRgn(nint dst, nint a, nint b, int mode);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(nint o);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(nint h, uint key, byte alpha, uint flags);
    [DllImport("user32.dll")] public static extern nint SendMessageW(nint h, uint m, nint w, nint l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern nint SendMessageTimeoutW(nint h, uint m, nint w, string? l, uint f, uint ms, out nint r);
    [DllImport("user32.dll")] public static extern nint GetClassLongPtrW(nint h, int i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessageW(string s);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern ushort RegisterClassW(ref WNDCLASS c);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern nint CreateWindowExW(uint ex, string cls, string name, uint style, int x, int y, int w, int h, nint parent, nint menu, nint inst, nint p);
    [DllImport("user32.dll")] public static extern nint DefWindowProcW(nint h, uint m, nint w, nint l);
    [DllImport("user32.dll")] public static extern bool DestroyWindow(nint h);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMORY m);
    [DllImport("shell32.dll")] public static extern nint SHAppBarMessage(uint msg, ref APPBARDATA d);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(nint h, int a, ref int v, int size);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(nint h, int a, out RECT v, int size);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(nint h, int a, out int v, int size);
    [DllImport("dwmapi.dll")] public static extern int DwmRegisterThumbnail(nint dest, nint source, out nint t);
    [DllImport("dwmapi.dll")] public static extern int DwmUnregisterThumbnail(nint t);
    [DllImport("dwmapi.dll")] public static extern int DwmQueryThumbnailSourceSize(nint t, out POINT size);
    [DllImport("dwmapi.dll")] public static extern int DwmUpdateThumbnailProperties(nint t, ref THUMBNAIL p);
    [DllImport("kernel32.dll")] public static extern nint OpenProcess(int access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(nint h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageNameW(nint p, int flags, StringBuilder s, ref int size);
    [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(nint h);
    [DllImport("user32.dll")] public static extern bool PostThreadMessageW(uint tid, uint m, nint w, nint l);
    [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);

    public const uint NoSize = 1, NoMove = 2, NoZOrder = 4, NoActivate = 0x10, Async = 0x4000;

    public static string Title(nint h) { var s = new StringBuilder(256); GetWindowTextW(h, s, 256); return s.ToString(); }
    public static string Class(nint h) { var s = new StringBuilder(128); GetClassNameW(h, s, 128); return s.ToString(); }

    public static bool IsCloaked(nint h) => DwmGetWindowAttribute(h, 14, out int c, 4) == 0 && c != 0;

    public static Tiling.Area Frame(nint h)
    {
        if (DwmGetWindowAttribute(h, 9, out RECT r, 16) != 0) GetWindowRect(h, out r);
        return new(r.L, r.T, r.R - r.L, r.B - r.T);
    }

    /// Área livre do monitor principal: já desconta a barra do Windows, esteja ela onde estiver.
    public static Tiling.Area WorkArea()
    {
        SystemParametersInfoW(0x30, 0, out var r, 0);
        return new(r.L, r.T, r.R - r.L, r.B - r.T);
    }

    public static void Tap(int vk) => SendInput(2,
        [new() { Type = 1, Vk = (ushort)vk }, new() { Type = 1, Vk = (ushort)vk, KeyFlags = 2 }], 40);

    /// O Windows só deixa trocar o foco quem recebeu o último input; um input de mouse vazio resolve.
    public static void Activate(nint h)
    {
        SendInput(1, [new()], 40);
        if (SetForegroundWindow(h) && GetForegroundWindow() == h) return;
        // Busca e Menu Iniciar seguram o foco: entra na fila de input deles por um instante e tenta de novo.
        uint front = GetWindowThreadProcessId(GetForegroundWindow(), out _), me = GetCurrentThreadId();
        bool attached = front != 0 && front != me && AttachThreadInput(me, front, true);
        Tap(0xE8);
        BringWindowToTop(h);
        SetForegroundWindow(h);
        if (attached) AttachThreadInput(me, front, false);
    }

    /// Tira a janela do Alt+Tab e impede que ela roube o foco ao ser clicada.
    public static void MakePassive(nint h) => SetWindowLongPtrW(h, -20, GetWindowLongPtrW(h, -20) | 0x08000080);
}
