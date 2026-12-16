using System.Windows.Threading;
using Telha.App;
using Telha.Games;
using static Telha.App.Native;

namespace Telha.Tiling;

sealed class Workspace
{
    public readonly Tree Tiles = new();
    public readonly List<nint> Floating = [];
    public nint Focused, Fullscreen, Maximized;
    public bool FullscreenByApp;   // F11, vídeo: foi o próprio app que pediu
    public IEnumerable<nint> All => Tiles.All.Concat(Floating);
    public bool Empty => !All.Any();
}

/// Uma linha do Alt+Tab. Space: número do espaço, "S" = scratchpad, "–" = minimizada ou fora do mosaico.
sealed record SwitchTarget(nint Hwnd, string Title, string Space);

/// Tudo aqui roda na thread da UI.
// ponytail: só o monitor principal é gerenciado; janelas em outros monitores ficam livres. Um Current por monitor quando houver o segundo.
sealed class WindowManager
{
    const int GapIn = 5, GapOut = 10;   // iguais aos do Omarchy
    const int Scratch = 0;

    readonly Workspace[] _ws = Enumerable.Range(0, 11).Select(_ => new Workspace()).ToArray();   // 0 = scratchpad
    readonly Dictionary<nint, int> _home = [];
    readonly Dictionary<nint, (RECT Rect, PLACEMENT? Maximized)> _original = [];
    readonly Animator _animator = new();
    readonly List<nint> _recent = [];   // última focada primeiro
    readonly List<WinEventProc> _keepAlive = [];
    readonly string? _only = Environment.GetEnvironmentVariable("TELHA_SO");   // testes: só janelas com este prefixo no título, ou desta classe
    DateTime _lastGone;
    bool _gaps = true;
    Area _lastWork;
    readonly FocusRing _ring = new();
    readonly GroupBars _groupBars = new();
    (nint H, bool Resize, RECT Start, int X, int Y, bool Right, bool Bottom)? _drag;

    public int Current { get; private set; } = 1;
    public int Previous { get; private set; } = 1;
    public bool ScratchOpen { get; private set; }
    /// Janela gerenciada em foco (0 se o foco está fora do nosso controle).
    public nint Active { get; private set; }
    public int BarHeight { get; set; }
    Themes.Theme _theme = Themes.Theme.All[0];
    public event Action? Changed;

    Workspace Cur => _ws[Current];
    public bool IsEmpty(int n) => _ws[n].Empty;
    /// Something covers the whole screen: our own fullscreen, or a game or video that did it alone.
    public bool IsFullscreen => Cur.Fullscreen != 0 || _covered;
    bool _covered;
    /// Game in the foreground (0 if none). Telha stays out of its way: no resizing, decoration or focus stealing.
    public nint Game { get; private set; }
    public IEnumerable<nint> WindowsOf(int n) => _ws[n].All;

    static Area Monitor => new(0, 0, GetSystemMetrics(0), GetSystemMetrics(1));

    Area Screen
    {
        get
        {
            var m = WorkArea();
            m = m with { Y = m.Y + BarHeight, H = m.H - BarHeight };
            return _gaps ? m.Inset(GapOut - GapIn) : m;
        }
    }

    public void Start()
    {
        Listen(0x0003, 0x0003);   // foreground
        Listen(0x000B, 0x000B);   // fim de arrastar/redimensionar
        Listen(0x0016, 0x0017);   // minimizar/restaurar
        Listen(0x8001, 0x8003);   // destroy/show/hide
        Listen(0x8017, 0x8018);   // cloak/uncloak (apps da Store)
        Listen(0x800B, 0x800B);   // mudou de lugar
        _groupBars.Clicked += h => Focus(h);
        EnumWindows((h, _) => { Manage(h); return true; }, 0);
        if (_only == null) State.Current.Homes.Clear();   // o que sobrou é de janela que não existe mais
        State.Current.Save();
        Active = _home.TryGetValue(GetForegroundWindow(), out int n) && n == Current ? GetForegroundWindow() : 0;
        if (Active != 0) Cur.Focused = Active;
        Apply();
        if (Active == 0 && Cur.All.FirstOrDefault() is var first && first != 0) Focus(first);
        LookAtFront();
    }

