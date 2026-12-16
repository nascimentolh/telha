using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Telha.App;
using static Telha.App.Native;

namespace Telha.Bar;

sealed class TrayIcon
{
    public uint Owner, Id, Callback, Version;
    public Guid Guid;
    public string Tip = "";
    public ImageSource? Image;
    public bool Hidden;
}

/// Bandeja própria. Os apps mandam seus ícones para a primeira janela de classe "Shell_TrayWnd" que
/// encontram; ficamos na frente da do Explorer, anotamos e repassamos tudo para ela.
sealed class TrayHost
{
    const uint CopyData = 0x4A;
    const int Signature = 0x34753423;

    readonly nint _hwnd;
    readonly WndProc _proc;   // mantém o delegate vivo
    readonly List<TrayIcon> _icons = [];
    delegate nint WndProc(nint h, uint m, nint w, nint l);

    public event Action? Changed;
    public IEnumerable<TrayIcon> Icons
    {
        get
        {
            _icons.RemoveAll(i => !IsWindow((nint)i.Owner));   // app morreu sem se despedir
            return _icons.Where(i => !i.Hidden && i.Image != null);
        }
    }

    public TrayHost()
    {
        _proc = OnMessage;
        var c = new WNDCLASS { Name = "Shell_TrayWnd", Proc = Marshal.GetFunctionPointerForDelegate(_proc) };
        RegisterClassW(ref c);
        _hwnd = CreateWindowExW(0x08000088, "Shell_TrayWnd", "", 0x80000000, 0, 0, 0, 0, 0, 0, 0, 0);
        KeepFirst();
        // Pede que todos os apps reapresentem seus ícones.
        PostMessageW(0xFFFF, RegisterWindowMessageW("TaskbarCreated"), 0, 0);
    }

    /// FindWindow segue a ordem das janelas: precisamos estar acima da do Explorer.
    public void KeepFirst() => SetWindowPos(_hwnd, -1, 0, 0, 0, 0, NoMove | NoSize | NoActivate);

    public void Dispose() => DestroyWindow(_hwnd);

    nint OnMessage(nint h, uint m, nint w, nint l)
    {
        if (m is not (CopyData or >= 0x400 and < 0x8000)) return DefWindowProcW(h, m, w, l);
        if (m == CopyData)
        {
            try { Read(Marshal.PtrToStructure<COPYDATA>(l)); }
            catch (Exception e) { State.Log(e); }   // um ícone ruim não pode derrubar a bandeja dos outros
        }
        return Taskbar.Real == 0 ? 1 : SendMessageW(Taskbar.Real, m, w, l);
    }

    // Formato em fio (sempre de 32 bits): assinatura, comando e NOTIFYICONDATAW.
    void Read(COPYDATA d)
    {
        if (d.Kind != 1 || d.Size < 32 || Marshal.ReadInt32(d.Data) != Signature) return;
        uint U(int at) => at + 4 <= d.Size ? (uint)Marshal.ReadInt32(d.Data, at) : 0;
        string Text(int at, int chars)
        {
            if (at + chars * 2 > d.Size) return "";
            var s = Marshal.PtrToStringUni(d.Data + at, chars);
            int end = s.IndexOf('\0');
            return end < 0 ? s : s[..end];
        }
        uint command = U(4), owner = U(12), id = U(16), flags = U(20);
        Guid guid = default;
        if ((flags & 0x20) != 0 && d.Size >= 960) guid = Marshal.PtrToStructure<Guid>(d.Data + 944);

        var icon = _icons.Find(i => guid != default ? i.Guid == guid : i.Owner == owner && i.Id == id);
        if (command == 2) { if (icon != null) { _icons.Remove(icon); Changed?.Invoke(); } return; }
        if (command > 4 || command == 3) return;
        if (icon == null)
        {
            if (command == 4) return;
            _icons.Add(icon = new() { Owner = owner, Id = id, Guid = guid });
        }
        if (command == 4) { icon.Version = U(808); return; }
        icon.Owner = owner;
        if ((flags & 1) != 0) icon.Callback = U(24);
        if ((flags & 2) != 0) icon.Image = ToImage((nint)U(28)) ?? icon.Image;
        if ((flags & 4) != 0) icon.Tip = Text(32, 128);
        if ((flags & 8) != 0 && (U(292) & 1) != 0) icon.Hidden = (U(288) & 1) != 0;
        Changed?.Invoke();
    }

    public static ImageSource? ToImage(nint icon)
    {
        if (icon == 0) return null;
        try
        {
            var s = Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            s.Freeze();
            return s;
        }
        catch (Exception e) when (e is COMException or ArgumentException) { return null; }   // ícone já destruído pelo dono
    }

    public static void Click(TrayIcon i, bool right)
    {
        GetCursorPos(out var p);
        GetWindowThreadProcessId((nint)i.Owner, out uint pid);
        SendInput(1, [new()], 40);
        AllowSetForegroundWindow(pid);
        void Send(int message)
        {
            if (i.Version >= 4) PostMessageW((nint)i.Owner, i.Callback, (p.Y << 16) | (p.X & 0xFFFF), (nint)((i.Id << 16) | (uint)message));
            else PostMessageW((nint)i.Owner, i.Callback, (nint)i.Id, message);
        }
        Send(right ? 0x204 : 0x201);
        Send(right ? 0x205 : 0x202);
        if (right && i.Version >= 3) Send(0x7B);
        if (!right && i.Version >= 3) Send(0x400);
    }
}
