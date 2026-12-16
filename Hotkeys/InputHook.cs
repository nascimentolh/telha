using System.Runtime.InteropServices;
using System.Windows.Input;
using Telha.App;
using static Telha.App.Native;

namespace Telha.Hotkeys;

[Flags] enum Mods { None = 0, Super = 1, Shift = 2, Ctrl = 4, Alt = 8 }

sealed record Binding(string Keys, string Description, Action Run, string Arg = "")
{
    public string Label => Languages.Text.T(Description, Languages.Text.T(Arg));

    public (Mods, int) Parse()
    {
        var parts = Keys.Split('+');
        var mods = parts[..^1].Aggregate(Mods.None, (m, p) => m | Enum.Parse<Mods>(p));
        return (mods, KeyInterop.VirtualKeyFromKey(Enum.Parse<Key>(parts[^1])));
    }
}

/// RegisterHotKey não deixa pegar Win+1, Win+Tab etc.; um hook de baixo nível deixa.
/// Win+L é a única exceção: o Windows trata antes de todo mundo.
static class InputHook
{
    const int Dummy = 0xE8;   // tecla sem função: entre Win↓ e Win↑ ela impede o Menu Iniciar de abrir
    static HookProc? _proc, _mouse;
    static uint _thread;

    /// A global mouse hook sees every movement, and a gaming mouse sends thousands per second. Off while playing.
    public static void Mouse(bool on) => PostThreadMessageW(_thread, 0x8000, on ? 1 : 0, 0);

    public static void Start(IEnumerable<Binding> bindings, Tiling.WindowManager wm, Switcher.SwitcherWindow switcher, Action<Action> post)
    {
        var map = bindings.ToDictionary(b => b.Parse(), b => b.Run);
        var swallowed = new HashSet<int>();
        bool switching = false;   // Alt+Tab aberto

        _proc = (code, w, l) =>
        {
            if (code < 0) return CallNextHookEx(0, code, w, l);
            int vk = Marshal.PtrToStructure<KBD>(l).Vk;
            bool down = w is 0x100 or 0x104;
            if (vk is 0x5B or 0x5C)
            {
                // O que injetamos daqui é processado antes da tecla atual: Win↓ … Dummy Win↑.
                if (!down) Tap(Dummy);
            }
            else if (vk is 0xA4 or 0xA5 && !down && switching)
            {
                switching = false;
                Tap(Dummy);   // senão o app em foco acha que foi um Alt sozinho e abre o menu dele
                post(switcher.Commit);
            }
            else if (down && vk == 0x09 && (Held() & ~Mods.Shift) == Mods.Alt)
            {
                switching = true;
                swallowed.Add(vk);
                int step = Held().HasFlag(Mods.Shift) ? -1 : 1;
                post(() => switcher.Step(step));
                return 1;
            }
            else if (down && switching && vk is 0x1B or 0x25 or 0x27)
            {
                swallowed.Add(vk);
                if (vk == 0x1B) { switching = false; post(switcher.Cancel); }
                else post(() => switcher.Step(vk == 0x25 ? -1 : 1));
                return 1;
            }
            else if (!down) { if (swallowed.Remove(vk)) return 1; }
            else if (map.TryGetValue((Held(), vk), out var run))
            {
                swallowed.Add(vk);
                post(run);
                return 1;
            }
            return CallNextHookEx(0, code, w, l);
        };

        // Super + arrastar e Super + roda. Do movimento só interessa a última posição.
        int drag = 0, pending = 0, x = 0, y = 0;
        _mouse = (code, w, l) =>
        {
            if (code < 0 || (drag == 0 && w == 0x200)) return CallNextHookEx(0, code, w, l);
            var m = Marshal.PtrToStructure<MOUSE>(l);
            if (drag != 0)
            {
                if (w == 0x200)
                {
                    (x, y) = (m.P.X, m.P.Y);
                    if (Interlocked.Exchange(ref pending, 1) == 0)
                        post(() => { Interlocked.Exchange(ref pending, 0); wm.DragMove(x, y); });
                }
                else if (w == drag + 1)   // WM_xBUTTONUP = WM_xBUTTONDOWN + 1
                {
                    drag = 0;
                    post(() => wm.DragEnd(m.P.X, m.P.Y));
                    return 1;
                }
            }
            else if (w is 0x201 or 0x204 && Held() == Mods.Super)
            {
                drag = (int)w;
                post(() => wm.DragBegin(m.P.X, m.P.Y, resize: w == 0x204));
                return 1;
            }
            else if (w == 0x20A && Held() == Mods.Super)
            {
                post(() => wm.Cycle(m.Data > 0 ? -1 : 1));
                return 1;
            }
            return CallNextHookEx(0, code, w, l);
        };

        // Thread própria: se a UI engasgar, o teclado do sistema não engasga junto.
        new Thread(() =>
        {
            if (SetWindowsHookExW(13, _proc, 0, 0) == 0) { State.Log("falha ao instalar o hook de teclado"); return; }
            nint mouse = SetWindowsHookExW(14, _mouse, 0, 0);
            if (mouse == 0) State.Log("falha ao instalar o hook de mouse");
            _thread = GetCurrentThreadId();
            while (GetMessageW(out var m, 0, 0, 0) > 0)
            {
                if (m.M != 0x8000 || (m.W == 1) == (mouse != 0)) continue;
                if (m.W == 1) { mouse = SetWindowsHookExW(14, _mouse, 0, 0); continue; }
                UnhookWindowsHookEx(mouse);
                (mouse, drag) = (0, 0);
            }
        }) { IsBackground = true, Priority = ThreadPriority.Highest }.Start();
    }

    static Mods Held()
    {
        static bool D(int vk) => GetAsyncKeyState(vk) < 0;
        return (D(0x5B) || D(0x5C) ? Mods.Super : 0) | (D(0x10) ? Mods.Shift : 0) | (D(0x11) ? Mods.Ctrl : 0) | (D(0x12) ? Mods.Alt : 0);
    }
}