    void Listen(uint min, uint max)
    {
        // Só enfileira: o aviso chega no meio de qualquer chamada nossa ao Windows, e tratá-lo ali mudaria
        // listas que estão sendo percorridas.
        WinEventProc p = (_, ev, h, obj, child, _, _) =>
        {
            if (obj == 0 && child == 0 && h != 0 && (ev != 0x800B || _home.ContainsKey(h) || h == GetForegroundWindow()))
                Dispatcher.CurrentDispatcher.BeginInvoke(() => OnEvent(ev, h));
        };
        _keepAlive.Add(p);
        SetWinEventHook(min, max, 0, p, 0, 0, 2);
    }

    void OnEvent(uint ev, nint h)
    {
        switch (ev)
        {
            case 0x0003: OnForeground(h); break;
            case 0x800B: OnMoved(h); break;
            case 0x000B: if (_home.ContainsKey(h)) OnDragged(h); break;
            case 0x0016 or 0x8001: Gone(h); break;
            case 0x8003: if (!IsWindowVisible(h) && !Cloak.IsHidden(h)) Gone(h); break;
            case 0x8017: if (!Cloak.IsHidden(h) && IsCloaked(h)) Gone(h); break;
            case 0x0017 or 0x8002 or 0x8018: 
                if (!Manage(h)) break;
                Apply();
                if (Game == 0 || GameDetector.IsGame(h)) Focus(h);   // a popup must not pull the person out of the game
                break;
        }
    }

    // ---- entrada e saída de janelas

    /// Janela de programa de verdade (não menu, dica, painel do sistema...).
    bool IsApp(nint h, bool anyStyle = false)
    {
        if (GetAncestor(h, 2) != h || !IsWindowVisible(h) || (IsCloaked(h) && !Cloak.IsHidden(h))) return false;
        long style = GetWindowLongPtrW(h, -16), ex = GetWindowLongPtrW(h, -20);
        if ((style & 0x40000000) != 0 || (ex & 0x08000080) != 0) return false;
        if ((style & 0x00C00000) != 0x00C00000 && !anyStyle && !GameDetector.IsGame(h)) return false;   // no title bar: only games
        GetWindowThreadProcessId(h, out uint pid);
        if (pid == Environment.ProcessId) return false;
        var title = Title(h);
        if (title == "" || (_only != null && !title.StartsWith(_only) && Class(h) != _only)) return false;
        return Class(h) is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Windows.UI.Core.CoreWindow");
    }

    bool Manage(nint h)
    {
        if (_home.ContainsKey(h) || IsIconic(h) || !IsApp(h) || MonitorFromWindow(h, 0) != MonitorFromWindow(0, 1)) return false;
        long style = GetWindowLongPtrW(h, -16);
        GetWindowThreadProcessId(h, out uint pid);
        // Janela de programa em modo administrador: o Windows não nos deixa mexer nela.
        if (!SetWindowPos(h, 0, 0, 0, 0, 0, NoMove | NoSize | NoZOrder | NoActivate)) return false;

        bool game = GameDetector.IsGame(h);
        GetWindowRect(h, out var r);
        var p = new PLACEMENT { Size = 44 };
        if (!game) _original[h] = (r, IsZoomed(h) && GetWindowPlacement(h, ref p) ? p : null);
        int n = State.Current.Homes.Remove($"{h}:{pid}", out int home) ? home : Current;
        var ws = _ws[n];
        _home[h] = n;
        bool dialog = GetWindow(h, 4) != 0 || (style & 0x00050000) != 0x00050000;   // tem dono, ou não redimensiona/maximiza
        if (dialog || game || n == Scratch) ws.Floating.Add(h);
        else ws.Tiles.Insert(h, ws.Focused, Screen);
        ws.Fullscreen = ws.Maximized = 0;
        if (ws.Focused == 0) ws.Focused = h;
        Decorate(h, false);
        if (n != Current) Cloak.Hide(h);
        return true;
    }

