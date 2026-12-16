using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Telha.App;
using Telha.Languages;
using Telha.Tiling;
using static Telha.Languages.Text;

namespace Telha.Bar;

partial class BarWindow : Window
{
    readonly WindowManager _wm;
    bool _longDate;
    long _idle, _total;
    readonly TrayHost _tray;
    static readonly uint TaskbarCreated = Native.RegisterWindowMessageW("TaskbarCreated");

    public bool Wanted { get; private set; } = true;
    public static int HeightPx => (int)(26 * Native.GetDpiForSystem() / 96);

    public BarWindow(WindowManager wm)
    {
        InitializeComponent();
        _wm = wm;
        _tray = new();
        SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(this).Handle;
            Native.MakePassive(h);
            Place();
            HwndSource.FromHwnd(h).AddHook(OnMessage);
        };
        Logo.Click += (_, _) => Commands.MainMenu();
        Power.Click += (_, _) => Commands.SystemMenu();
        Tray.Click += (_, _) => { TrayIcons.Visibility = TrayIcons.IsVisible ? Visibility.Collapsed : Visibility.Visible; Tray.Content = TrayIcons.IsVisible ? "\uE76C" : "\uE76B"; };
        Tray.MouseRightButtonUp += (_, _) => Taskbar.Toggle();
        _tray.Changed += RefreshTray;
        Music.Click += (_, _) => NowPlaying.Toggle();
        Memory.Click += (_, _) => Commands.Open("taskmgr.exe");
        WeatherText.Click += (_, _) => Commands.Open($"https://wttr.in/?lang={Text.Code}");
        Closed += (_, _) => _tray.Dispose();
        Network.Click += (_, _) => Commands.WifiMenu();
        Cpu.Click += (_, _) => Commands.Open("taskmgr.exe");
        Volume.Click += (_, _) => Commands.AudioMenu();
        Volume.MouseRightButtonUp += (_, _) => { Native.Tap(0xAD); Tick(); };
        Volume.MouseWheel += (_, e) => { Native.Tap(e.Delta > 0 ? 0xAF : 0xAE); Tick(); };
        Clock.Click += (_, _) => { _longDate = !_longDate; Tick(); };

