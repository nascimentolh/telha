using System.Windows.Media;
using static Telha.App.Native;

namespace Telha.Bar;

/// Ícone de cada janela, para mostrar o que há em cada workspace.
static class WindowIcons
{
    static readonly Dictionary<nint, ImageSource?> Cache = [];

    public static ImageSource? Of(nint h)
    {
        if (Cache.TryGetValue(h, out var image)) return image;
        if (Cache.Count > 200) Cache.Clear();
        // WM_GETICON pequeno2, pequeno, grande; depois o da classe. O limite de tempo evita travar com app travado.
        foreach (int kind in (int[])[2, 0, 1])
            if (SendMessageTimeoutW(h, 0x7F, kind, null, 2, 50, out nint icon) != 0 && icon != 0)
                return Cache[h] = TrayHost.ToImage(icon);
        nint fromClass = GetClassLongPtrW(h, -34);
        return Cache[h] = TrayHost.ToImage(fromClass != 0 ? fromClass : GetClassLongPtrW(h, -14));
    }
}
