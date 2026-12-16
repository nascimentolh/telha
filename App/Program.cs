using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Telha.Bar;
using Telha.Games;
using Telha.Hotkeys;
using Telha.Menu;
using Telha.Themes;
using Telha.Tiling;

namespace Telha.App;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--selftest")) { Tree.SelfTest(); Languages.Text.SelfTest(); FrameMeter.SelfTest(); GameDetector.SelfTest(); return 0; }
        if (args is ["--allow-fps", var user]) return FramePermission.Grant(user);

        using var mutex = new Mutex(true, "Telha", out bool first);
        if (!first) return 1;

        // Se a última execução morreu no meio, devolve o que ela tinha escondido.
        Cloak.ShowAll();
        Opacity.ClearAll();
        Taskbar.Restore();
        WindowsMode.Restore();
        TerminalTheme.Remove();
        if (args.Contains("--restore") || args.Contains("--restaurar")) return 0;

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var wm = new WindowManager { BarHeight = BarWindow.HeightPx };

        bool restored = false;
        void Restore()
        {
            if (restored) return;
            restored = true;
            wm.Restore();
            Taskbar.Restore();
            WindowsMode.Restore();
            TerminalTheme.Remove();
        }
        app.Exit += (_, _) => Restore();
        app.SessionEnding += (_, _) => Restore();
        AppDomain.CurrentDomain.UnhandledException += (_, e) => { State.Log(e.ExceptionObject); Restore(); };

        var theme = Theme.Find(State.Current.Theme);
        theme.ApplyTo(app.Resources);
        var only = Environment.GetEnvironmentVariable("TELHA_SO");
        bool sandbox = only != null;
        var wallpaper = Wallpaper(only == "telha-teste" ? 0 : 1);   // no e2e o fundo cobre a área de trabalho real
        if (!sandbox) Taskbar.Hide();   // antes da barra: a bandeja dela passa a responder no lugar da do Explorer
        var bar = new BarWindow(wm);
        var bindings = Commands.Setup(wm, bar, new MenuWindow(wm), new OverlayWindow(wm));
        Commands.PaintSystem = only != "telha-teste";
        Commands.SetTheme(theme);

        wallpaper.Show();
        bar.Closed += (_, _) => app.Shutdown();   // "taskkill /im telha.exe" sem /F encerra limpo
        bar.Show();
        Apps.Refresh();
        InputHook.Start(bindings, wm, new Switcher.SwitcherWindow(wm), a => app.Dispatcher.BeginInvoke(a));
        bool playing = false;
        wm.Changed += () => { if (playing != (wm.Game != 0)) InputHook.Mouse(!(playing = wm.Game != 0)); };
        wm.Start();
        app.Exit += (_, _) => app.Dispatcher.InvokeShutdown();
        // Um erro num comando não pode deixar a pessoa sem gerenciador de janelas: anota e segue.
        app.DispatcherUnhandledException += (_, e) => { State.Log(e.Exception); e.Handled = true; };
        try { return app.Run(); }
        catch (Win32Exception e) when (FromLoop(e)) { State.Log(e); }
        // O GetMessage do Windows às vezes falha e o WPF desiste do loop, mas nada se perdeu: retoma.
        for (int failures = 0; !app.Dispatcher.HasShutdownStarted && failures < 100; failures++)
            try { Dispatcher.Run(); }
            catch (Win32Exception e) when (FromLoop(e)) { State.Log(e.Message); }
        Restore();
        return 0;
    }

    static bool FromLoop(Exception e) => e.StackTrace?.Contains("Dispatcher.GetMessage") == true;

    /// Janela nossa no fundo da pilha, em vez de trocar o papel de parede do usuário.
    static Window Wallpaper(nint after)
    {
        var w = new Window { Title = "Telha Wallpaper", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false };
        w.SetResourceReference(Window.BackgroundProperty, "Wallpaper");
        w.SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(w).Handle;
            Native.MakePassive(h);
            if (after == 1) HwndSource.FromHwnd(h).AddHook(StayAtBottom);
            Native.SetWindowPos(h, after, 0, 0, Native.GetSystemMetrics(0), Native.GetSystemMetrics(1), Native.NoActivate);
        };
        return w;
    }

    /// Show() e o próprio Windows trazem janelas para a frente; toda mudança de ordem vira "vá para o fundo".
    static nint StayAtBottom(nint h, int m, nint w, nint l, ref bool handled)
    {
        if (m != 0x46) return 0;   // WM_WINDOWPOSCHANGING; WINDOWPOS: hwnd, hwndInsertAfter, x, y, cx, cy, flags
        Marshal.WriteIntPtr(l, 8, 1);
        Marshal.WriteInt32(l, 32, Marshal.ReadInt32(l, 32) & ~(int)Native.NoZOrder);
        return 0;
    }
}