        wm.Changed += Refresh;
        Text.Changed += () => { Localize(); Tick(); RefreshWeather(); };
        Localize();
        new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) => Tick(), Dispatcher).Start();
        new DispatcherTimer(TimeSpan.FromMinutes(30), DispatcherPriority.Background, (_, _) => RefreshWeather(), Dispatcher).Start();
        Refresh();
        // Só com o loop da UI rodando: antes disso o "await" voltaria em outra thread.
        Dispatcher.BeginInvoke(() => { Tick(); RefreshWeather(); });
    }

    public void Toggle()
    {
        Wanted = !Wanted;
        _wm.BarHeight = Wanted ? HeightPx : 0;
        _wm.Apply();
    }

    void Localize()
    {
        Logo.ToolTip = $"{T("Telha menu")} (Super+Alt+{T("Space")})";
        Tray.ToolTip = T("Tray icons (right click: Windows taskbar)");
        Network.ToolTip = T("Network");
        Cpu.ToolTip = T("Task Manager");
        Memory.ToolTip = T("Memory in use");
        Power.ToolTip = $"{T("System")} (Super+Esc)";
    }

    void Place()
    {
        var a = Native.WorkArea();
        Native.SetWindowPos(new WindowInteropHelper(this).Handle, -1, a.X, a.Y, a.W, HeightPx, Native.NoActivate);
    }

    nint OnMessage(nint h, int m, nint w, nint l, ref bool handled)
    {
        // Área útil, resolução ou Explorer mudaram: espera o Windows terminar e reacomoda.
        if (m is 0x1A or 0x7E || m == TaskbarCreated) Dispatcher.BeginInvoke(DispatcherPriority.Background, Settle);
        return 0;
    }

    void Settle()
    {
        Taskbar.KeepHidden();
        _tray.KeepFirst();
        Place();
        _wm.CheckWorkArea();
    }

    void RefreshTray()
    {
        TrayIcons.Children.Clear();
        foreach (var i in _tray.Icons)
        {
            var b = new Button { Content = new Image { Source = i.Image, Width = 14, Height = 14 }, ToolTip = i.Tip == "" ? null : i.Tip };
            b.Click += (_, _) => TrayHost.Click(i, false);
            b.MouseRightButtonUp += (_, _) => TrayHost.Click(i, true);
            TrayIcons.Children.Add(b);
        }
    }

    async void RefreshWeather()
    {
        if (await Weather.Read() is not { } now) return;
        WeatherText.Content = now.Temperature;
        WeatherText.ToolTip = now.Detail;
        WeatherText.Visibility = Visibility.Visible;
    }

    async void RefreshMusic()
    {
        var (text, playing) = await NowPlaying.Read();
        Music.Visibility = text == "" ? Visibility.Collapsed : Visibility.Visible;
        Music.Content = new TextBlock { Text = "♪ " + text, TextTrimming = TextTrimming.CharacterEllipsis, Opacity = playing ? 1 : .5 };
        Music.ToolTip = text + (playing ? $"  ({T("click to pause")})" : $"  ({T("click to play")})");
    }

    void Refresh()
    {
        Visibility = Wanted && !_wm.IsFullscreen ? Visibility.Visible : Visibility.Hidden;
        Workspaces.Children.Clear();
        for (int i = 1; i <= 10; i++)
        {
            bool current = i == _wm.Current, empty = _wm.IsEmpty(i);
            if (i > 5 && empty && !current) continue;   // 1 a 5 sempre visíveis, como no Omarchy
            int n = i;
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            content.Children.Add(new TextBlock { Text = current ? "■" : (i % 10).ToString(), VerticalAlignment = VerticalAlignment.Center });
            foreach (var image in _wm.WindowsOf(i).Select(WindowIcons.Of).OfType<ImageSource>().Take(6))
                content.Children.Add(new Image { Source = image, Width = 14, Height = 14, Margin = new(5, 0, 0, 0) });
            var b = new Button { Content = content, Opacity = empty && !current ? .5 : 1, MinWidth = 24 };
            if (current) b.SetResourceReference(ForegroundProperty, "Accent");
            b.Click += (_, _) => _wm.Go(n);
            Workspaces.Children.Add(b);
        }
        if (_wm.ScratchOpen) Workspaces.Children.Add(new TextBlock { Text = "scratch", VerticalAlignment = VerticalAlignment.Center, Margin = new(8, 0, 0, 0) });
    }

    void Tick()
    {
        if (_wm.Game != 0 && _wm.IsFullscreen) return;   // nobody sees the bar; leave the CPU to the game
        Settle();
        RefreshMusic();
        var now = DateTime.Now;
        var text = now.ToString(_longDate ? "D" : "dddd HH:mm", Text.Culture);
        Clock.Content = char.ToUpper(text[0]) + text[1..];
        Network.Content = NetworkInterface.GetIsNetworkAvailable() ? "\uE774" : "\uEB55";

        var (level, muted) = Sound.CoreAudio.Read() ?? (0, true);
        Volume.Content = muted ? "\uE74F" : level < 34 ? "\uE993" : level < 67 ? "\uE994" : "\uE995";
        Volume.ToolTip = $"{T("Volume")} {level}%  ({T("wheel: adjust, right click: mute")})";

        Native.GetSystemTimes(out long idle, out long kernel, out long user);
        long total = kernel + user;
        if (_total != 0 && total > _total) Cpu.Content = $"{100 - 100 * (idle - _idle) / (total - _total),2}%";
        (_idle, _total) = (idle, total);
        var memory = new Native.MEMORY { Size = 64 };
        if (Native.GlobalMemoryStatusEx(ref memory)) Memory.Content = $"{(memory.Total - memory.Free) / 1073741824.0:0.0}G";
    }
}
