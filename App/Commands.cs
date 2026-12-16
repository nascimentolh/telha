using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using Microsoft.Win32;
using Telha.Bar;
using Telha.Hotkeys;
using Telha.Menu;
using Telha.Themes;
using Telha.Tiling;

namespace Telha.App;

/// O que dá para fazer e em qual tecla. Para mudar um atalho, mude aqui.
static class Commands
{
    static WindowManager _wm = null!;
    static MenuWindow _menu = null!;
    static Binding[] _bindings = [];

    /// Se o tema também muda o Windows Terminal e o modo claro/escuro do Windows.
    public static bool PaintSystem { get; set; } = true;

    public static Binding[] Setup(WindowManager wm, BarWindow bar, MenuWindow menu)
    {
        (_wm, _menu) = (wm, menu);
        List<Binding> b =
        [
            new("Super+Return", "Terminal", () => Open("wt.exe")),
            new("Super+Space", "Abrir aplicativo", Launcher),
            new("Super+Alt+Space", "Menu do Telha", MainMenu),
            new("Super+Escape", "Menu do sistema", SystemMenu),
            new("Super+K", "Lista de atalhos", KeysMenu),
            new("Super+Shift+Return", "Navegador", Browser),
            new("Super+Shift+B", "Navegador", Browser),
            new("Super+Shift+F", "Arquivos", () => Open("explorer.exe")),

            new("Super+W", "Fechar janela", wm.CloseActive),
            new("Super+T", "Flutuar / voltar ao tiling", wm.ToggleFloat),
            new("Super+F", "Tela cheia", wm.ToggleFullscreen),
            new("Super+Alt+F", "Maximizar (a barra continua)", wm.ToggleMaximize),
            new("Super+J", "Trocar direção da divisão", wm.ToggleSplit),
            new("Super+OemMinus", "Divisória para a esquerda", () => wm.Resize(true, -100)),
            new("Super+OemPlus", "Divisória para a direita", () => wm.Resize(true, 100)),
            new("Super+Shift+OemMinus", "Divisória para cima", () => wm.Resize(false, -100)),
            new("Super+Shift+OemPlus", "Divisória para baixo", () => wm.Resize(false, 100)),

            new("Super+Tab", "Próximo workspace", () => wm.Cycle(1)),
            new("Super+Shift+Tab", "Workspace anterior", () => wm.Cycle(-1)),
            new("Super+Ctrl+Tab", "Último workspace usado", () => wm.Go(wm.Previous)),
            new("Super+S", "Mostrar/esconder scratchpad", wm.ToggleScratch),
            new("Super+Alt+S", "Mandar janela para o scratchpad", () => wm.SendTo(0, false)),

            new("Super+A", "Agrupar em abas / desfazer grupo", wm.ToggleGroup),
            new("Super+Alt+Tab", "Próxima aba do grupo", () => wm.CycleTab(1)),
            new("Super+Shift+Alt+Tab", "Aba anterior do grupo", () => wm.CycleTab(-1)),

            new("Super+Shift+Space", "Mostrar/esconder barra", bar.Toggle),
            new("Super+Ctrl+Shift+Space", "Temas", ThemeMenu),
            new("Super+Back", "Ligar/desligar transparência", wm.ToggleTransparency),
            new("Super+Shift+Back", "Ligar/desligar espaços", wm.ToggleGaps),

            new("Super+Ctrl+A", "Som", AudioMenu),
            new("Super+Ctrl+B", "Bluetooth", () => Open("ms-settings:bluetooth")),
            new("Super+Ctrl+W", "Wi-Fi", WifiMenu),
            new("Super+Ctrl+T", "Gerenciador de Tarefas", () => Open("taskmgr.exe")),
            new("Super+Ctrl+L", "Bloquear", () => Native.LockWorkStation()),
        ];
        foreach (var d in Enum.GetValues<Dir>())
        {
            var name = d switch { Dir.Left => "à esquerda", Dir.Right => "à direita", Dir.Up => "acima", _ => "abaixo" };
            b.Add(new($"Super+{d}", $"Focar janela {name}", () => wm.FocusDir(d)));
            b.Add(new($"Super+Shift+{d}", $"Trocar com a janela {name}", () => wm.SwapDir(d)));
            b.Add(new($"Super+Alt+{d}", $"Juntar em abas com a janela {name}", () => wm.JoinGroup(d)));
        }
        for (int i = 1; i <= 5; i++)
        {
            int n = i;
            b.Add(new($"Super+Alt+D{n}", $"Ir para a aba {n} do grupo", () => wm.GoTab(n - 1)));
        }
        for (int i = 1; i <= 10; i++)
        {
            int n = i;
            b.Add(new($"Super+D{n % 10}", $"Ir para o workspace {n}", () => wm.Go(n)));
            b.Add(new($"Super+Shift+D{n % 10}", $"Levar janela ao workspace {n}", () => wm.SendTo(n, true)));
            b.Add(new($"Super+Shift+Alt+D{n % 10}", $"Mandar janela ao workspace {n} sem ir junto", () => wm.SendTo(n, false)));
        }
        return _bindings = [.. b];
    }

    public static void Open(string file, string args = "")
    {
        try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); }
        catch (Win32Exception e) { State.Log($"{file}: {e.Message}"); }
    }

    static void Browser() => Open("https://www.google.com");

    static void Launcher() { _menu.Open("Abrir…", Apps.All); Apps.Refresh(); }

    public static void MainMenu() => _menu.Open("Telha", [
        new("Aplicativos", "Super+Espaço", Launcher),
        new("Temas", "Super+Ctrl+Shift+Espaço", ThemeMenu),
        new("Atalhos", "Super+K", KeysMenu),
        new("Barra do Windows", "bandeja, notificações", Taskbar.Toggle),
        new("Iniciar com o Windows", Autostart ? "ligado" : "desligado", () => Autostart = !Autostart),
        new("Configurações do Windows", "", () => Open("ms-settings:")),
        new("Sistema", "Super+Esc", SystemMenu),
        new("Sair do Telha", "volta o Windows ao normal", () => Application.Current.Shutdown()),
    ]);

    public static void SystemMenu() => _menu.Open("Sistema", [
        new("Bloquear", "Super+Ctrl+L", () => Native.LockWorkStation()),
        new("Sair da conta", "", () => Open("shutdown.exe", "/l")),
        new("Reiniciar", "", () => Open("shutdown.exe", "/r /t 0")),
        new("Desligar", "", () => Open("shutdown.exe", "/s /t 0")),
    ]);

    public static void AudioMenu() => Sound.SoundMenu.Open(_menu);
    public static void WifiMenu() => Network.Wifi.Open(_menu);

    static void ThemeMenu() => _menu.Open("Temas", [.. Theme.All.Select(t =>
        new Item(t.Name, t.Name == State.Current.Theme ? "atual" : "", () => SetTheme(t)))]);

    static void KeysMenu() => _menu.Open("Atalhos", [.. _bindings.Select(b => new Item(b.Description, Pretty(b.Keys), b.Run)),
        new("Trocar de janela (todos os espaços)", "Alt+Tab", null),
        new("Mover janela", "Super+arrastar", null), new("Redimensionar janela", "Super+arrastar com o botão direito", null),
        new("Trocar de workspace", "Super+roda do mouse", null)]);

    static string Pretty(string keys) => keys.Replace("OemMinus", "-").Replace("OemPlus", "=").Replace("Return", "Enter")
        .Replace("Escape", "Esc").Replace("Space", "Espaço").Replace("Back", "Backspace")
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
