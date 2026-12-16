using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Telha.App;
using Telha.Tiling;
using static Telha.Languages.Text;

namespace Telha.Games;

/// Performance panel over the game. An ordinary click-through window: nothing touches the game process.
sealed class OverlayWindow : Window
{
    const int GraphFrames = 120;
    const double GraphWidth = 230, GraphHeight = 34;

    readonly WindowManager _wm;
    readonly FrameMeter _meter = new();
    readonly TextBlock _text = new() { LineHeight = 18 };
    readonly Polyline _graph = new() { StrokeThickness = 1.5, Width = GraphWidth, Height = GraphHeight, Margin = new(0, 6, 0, 0) };
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    long _idle, _total;
    bool _pinned;   // shown over anything, not only games

    public OverlayWindow(WindowManager wm)
    {
        _wm = wm;
        Title = "Telha Overlay";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = ShowActivated = IsHitTestVisible = false;
        Topmost = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = new("JetBrainsMono Nerd Font, JetBrains Mono, Cascadia Mono, Consolas");
        FontSize = 13;
        SetResourceReference(ForegroundProperty, "Fg");
        _graph.SetResourceReference(Shape.StrokeProperty, "Accent");
        var back = new Border { Opacity = .8 };
        back.SetResourceReference(Border.BackgroundProperty, "Bg");
        Content = new Grid { Children = { back, new StackPanel { Margin = new(12, 8, 12, 8), Children = { _text, _graph } } } };
        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            Native.MakePassive(h);
            Native.SetWindowLongPtrW(h, -20, Native.GetWindowLongPtrW(h, -20) | 0x20);   // clicks go through
        };
        _timer.Tick += (_, _) => Tick();
        wm.Changed += Refresh;
        Application.Current.Exit += (_, _) => { if (IsVisible) _meter.Stop(); };
    }

    /// In a game, turns the overlay on or off for every game; elsewhere, shows it over whatever is in front.
    public void Toggle()
    {
        if (_wm.Game == 0) { _pinned = !_pinned; Refresh(); }
        else { _pinned = false; ToggleInGames(); }
    }

    public void ToggleInGames()
    {
        State.Current.Overlay = !State.Current.Overlay;
        State.Current.Save();
        Refresh();
    }

    void Refresh()
    {
        bool wanted = _pinned || (_wm.Game != 0 && State.Current.Overlay);
        if (wanted == IsVisible) return;
        if (wanted)
        {
            _meter.Start();
            Show();
            Tick();
            _timer.Start();
        }
        else
        {
            _timer.Stop();
            _meter.Stop();
            Hide();
        }
    }

    void Tick()
    {
        var front = Native.GetForegroundWindow();
        Native.GetWindowThreadProcessId(front, out uint pid);
        if (front == 0 || pid == Environment.ProcessId) return;
        _meter.Watch(pid);
        var a = Native.Frame(front);
        int top = _wm.IsFullscreen ? a.Y : Math.Max(a.Y, Native.WorkArea().Y + _wm.BarHeight);
        Native.SetWindowPos(new WindowInteropHelper(this).Handle, -1, a.X + 12, top + 12, 0, 0, Native.NoSize | Native.NoActivate);

        var lines = new List<string>();
        var frames = _meter.Frames();
        var (fps, low, ms) = FrameMeter.Summary(frames);
        lines.Add(_meter.Error != 0 ? $"FPS  {T("needs permission (Games menu)")}"
            : frames.Length == 0 ? "FPS  –"
            : $"FPS  {fps,3:0}  {ms:0.0} ms  1% {low:0}");
        if (Gpu.Read() is { } g)
        {
            lines.Add($"GPU  {g.Usage,3}%  {g.Celsius}°C  {g.Mhz} MHz  {g.Watts:0} W");
            lines.Add($"VRAM {g.UsedGb:0.0} / {g.TotalGb:0} GB");
        }
        Native.GetSystemTimes(out long idle, out long kernel, out long user);
        long total = kernel + user;
        if (_total != 0 && total > _total) lines.Add($"CPU  {100 - 100 * (idle - _idle) / (total - _total),3}%");
        (_idle, _total) = (idle, total);
        var m = new Native.MEMORY { Size = 64 };
        if (Native.GlobalMemoryStatusEx(ref m)) lines.Add($"RAM  {(m.Total - m.Free) / 1073741824.0:0.0} / {m.Total / 1073741824.0:0} GB");
        _text.Text = string.Join('\n', lines);
        Draw(frames);
    }

    /// Frame times. The ceiling is twice the average, so a stutter shows as a peak at any frame rate.
    void Draw(double[] frames)
    {
        _graph.Visibility = frames.Length > 2 ? Visibility.Visible : Visibility.Collapsed;
        if (frames.Length <= 2) return;
        var last = frames[^Math.Min(GraphFrames, frames.Length)..];
        double ceiling = last.Average() * 2;
        _graph.Points = new(last.Select((ms, i) => new Point(i * GraphWidth / (GraphFrames - 1), GraphHeight - Math.Min(1, ms / ceiling) * GraphHeight)));
    }
}
