using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using Telha.App;

namespace Telha.Tiling;

/// A faixa de abas em cima de cada grupo.
sealed class GroupBars
{
    readonly List<(Window Window, UniformGrid Tabs)> _pool = [];
    public event Action<nint>? Clicked;

    public static int HeightPx => (int)(24 * Native.GetDpiForSystem() / 96);

    public void Update(IEnumerable<(Area Area, IReadOnlyList<nint> Tabs, int Tab)> groups)
    {
        int used = 0;
        foreach (var (area, tabs, tab) in groups)
        {
            if (used == _pool.Count) _pool.Add(Create());
            var (window, grid) = _pool[used++];
            grid.Children.Clear();
            grid.Columns = tabs.Count;
            for (int i = 0; i < tabs.Count; i++)
            {
                var h = tabs[i];
                var text = new TextBlock { Text = Native.Title(h), TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new(10, 0, 10, 0) };
                var cell = new Border { Child = text, BorderThickness = new(0, 2, 0, 0), BorderBrush = Brushes.Transparent, Background = Brushes.Transparent };
                text.SetResourceReference(TextBlock.ForegroundProperty, i == tab ? "Accent" : "Fg");
                if (i == tab) cell.SetResourceReference(Border.BorderBrushProperty, "Accent"); else cell.Opacity = .55;
                cell.MouseLeftButtonUp += (_, _) => Clicked?.Invoke(h);
                grid.Children.Add(cell);
            }
            window.Show();
            // Logo atrás da janela da aba ativa, para subir e descer junto com ela.
            Native.SetWindowPos(new WindowInteropHelper(window).Handle, tabs[tab], area.X, area.Y, area.W, HeightPx, Native.NoActivate);
        }
        foreach (var (window, _) in _pool.Skip(used)) window.Hide();
    }

    static (Window, UniformGrid) Create()
    {
        var grid = new UniformGrid { Rows = 1 };
        var w = new Window { Title = "Telha Group", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Content = grid, FontSize = 12, FontFamily = new("JetBrainsMono Nerd Font, JetBrains Mono, Cascadia Mono, Consolas") };
        w.SetResourceReference(Control.BackgroundProperty, "Bg");
        w.SourceInitialized += (_, _) => Native.MakePassive(new WindowInteropHelper(w).Handle);
        return (w, grid);
    }
}