    void Gone(nint h)
    {
        if (!_home.Remove(h, out int n)) return;
        _lastGone = DateTime.UtcNow;
        _original.Remove(h);
        _animator.Cancel(h);
        Cloak.Show(h);
        Opacity.Set(h, 255);
        if (_drag?.H == h) _drag = null;
        var ws = _ws[n];
        Detach(ws, h);
        if (Active == h) Active = 0;
        if (n == Scratch && ws.Empty) ScratchOpen = false;
        Apply();
        if (n == Current && Active == 0 && !ws.Empty) Focus(ws.Focused);
    }

    static void Detach(Workspace ws, nint h)
    {
        ws.Tiles.Remove(h);
        ws.Floating.Remove(h);
        if (ws.Fullscreen == h) ws.Fullscreen = 0;
        if (ws.Maximized == h) ws.Maximized = 0;
        if (ws.Focused == h) ws.Focused = ws.All.LastOrDefault();
    }

    // ---- foco

    public void Focus(nint h)
    {
        if (Cur.Tiles.Has(h) && !Cur.Tiles.Windows.Contains(h)) { Cur.Tiles.Select(h); Apply(); }   // aba escondida
        if (h == 0) { if (_only == null) Activate(GetShellWindow()); SetActive(0); return; }
        Activate(h);
        SetActive(h);
    }

    void SetActive(nint h)
    {
        var old = Active;
        Active = h;
        if (h != 0) { _recent.Remove(h); _recent.Insert(0, h); }
        if (old != 0 && old != h && _home.ContainsKey(old)) Decorate(old, false);
        if (h != 0) { _ws[_home[h]].Focused = h; Decorate(h, true); }
        _ring.Follow(GameDetector.IsGame(h) ? 0 : h, IsFullscreen);
        // Focar outra janela do mosaico desfaz o maximizado, senão ela ficaria escondida atrás.
        if (Cur.Maximized != 0 && h != Cur.Maximized && Cur.Tiles.Has(h)) { Cur.Maximized = 0; Apply(); }
        Changed?.Invoke();
    }

    /// Who is in front and whether it takes the whole screen. The bar, the mouse hook and the overlay follow this.
    void LookAtFront()
    {
        var h = GetForegroundWindow();
        GetWindowThreadProcessId(h, out uint pid);
        if (h != 0 && pid == Environment.ProcessId) return;   // our menu over a game does not end the game
        bool app = h != 0 && !Cloak.IsHidden(h) && IsApp(h, anyStyle: true);   // hidden in another workspace is not in front
        GetWindowRect(h, out var r);
        bool covered = app && (GetWindowLongPtrW(h, -16) & 0x00C00000) != 0x00C00000 && r.L <= 0 && r.T <= 0 && r.R >= Monitor.W && r.B >= Monitor.H;
        nint game = app && GameDetector.IsGame(h) ? h : 0;
        if (covered == _covered && game == Game) return;
        (_covered, Game) = (covered, game);
        _ring.Follow(Game != 0 ? 0 : Active, IsFullscreen);
        Changed?.Invoke();
    }

    /// Marks or unmarks the program in front as a game and remembers it.
    public void ToggleGame()
    {
        var h = GetForegroundWindow();
        GetWindowThreadProcessId(h, out uint pid);
        if (pid == Environment.ProcessId) h = Active;
        if (h == 0 || !IsApp(h, anyStyle: true)) return;
        GameDetector.Mark(h, !GameDetector.IsGame(h));
        Gone(h);   // comes back in by the right door: free if it is a game, tiled if not
        if (GameDetector.IsGame(h)) Undecorate(h);
        Manage(h);
        Apply();
        if (_home.ContainsKey(h)) Focus(h);
        LookAtFront();
    }

