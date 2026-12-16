using System.Diagnostics;
using System.Windows.Media;
using Telha.App;
using static Telha.App.Native;

namespace Telha.Tiling;

/// Desliza as janelas até o lugar delas (easeOutQuint, a curva do Omarchy).
sealed class Animator
{
    const double Ms = 220;
    readonly Dictionary<nint, (Area From, Area To, long Start)> _moves = [];

    public void Move(nint h, Area visible, bool animate = true)
    {
        if (IsZoomed(h)) ShowWindow(h, 4);
        GetWindowRect(h, out var r);
        // O Windows tem uma moldura invisível em volta da janela; compensa para o gap ficar exato.
        if (DwmGetWindowAttribute(h, 9, out RECT v, 16) != 0) v = r;
        var from = new Area(r.L, r.T, r.R - r.L, r.B - r.T);
        var to = new Area(visible.X - (v.L - r.L), visible.Y - (v.T - r.T),
            visible.W + (v.L - r.L) + (r.R - v.R), visible.H + (v.T - r.T) + (r.B - v.B));
        if (_moves.TryGetValue(h, out var m) && m.To == to) return;
        _moves.Remove(h);
        if (from == to) return;
        if (!animate) { Place(h, to); return; }
        if (_moves.Count == 0) { CompositionTarget.Rendering -= Tick; CompositionTarget.Rendering += Tick; }
        _moves[h] = (from, to, Stopwatch.GetTimestamp());
    }

    public void Cancel(nint h) => _moves.Remove(h);

    static void Place(nint h, Area a) => SetWindowPos(h, 0, a.X, a.Y, a.W, a.H, NoZOrder | NoActivate | Async);

    void Tick(object? s, EventArgs e)
    {
        foreach (var (h, m) in _moves.ToArray())
        {
            double t = Math.Min(1, Stopwatch.GetElapsedTime(m.Start).TotalMilliseconds / Ms);
            double k = 1 - Math.Pow(1 - t, 5);
            int L(int a, int b) => (int)Math.Round(a + (b - a) * k);
            Place(h, t >= 1 ? m.To : new(L(m.From.X, m.To.X), L(m.From.Y, m.To.Y), L(m.From.W, m.To.W), L(m.From.H, m.To.H)));
            if (t >= 1) _moves.Remove(h);
        }
        if (_moves.Count == 0) CompositionTarget.Rendering -= Tick;
    }
}
