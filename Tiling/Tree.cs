namespace Telha.Tiling;

public enum Dir { Left, Right, Up, Down }

public readonly record struct Area(int X, int Y, int W, int H)
{
    public int Right => X + W;
    public int Bottom => Y + H;
    public Area Inset(int n) => new(X + n, Y + n, W - 2 * n, H - 2 * n);
    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;
}

/// Layout "dwindle" do Hyprland: cada janela nova divide ao meio a janela focada.
public sealed class Tree
{
    sealed class Node
    {
        public Node? Parent, A, B;
        public bool SideBySide;
        public double Ratio = .5;
        public List<nint> Tabs = [];   // só nas folhas; mais de uma = abas
        public int Tab;
        public bool Group;
        public Area Area;
        public nint Hwnd { get => Tabs[Tab]; set => Tabs[Tab] = value; }
    }

    Node? _root;

    /// As que aparecem (a aba ativa de cada folha).
    public IEnumerable<nint> Windows => Leaves(_root).Select(n => n.Hwnd);
    public IEnumerable<nint> All => Leaves(_root).SelectMany(n => n.Tabs);
    public IEnumerable<(Area Area, IReadOnlyList<nint> Tabs, int Tab)> Groups =>
        Leaves(_root).Where(n => n.Group).Select(n => (n.Area, (IReadOnlyList<nint>)n.Tabs, n.Tab));
    public bool IsGroup(nint h) => Find(h) is { Group: true };
    public bool Has(nint h) => Find(h) != null;
    public Area this[nint h] => Find(h)!.Area;

    static IEnumerable<Node> Leaves(Node? n) =>
        n == null ? [] : n.A == null ? [n] : Leaves(n.A).Concat(Leaves(n.B));

    Node? Find(nint h) => Leaves(_root).FirstOrDefault(n => n.Tabs.Contains(h));

    public void Insert(nint h, nint near, Area screen)
    {
        if (_root == null) { _root = new Node { Tabs = [h], Area = screen }; return; }
        Layout(screen);
        var t = Find(near) ?? Leaves(_root).Last();
        if (t.Group) { t.Tabs.Insert(++t.Tab, h); return; }   // janela nova entra como aba
        // A folha vira um split; a janela nova vai sempre para a direita/baixo (force_split = 2).
        t.A = new Node { Parent = t, Tabs = t.Tabs };
        t.B = new Node { Parent = t, Tabs = [h] };
        t.Tabs = [];
        t.Ratio = .5;
        t.SideBySide = t.Area.W > t.Area.H;
        Layout(screen);
    }

    public void Remove(nint h)
    {
        if (Find(h) is not { } n) return;
        if (n.Tabs.Count > 1)
        {
            int i = n.Tabs.IndexOf(h);
            n.Tabs.RemoveAt(i);
            if (i < n.Tab || n.Tab == n.Tabs.Count) n.Tab--;
            return;
        }
        if (n.Parent is not { } p) { _root = null; return; }
        var brother = p.A == n ? p.B! : p.A!;
        brother.Parent = p.Parent;
        if (p.Parent == null) _root = brother;
        else if (p.Parent.A == p) p.Parent.A = brother;
        else p.Parent.B = brother;
    }

    public void Layout(Area screen) { if (_root != null) Layout(_root, screen); }

    static void Layout(Node n, Area a)
    {
        n.Area = a;
        if (n.A == null) return;
        if (n.SideBySide)
        {
            int w = (int)(a.W * n.Ratio);
            Layout(n.A, a with { W = w });
            Layout(n.B!, a with { X = a.X + w, W = a.W - w });
        }
        else
        {
            int h = (int)(a.H * n.Ratio);
            Layout(n.A, a with { H = h });
            Layout(n.B!, a with { Y = a.Y + h, H = a.H - h });
        }
    }

    public nint Neighbor(nint h, Dir d)
    {
        if (Find(h)?.Area is not { } a) return 0;
        bool horizontal = d is Dir.Left or Dir.Right;
        return Leaves(_root).Where(n => d switch
            {
                Dir.Left => n.Area.Right <= a.X,
                Dir.Right => n.Area.X >= a.Right,
                Dir.Up => n.Area.Bottom <= a.Y,
                _ => n.Area.Y >= a.Bottom
            })
            .Select(n => (n.Hwnd,
                Overlap: horizontal
                    ? Math.Min(a.Bottom, n.Area.Bottom) - Math.Max(a.Y, n.Area.Y)
                    : Math.Min(a.Right, n.Area.Right) - Math.Max(a.X, n.Area.X),
                Gap: d switch
                {
                    Dir.Left => a.X - n.Area.Right,
                    Dir.Right => n.Area.X - a.Right,
                    Dir.Up => a.Y - n.Area.Bottom,
                    _ => n.Area.Y - a.Bottom
                }))
            .Where(c => c.Overlap > 0)
            .OrderBy(c => c.Gap).ThenByDescending(c => c.Overlap)
            .Select(c => c.Hwnd).FirstOrDefault();
    }

