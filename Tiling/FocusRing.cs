using System.Windows;
using System.Windows.Interop;
using Telha.App;
using static Telha.App.Native;

namespace Telha.Tiling;

/// A borda do Windows 11 só tem 1px. Este anel fica logo atrás da janela em foco e soma mais 1px em volta.
sealed class FocusRing
{
    readonly nint _ring;
    (nint, Area) _last;

    public FocusRing()
    {
        var w = new Window { Title = "Telha Ring", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Width = 1, Height = 1, Left = -100 };
        w.SetResourceReference(Window.BackgroundProperty, "Accent");
        w.SourceInitialized += (_, _) => MakePassive(new WindowInteropHelper(w).Handle);
        w.Show();
        _ring = new WindowInteropHelper(w).Handle;
        Hide();
    }

    void Hide() { _last = default; ShowWindow(_ring, 0); }

    public void Follow(nint h, bool fullscreen)
    {
        if (h == 0 || fullscreen || Cloak.IsHidden(h)) { Hide(); return; }
        var a = Frame(h).Inset(-1);
        bool sameSize = _last.Item2.W == a.W && _last.Item2.H == a.H;
        if (_last == (h, a) && GetWindow(h, 2) == _ring) return;
        _last = (h, a);
        SetWindowPos(_ring, h, a.X, a.Y, a.W, a.H, NoActivate | 0x40);
        if (sameSize) return;
        nint outer = CreateRectRgn(0, 0, a.W, a.H), inner = CreateRectRgn(1, 1, a.W - 1, a.H - 1);
        CombineRgn(outer, outer, inner, 4);
        DeleteObject(inner);
        SetWindowRgn(_ring, outer, true);   // a região passa a ser do Windows
    }
}