    async void OnForeground(nint h)
    {
        LookAtFront();
        GetWindowThreadProcessId(h, out uint pid);
        if (pid == Environment.ProcessId || h != GetForegroundWindow()) return;
        if (Manage(h)) Apply();
        if (!_home.TryGetValue(h, out int n)) { SetActive(0); return; }
        if (Cloak.IsHidden(h))
        {
            // Ao fechar uma janela o Windows foca outra qualquer, às vezes de outro workspace.
            // Só segue o foco se não foi esse o caso.
            await Task.Delay(100);
            if (h != GetForegroundWindow() || !_home.TryGetValue(h, out n)) return;
            if (DateTime.UtcNow - _lastGone < TimeSpan.FromMilliseconds(300)) { Focus(Cur.Focused); return; }
            if (n == Scratch) { if (!ScratchOpen) ToggleScratch(); }
            else if (n == Current) { Focus(h); return; }   // aba escondida de um grupo
            else Go(n);
        }
        SetActive(h);
    }

    /// Windows defaults for what Decorate changes.
    static void Undecorate(nint h)
    {
        foreach (var (attribute, original) in new[] { (33, 0), (34, -1), (35, -1), (36, -1), (20, 0) })
        {
            int v = original;
            DwmSetWindowAttribute(h, attribute, ref v, 4);
        }
    }

    void Decorate(nint h, bool active)
    {
        if (GameDetector.IsGame(h)) return;
        void Set(int attribute, int value) => DwmSetWindowAttribute(h, attribute, ref value, 4);
        Set(33, 1);                                                                  // canto reto
        Set(34, Themes.Theme.ColorRef(active ? _theme.Accent : _theme.Dim));          // borda
        Set(20, _theme.IsLight ? 0 : 1);                                             // botões da barra de título
        Set(35, Themes.Theme.ColorRef(_theme.Bg));
        Set(36, Themes.Theme.ColorRef(_theme.Fg));
        Opacity.Set(h, active || !State.Current.Transparency || h == Cur.Fullscreen ? (byte)255 : (byte)232);
    }

    public void ToggleTransparency()
    {
        State.Current.Transparency = !State.Current.Transparency;
        State.Current.Save();
        Recolor(_theme);
    }

    public void Recolor(Themes.Theme theme)
    {
        _theme = theme;
        foreach (var h in _home.Keys) Decorate(h, h == Active);
    }

    // ---- layout

    public void Apply(bool animate = true)
    {
        _lastWork = WorkArea();
        Cur.Tiles.Layout(Screen);
        var visible = Cur.Tiles.Windows.ToHashSet();
        foreach (var h in visible) Cloak.Show(h);
        foreach (var h in Cur.Tiles.All) if (!visible.Contains(h)) Cloak.Hide(h);   // abas de trás
        foreach (var h in visible)
            if (h != Cur.Fullscreen && h != Cur.Maximized && h != _drag?.H) _animator.Move(h, Target(h), animate);
        if (Cur.Fullscreen != 0) _animator.Move(Cur.Fullscreen, Monitor, animate);
        else if (Cur.Maximized != 0)
        {
            var w = WorkArea();
            _animator.Move(Cur.Maximized, w with { Y = w.Y + BarHeight, H = w.H - BarHeight }, animate);
        }
        _groupBars.Update(IsFullscreen ? [] : Cur.Tiles.Groups.Select(g => (Gap(g.Area), g.Tabs, g.Tab)));
        _ring.Follow(Game != 0 ? 0 : Active, IsFullscreen);
        Changed?.Invoke();
    }

    Area Gap(Area a) => _gaps ? a.Inset(GapIn) : a;

    Area Target(nint h)
    {
        var a = Gap(Cur.Tiles[h]);
        int bar = Cur.Tiles.IsGroup(h) ? GroupBars.HeightPx : 0;
        return a with { Y = a.Y + bar, H = a.H - bar };
    }

    /// Barra do Windows apareceu/sumiu/mudou de lado, resolução mudou: reacomoda.
    public void CheckWorkArea() { if (WorkArea() != _lastWork) Apply(); }