    public void Swap(nint a, nint b)
    {
        if (Find(a) is { } x && Find(b) is { } y && x != y)
            (x.Tabs, x.Tab, x.Group, y.Tabs, y.Tab, y.Group) = (y.Tabs, y.Tab, y.Group, x.Tabs, x.Tab, x.Group);
    }

    // ---- grupos (abas)

    public void ToggleGroup(nint h, Area screen)
    {
        if (Find(h) is not { } n) return;
        if (!n.Group) { n.Group = true; return; }
        var others = n.Tabs.Where(x => x != h).ToList();
        (n.Tabs, n.Tab, n.Group) = ([h], 0, false);
        foreach (var o in others) Insert(o, h, screen);
    }

    /// Leva a janela para dentro da folha de outra, que vira grupo se ainda não for.
    public void JoinGroup(nint h, nint target)
    {
        if (Find(target) is not { } t || t == Find(h)) return;
        Remove(h);
        t = Find(target)!;   // a remoção pode ter reorganizado a árvore
        t.Group = true;
        t.Tabs.Insert(++t.Tab, h);
    }

    public void Select(nint h) { if (Find(h) is { } n) n.Tab = n.Tabs.IndexOf(h); }

    public nint NextTab(nint h, int step)
    {
        if (Find(h) is not { } n) return 0;
        return n.Tabs[(n.Tabs.IndexOf(h) + step + n.Tabs.Count) % n.Tabs.Count];
    }

    public nint TabAt(nint h, int i) => Find(h) is { } n && i < n.Tabs.Count ? n.Tabs[i] : 0;

    public void ToggleSplit(nint h)
    {
        if (Find(h)?.Parent is { } p) p.SideBySide = !p.SideBySide;
    }

    /// Move a divisória mais próxima. firstSide limita a busca a divisórias em que a janela está
    /// no lado A (true: borda direita/baixo) ou B (false: borda esquerda/cima).
    public bool MoveSplit(nint h, bool horizontal, int px, bool? firstSide = null)
    {
        for (var n = Find(h); n?.Parent is { } p; n = p)
        {
            if (p.SideBySide != horizontal || (firstSide is { } f && f != (p.A == n))) continue;
            p.Ratio = Math.Clamp(p.Ratio + (double)px / (horizontal ? p.Area.W : p.Area.H), .1, .9);
            return true;
        }
        return false;
    }

    public static void SelfTest()
    {
        static void Ok(bool c, string what) { if (!c) throw new Exception("selftest: " + what); }
        var s = new Area(0, 0, 2000, 1000);
        var t = new Tree();
        t.Insert(1, 0, s); t.Insert(2, 1, s); t.Insert(3, 2, s);
        Ok(t[1] == new Area(0, 0, 1000, 1000), "1 ocupa a metade esquerda");
        // 2 tinha 1000x1000 (não é mais largo que alto) => divide na vertical
        Ok(t[2] == new Area(1000, 0, 1000, 500) && t[3] == new Area(1000, 500, 1000, 500), "dwindle");
        Ok(t.Neighbor(1, Dir.Right) == 2 && t.Neighbor(3, Dir.Left) == 1, "vizinho horizontal");
        Ok(t.Neighbor(2, Dir.Down) == 3 && t.Neighbor(1, Dir.Left) == 0, "vizinho vertical/borda");
        t.MoveSplit(3, true, -200); t.Layout(s);
        Ok(t[1].W == 800 && t[3].W == 1200, "resize move a divisória certa");
        t.MoveSplit(1, true, -5000); t.Layout(s);
        Ok(t[1].W == 200, "limite mínimo");
        t.Swap(1, 3);
        t.Layout(s);
        Ok(t[3].X == 0 && t[1].Y == 500, "swap");
        t.ToggleSplit(1); t.Layout(s);
        Ok(t[1].Y == 0 && t[1].X > t[2].X, "togglesplit");
        t.Remove(3); t.Layout(s);
        Ok(t[2].W + t[1].W == 2000, "irmão herda o espaço");
        t.ToggleGroup(1, s); t.Insert(4, 1, s); t.Insert(5, 1, s);
        Ok(t.Windows.Count() == 2 && t.All.Count() == 4 && t.Windows.Contains(5), "janela nova vira aba do grupo");
        Ok(t.NextTab(5, 1) == 1 && t.NextTab(1, -1) == 5 && t.TabAt(1, 1) == 4, "ciclo de abas");
        t.Select(4); t.Remove(1);
        Ok(t.Windows.Contains(4), "remover aba anterior mantém a ativa");
        t.JoinGroup(2, 4); t.Layout(s);
        Ok(t.Windows.Single() == 2 && t[2].W == 2000, "entrar no grupo libera o espaço");
        t.ToggleGroup(2, s); t.Layout(s);
        Ok(t.Windows.Count() == 3 && !t.Groups.Any(), "desfazer o grupo");
        t.Remove(4); t.Remove(5);
        t.Remove(2); t.Remove(99);
        Ok(!t.Windows.Any(), "vazio");
    }
}
