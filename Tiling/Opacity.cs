using Telha.App;
using static Telha.App.Native;

namespace Telha.Tiling;

/// Transparência de janelas dos outros. As que já usam WS_EX_LAYERED por conta própria ficam como estão.
static class Opacity
{
    const int ExStyle = -20, Layered = 0x80000;

    public static void Set(nint h, byte alpha)
    {
        long ex = GetWindowLongPtrW(h, ExStyle);
        bool ours = State.Current.Translucent.Contains(h);
        if (alpha == 255)
        {
            if (!ours) return;
            SetWindowLongPtrW(h, ExStyle, (nint)(ex & ~Layered));
            State.Current.Translucent.Remove(h);
            State.Current.Save();
            return;
        }
        if (!ours)
        {
            if ((ex & Layered) != 0) return;
            State.Current.Translucent.Add(h);
            State.Current.Save();
            SetWindowLongPtrW(h, ExStyle, (nint)(ex | Layered));
        }
        SetLayeredWindowAttributes(h, 0, alpha, 2);
    }

    public static void ClearAll() { foreach (nint h in State.Current.Translucent.ToArray()) Set(h, 255); }
}