    void Center(nint h, double size)
    {
        var s = Screen;
        int w = (int)(s.W * size), hh = (int)(s.H * size);
        _animator.Move(h, new(s.X + (s.W - w) / 2, s.Y + (s.H - hh) / 2, w, hh));
        SetWindowPos(h, 0, 0, 0, 0, 0, NoMove | NoSize | NoActivate);
    }

    void OnDragged(nint h)
    {
        if (h == Cur.Maximized) { Apply(); return; }
        if (!Cur.Tiles.Has(h) || h == Cur.Fullscreen || DwmGetWindowAttribute(h, 9, out RECT r, 16) != 0) return;
        var a = Target(h);
        bool resized = Math.Abs(r.R - r.L - a.W) > 2 || Math.Abs(r.B - r.T - a.H) > 2;
        if (resized)
        {
            if (r.R != a.Right) Cur.Tiles.MoveSplit(h, true, r.R - a.Right, true);
            if (r.L != a.X) Cur.Tiles.MoveSplit(h, true, r.L - a.X, false);
            if (r.B != a.Bottom) Cur.Tiles.MoveSplit(h, false, r.B - a.Bottom, true);
            if (r.T != a.Y) Cur.Tiles.MoveSplit(h, false, r.T - a.Y, false);
        }
        else if (GetCursorPos(out var p)) DropOn(h, p.X, p.Y);
        Apply();
    }

    /// O app mudou de tamanho sozinho: botão de maximizar, F11, vídeo em tela cheia.
    void OnMoved(nint h)
    {
        if (h == GetForegroundWindow()) LookAtFront();
        if (GameDetector.IsGame(h)) return;
        if (_home.TryGetValue(h, out int n) && n == Current && !Cloak.IsHidden(h))
        {
            bool caption = (GetWindowLongPtrW(h, -16) & 0x00C00000) == 0x00C00000;
            GetWindowRect(h, out var r);
            bool covers = !caption && r.L <= 0 && r.T <= 0 && r.R >= Monitor.W && r.B >= Monitor.H;
            if (covers && Cur.Fullscreen != h)
            {
                (Cur.Fullscreen, Cur.FullscreenByApp) = (h, true);
                Decorate(h, true);
                Apply(animate: false);
            }
            else if (caption && Cur.Fullscreen == h && Cur.FullscreenByApp)
            {
                (Cur.Fullscreen, Cur.FullscreenByApp) = (0, false);
                Apply(animate: false);
            }
            // O maximizado do Windows passaria por baixo da nossa barra; troca pelo nosso.
            else if (caption && IsZoomed(h))
            {
                ShowWindow(h, 4);
                ToggleMaximize(h);
            }
        }
        if (h == Active) _ring.Follow(h, IsFullscreen);
    }

    /// Layout commands do nothing on a game: resizing from outside breaks many of them.
    bool CanShape(nint h) => h != 0 && _home[h] == Current && !GameDetector.IsGame(h);

    public void ToggleMaximize() { if (CanShape(Active)) ToggleMaximize(Active); }

    void ToggleMaximize(nint h)
    {
        bool leaving = Cur.Maximized == h;
        Cur.Maximized = leaving ? 0 : h;
        if (leaving && Cur.Floating.Contains(h)) Center(h, .6);
        if (!leaving) SetWindowPos(h, 0, 0, 0, 0, 0, NoMove | NoSize | NoActivate);
        Apply();
    }

    void DropOn(nint h, int x, int y)
    {
        var target = Cur.Tiles.Windows.FirstOrDefault(w => w != h && Cur.Tiles[w].Contains(x, y));
        if (target != 0) Cur.Tiles.Swap(h, target);
    }

    // ---- Super + arrastar: esquerdo move, direito redimensiona

    public void DragBegin(int x, int y, bool resize)
    {
        var h = GetAncestor(WindowFromPoint(new() { X = x, Y = y }), 2);
        if (!_home.ContainsKey(h) || h == Cur.Fullscreen || h == Cur.Maximized || GameDetector.IsGame(h)) return;
        Focus(h);
        _animator.Cancel(h);
        GetWindowRect(h, out var r);
        _drag = (h, resize, r, x, y, x > (r.L + r.R) / 2, y > (r.T + r.B) / 2);
    }

