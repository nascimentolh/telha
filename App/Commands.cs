using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;
using Telha.Bar;
using Telha.Games;
using Telha.Hotkeys;
using Telha.Languages;
using Telha.Menu;
using Telha.Themes;
using Telha.Tiling;
using static Telha.Languages.Text;

namespace Telha.App;

/// O que dá para fazer e em qual tecla. Para mudar um atalho, mude aqui.
static class Commands
{
    static WindowManager _wm = null!;
    static MenuWindow _menu = null!;
    static OverlayWindow _overlay = null!;
    static Binding[] _bindings = [];

    /// Se o tema também muda o Windows Terminal e o modo claro/escuro do Windows.
    public static bool PaintSystem { get; set; } = true;

    public static Binding[] Setup(WindowManager wm, BarWindow bar, MenuWindow menu, OverlayWindow overlay)
    {
        (_wm, _menu, _overlay) = (wm, menu, overlay);
        List<Binding> b =
        [
            new("Super+Return", "Terminal", () => Open("wt.exe")),
            new("Super+Space", "Open app", Launcher),
            new("Super+Alt+Space", "Telha menu", MainMenu),
            new("Super+Escape", "System menu", SystemMenu),
            new("Super+K", "Keyboard shortcuts", KeysMenu),
            new("Super+Shift+Return", "Browser", Browser),
            new("Super+Shift+B", "Browser", Browser),
            new("Super+Shift+F", "Files", () => Open("explorer.exe")),

            new("Super+W", "Close window", wm.CloseActive),
            new("Super+T", "Float / back to tiling", wm.ToggleFloat),
            new("Super+F", "Fullscreen", wm.ToggleFullscreen),
            new("Super+Alt+F", "Maximize (keeps the bar)", wm.ToggleMaximize),
            new("Super+J", "Toggle split direction", wm.ToggleSplit),
            new("Super+OemMinus", "Move split left", () => wm.Resize(true, -100)),
            new("Super+OemPlus", "Move split right", () => wm.Resize(true, 100)),
            new("Super+Shift+OemMinus", "Move split up", () => wm.Resize(false, -100)),
            new("Super+Shift+OemPlus", "Move split down", () => wm.Resize(false, 100)),

            new("Super+Tab", "Next workspace", () => wm.Cycle(1)),
            new("Super+Shift+Tab", "Previous workspace", () => wm.Cycle(-1)),
            new("Super+Ctrl+Tab", "Last used workspace", () => wm.Go(wm.Previous)),
            new("Super+S", "Show/hide scratchpad", wm.ToggleScratch),
            new("Super+Alt+S", "Send window to scratchpad", () => wm.SendTo(0, false)),

            new("Super+A", "Group into tabs / ungroup", wm.ToggleGroup),
            new("Super+Alt+Tab", "Next tab in group", () => wm.CycleTab(1)),
            new("Super+Shift+Alt+Tab", "Previous tab in group", () => wm.CycleTab(-1)),

            new("Super+Shift+Space", "Show/hide bar", bar.Toggle),
            new("Super+Ctrl+Shift+Space", "Themes", ThemeMenu),
            new("Super+Back", "Toggle transparency", wm.ToggleTransparency),
            new("Super+Shift+Back", "Toggle gaps", wm.ToggleGaps),

            new("Super+Shift+P", "Performance overlay", overlay.Toggle),
            new("Super+Ctrl+P", "Treat this app as a game / stop", wm.ToggleGame),

            new("Super+Ctrl+A", "Sound", AudioMenu),
            new("Super+Ctrl+B", "Bluetooth", () => Open("ms-settings:bluetooth")),
            new("Super+Ctrl+W", "Wi-Fi", WifiMenu),
            new("Super+Ctrl+T", "Task Manager", () => Open("taskmgr.exe")),
            new("Super+Ctrl+L", "Lock", () => Native.LockWorkStation()),
        ];
        foreach (var d in Enum.GetValues<Dir>())
        {
            var name = d switch { Dir.Left => "on the left", Dir.Right => "on the right", Dir.Up => "above", _ => "below" };
            b.Add(new($"Super+{d}", "Focus window {0}", () => wm.FocusDir(d), name));
            b.Add(new($"Super+Shift+{d}", "Swap with window {0}", () => wm.SwapDir(d), name));
            b.Add(new($"Super+Alt+{d}", "Group with window {0}", () => wm.JoinGroup(d), name));
        }
        for (int i = 1; i <= 5; i++)
        {
            int n = i;
            b.Add(new($"Super+Alt+D{n}", "Go to tab {0} in group", () => wm.GoTab(n - 1), $"{n}"));
        }
        for (int i = 1; i <= 10; i++)
        {
            int n = i;
            b.Add(new($"Super+D{n % 10}", "Go to workspace {0}", () => wm.Go(n), $"{n}"));
            b.Add(new($"Super+Shift+D{n % 10}", "Move window to workspace {0}", () => wm.SendTo(n, true), $"{n}"));
            b.Add(new($"Super+Shift+Alt+D{n % 10}", "Send window to workspace {0} and stay", () => wm.SendTo(n, false), $"{n}"));
        }
        return _bindings = [.. b];
    }

