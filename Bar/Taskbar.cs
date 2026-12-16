using System.Runtime.InteropServices;
using Telha.App;
using static Telha.App.Native;

namespace Telha.Bar;

/// Some com a barra do Windows e devolve depois.
static class Taskbar
{
    static bool _hidden;
    static nint _real;

    /// A barra do Explorer. Procura pelo filho que só ela tem, porque a TrayHost usa a mesma classe.
    public static nint Real
    {
        get
        {
            if (IsWindow(_real)) return _real;
            _real = 0;
            EnumWindows((h, _) =>
            {
                if (Class(h) != "Shell_TrayWnd" || FindWindowExW(h, 0, "TrayNotifyWnd", null) == 0) return true;
                _real = h;
                return false;
            }, 0);
            return _real;
        }
    }

    static nint Send(uint msg, int state = 0)
    {
        var d = new APPBARDATA { Size = Marshal.SizeOf<APPBARDATA>(), H = Real, LParam = state };
        return SHAppBarMessage(msg, ref d);
    }

    public static void Hide()
    {
        if (State.Current.TaskbarState == null)
        {
            State.Current.TaskbarState = (int)Send(4);
            State.Current.Save();
        }
        Send(10, 1);   // auto-ocultar: libera o espaço que ela reserva
        ShowWindow(Real, 0);
        _hidden = true;
    }

    public static void Toggle()
    {
        if (!_hidden) { Hide(); return; }
        _hidden = false;
        Send(10, State.Current.TaskbarState ?? 0);
        ShowWindow(Real, 8);
    }

    /// O Explorer às vezes traz a barra de volta sozinho (notificação, reinício dele).
    public static void KeepHidden() { if (_hidden && IsWindowVisible(Real)) Hide(); }

    public static void Restore()
    {
        _hidden = false;
        if (State.Current.TaskbarState is not { } original) return;
        ShowWindow(Real, 8);
        Send(10, original);
        State.Current.TaskbarState = null;
        State.Current.Save();
    }
}