    public void DragMove(int x, int y)
    {
        if (_drag is not { } d) return;
        int dx = x - d.X, dy = y - d.Y;
        var r = d.Start;
        if (!d.Resize)
            SetWindowPos(d.H, 0, r.L + dx, r.T + dy, 0, 0, NoSize | NoZOrder | NoActivate | Async);
        else if (Cur.Tiles.Has(d.H))
        {
            if (!Cur.Tiles.MoveSplit(d.H, true, dx, d.Right)) Cur.Tiles.MoveSplit(d.H, true, dx);
            if (!Cur.Tiles.MoveSplit(d.H, false, dy, d.Bottom)) Cur.Tiles.MoveSplit(d.H, false, dy);
            _drag = null;             // a própria janela também acompanha a divisória
            Apply(animate: false);
            _drag = d with { X = x, Y = y };
        }
        else
        {
            int l = d.Right ? r.L : r.L + dx, t = d.Bottom ? r.T : r.T + dy;
            int w = Math.Max(200, r.R - r.L + (d.Right ? dx : -dx)), hh = Math.Max(120, r.B - r.T + (d.Bottom ? dy : -dy));
            SetWindowPos(d.H, 0, l, t, w, hh, NoZOrder | NoActivate | Async);
        }
    }

    public void DragEnd(int x, int y)
    {
        if (_drag is not { } d) return;
        _drag = null;
        if (!d.Resize && Cur.Tiles.Has(d.H)) DropOn(d.H, x, y);
        Apply();
    }

    // ---- grupos

    public void ToggleGroup() => OnTile(h => Cur.Tiles.ToggleGroup(h, Screen));
    public void JoinGroup(Dir d) => OnTile(h => Cur.Tiles.JoinGroup(h, Cur.Tiles.Neighbor(h, d)));
    public void CycleTab(int step) { if (Cur.Tiles.Has(Active)) Focus(Cur.Tiles.NextTab(Active, step)); }
    public void GoTab(int i) { if (Cur.Tiles.TabAt(Active, i) is var h && h != 0) Focus(h); }

    // ---- Alt+Tab

    public IReadOnlyList<SwitchTarget> SwitchTargets()
    {
        _recent.RemoveAll(h => !IsWindow(h));
        var all = new List<nint>();
        EnumWindows((h, _) => { if (_home.ContainsKey(h) || IsApp(h)) all.Add(h); return true; }, 0);
        return all.OrderBy(h => _recent.IndexOf(h) is var i && i < 0 ? int.MaxValue : i)   // estável: o resto fica na ordem do Windows
            .Select(h => new SwitchTarget(h, Title(h), _home.TryGetValue(h, out int n) ? n == Scratch ? "S" : $"{n}" : "–")).ToList();
    }

    public void GoTo(nint h)
    {
        if (!IsWindow(h)) return;
        if (IsIconic(h)) { Activate(h); ShowWindow(h, 9); return; }   // volta ao mosaico pelo evento de restaurar
        if (!_home.TryGetValue(h, out int n)) { Activate(h); return; }
        _ws[n].Focused = h;
        if (n == Scratch) { if (ScratchOpen) Focus(h); else ToggleScratch(); return; }
        _ws[n].Tiles.Select(h);
        if (n == Current && !ScratchOpen) { Apply(); Focus(h); }
        else Go(n);
    }

    // ---- comandos

    public void Go(int n)
    {
        if (ScratchOpen) CloseScratch();
        if (n == Current) { Focus(Cur.Focused); return; }
        var old = Cur;
        Previous = Current;
        Current = n;
        foreach (var h in Cur.Floating) Cloak.Show(h);
        Apply();
        Focus(Cur.Focused);
        foreach (var h in old.All) Cloak.Hide(h);
        LookAtFront();
    }