    public static void Open(string file, string args = "")
    {
        try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); }
        catch (Win32Exception e) { State.Log($"{file}: {e.Message}"); }
    }

    static void Browser() => Open("https://www.google.com");

    static void Launcher() { _menu.Open(T("Open…"), Apps.All); Apps.Refresh(); }

    public static void MainMenu() => _menu.Open("Telha", [
        new(T("Apps"), Pretty("Super+Space"), Launcher),
        new(T("Themes"), Pretty("Super+Ctrl+Shift+Space"), ThemeMenu),
        new(T("Keyboard shortcuts"), "Super+K", KeysMenu),
        new(T("Games"), T("overlay, FPS"), GamesMenu),
        new(T("Windows taskbar"), T("tray, notifications"), Taskbar.Toggle),
        new(T("Start with Windows"), Autostart ? T("on") : T("off"), () => Autostart = !Autostart),
        new(T("Language"), Text.All.First(l => l.Code == Text.Code).Name, LanguageMenu),
        new(T("Windows settings"), "", () => Open("ms-settings:")),
        new(T("System"), "Super+Esc", SystemMenu),
        new(T("Quit Telha"), T("puts Windows back as it was"), () => Application.Current.Shutdown()),
    ]);

    public static void SystemMenu() => _menu.Open(T("System"), [
        new(T("Lock"), "Super+Ctrl+L", () => Native.LockWorkStation()),
        new(T("Sign out"), "", () => Open("shutdown.exe", "/l")),
        new(T("Restart"), "", () => Open("shutdown.exe", "/r /t 0")),
        new(T("Shut down"), "", () => Open("shutdown.exe", "/s /t 0")),
    ]);

    public static void AudioMenu() => Sound.SoundMenu.Open(_menu);
    public static void WifiMenu() => Network.Wifi.Open(_menu);

    static void GamesMenu()
    {
        List<Item> items =
        [
            new(T("Performance overlay in games"), T(State.Current.Overlay ? "on" : "off"), _overlay.ToggleInGames),
            new(T("Show the overlay now"), Pretty("Super+Shift+P"), _overlay.Toggle),
            FramePermission.Granted
                ? new(T("FPS counter"), T("on"), null)
                : new(T("Allow the FPS counter"), T("asks for administrator once"), AllowFrames),
        ];
        if (_wm.Active is var app && app != 0)
            items.Add(new(T(GameDetector.IsGame(app) ? "{0} is not a game" : "Treat {0} as a game", System.IO.Path.GetFileNameWithoutExtension(GameDetector.PathOf(app))),
                Pretty("Super+Ctrl+P"), _wm.ToggleGame));
        _menu.Open(T("Games"), items);
    }

    static async void AllowFrames() =>
        _menu.Open(T("Games"), [new(T(await FramePermission.Ask() ? "Done. Sign out and back in to finish" : "Permission not granted"), "", null)]);

    static void LanguageMenu() => _menu.Open(T("Language"), [
        new(T("Same as Windows"), State.Current.Language == null ? T("current") : "", () => Text.Use(null)),
        .. Text.All.Select(l => new Item(l.Name, l.Code == State.Current.Language ? T("current") : "", () => Text.Use(l.Code)))]);

    static void ThemeMenu() => _menu.Open(T("Themes"), [.. Theme.All.Select(t =>
        new Item(t.Name, t.Name == State.Current.Theme ? T("current") : "", () => SetTheme(t)))]);

    static void KeysMenu() => _menu.Open(T("Keyboard shortcuts"), [.. _bindings.Select(b => new Item(b.Label, Pretty(b.Keys), b.Run)),
        new(T("Switch window (all workspaces)"), "Alt+Tab", null),
        new(T("Move window"), $"Super+{T("drag")}", null), new(T("Resize window"), $"Super+{T("right-button drag")}", null),
        new(T("Switch workspace"), $"Super+{T("mouse wheel")}", null)]);

    static string Pretty(string keys) => keys.Replace("OemMinus", "-").Replace("OemPlus", "=").Replace("Return", "Enter")
        .Replace("Escape", "Esc").Replace("Space", T("Space")).Replace("Back", "Backspace")
        .Replace("Left", "←").Replace("Right", "→").Replace("Up", "↑").Replace("Down", "↓").Replace("+D", "+");

    public static void SetTheme(Theme t)
    {
        t.ApplyTo(Application.Current.Resources);
        _wm.Recolor(t);
        if (PaintSystem) { TerminalTheme.Apply(t); WindowsMode.Apply(t); }
        State.Current.Theme = t.Name;
        State.Current.Save();
    }

    const string RunKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run";

    static bool Autostart
    {
        get => Registry.GetValue(RunKey, "Telha", null) != null;
        set
        {
            if (value) Registry.SetValue(RunKey, "Telha", $"\"{Environment.ProcessPath}\"");
            else using (var k = Registry.CurrentUser.OpenSubKey(RunKey[18..], true)) k?.DeleteValue("Telha", false);
        }
    }
}