    public void Cycle(int step)
    {
        var used = Enumerable.Range(1, 10).Where(i => i == Current || !_ws[i].Empty).ToList();
        Go(used[(used.IndexOf(Current) + step + used.Count) % used.Count]);
    }

    public void SendTo(int n, bool follow)
    {
        var h = Active;
        if (h == 0 || _home[h] == n || (n == Scratch && GameDetector.IsGame(h))) return;
        var from = _ws[_home[h]];
        bool floating = from.Floating.Contains(h) && from != _ws[Scratch];
        Detach(from, h);
        _home[h] = n;
        if (floating || n == Scratch) _ws[n].Floating.Add(h);
        else _ws[n].Tiles.Insert(h, _ws[n].Focused, Screen);
        _ws[n].Focused = h;
        if (from == _ws[Scratch] && from.Empty) ScratchOpen = false;
        if (follow && n != Current) { Go(n); return; }
        if (n != Current) Cloak.Hide(h);
        Apply();
        Focus(Cur.Focused);
        LookAtFront();
    }

    public void ToggleScratch()
    {
        if (ScratchOpen) { CloseScratch(); Focus(Cur.Focused); return; }
        if (_ws[Scratch].Empty) return;
        ScratchOpen = true;
        foreach (var h in _ws[Scratch].All) { Cloak.Show(h); Center(h, .7); }
        Focus(_ws[Scratch].Focused);
    }

    void CloseScratch()
    {
        ScratchOpen = false;
        foreach (var h in _ws[Scratch].All) Cloak.Hide(h);
    }

    public void FocusDir(Dir d)
    {
        var h = Cur.Tiles.Has(Active) ? Cur.Tiles.Neighbor(Active, d) : Cur.Tiles.Windows.FirstOrDefault();
        if (h != 0) { if (Cur.Fullscreen != 0) { Cur.Fullscreen = 0; Apply(); } Focus(h); }
    }

    public void SwapDir(Dir d) => OnTile(h => { if (Cur.Tiles.Neighbor(h, d) is var o && o != 0) Cur.Tiles.Swap(h, o); });
    public void ToggleSplit() => OnTile(Cur.Tiles.ToggleSplit);
    public void Resize(bool horizontal, int px) => OnTile(h => Cur.Tiles.MoveSplit(h, horizontal, px));

    void OnTile(Action<nint> act) { if (Cur.Tiles.Has(Active)) { act(Active); Apply(); } }

    public void ToggleFloat()
    {
        var h = Active;
        if (!CanShape(h)) return;
        if (Cur.Fullscreen == h) Cur.Fullscreen = 0;
        if (Cur.Floating.Remove(h)) Cur.Tiles.Insert(h, 0, Screen);
        else { Cur.Tiles.Remove(h); Cur.Floating.Add(h); Center(h, .6); }
        Apply();
    }

    public void ToggleFullscreen()
    {
        var h = Active;
        if (!CanShape(h)) return;
        bool leaving = Cur.Fullscreen == h;
        (Cur.Fullscreen, Cur.FullscreenByApp) = (leaving ? 0 : h, false);
        if (leaving && Cur.Floating.Contains(h)) Center(h, .6);
        Decorate(h, true);
        Apply();
    }

    public void ToggleGaps() { _gaps = !_gaps; Apply(); }
    public void CloseActive() { if (Active != 0) PostMessageW(Active, 0x0010, 0, 0); }

    /// Devolve tudo como estava antes.
    public void Restore()
    {
        if (_only == null) foreach (var (h, n) in _home)
        {
            GetWindowThreadProcessId(h, out uint pid);
            State.Current.Homes[$"{h}:{pid}"] = n;
        }
        State.Current.Save();
        Cloak.ShowAll();
        Opacity.ClearAll();
        foreach (var (h, (r, maximized)) in _original)
        {
            _animator.Cancel(h);
            Undecorate(h);
            if (maximized is { } p) SetWindowPlacement(h, ref p);
            else SetWindowPos(h, 0, r.L, r.T, r.R - r.L, r.B - r.T, NoZOrder | NoActivate | Async);
        }
    }
}
