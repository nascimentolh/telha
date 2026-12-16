using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Telha.App;
using Telha.Bar;
using Telha.Tiling;

namespace Telha.Switcher;

/// Alt+Tab: todas as janelas, de todos os espaços, da mais recente para a mais antiga.
/// Nunca recebe foco; quem manda nela é o hook de teclado.
sealed class SwitcherWindow : Window
{
    const double CardWidth = 300, ThumbHeight = 168;

    readonly WindowManager _wm;
    readonly WrapPanel _cards = new() { HorizontalAlignment = HorizontalAlignment.Center };
    readonly List<nint> _thumbnails = [];
    IReadOnlyList<SwitchTarget> _targets = [];
    int _selected;

    public SwitcherWindow(WindowManager wm)
    {
        _wm = wm;
        Title = "Telha Switcher";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = ShowActivated = false;
        Topmost = true;
        SizeToContent = SizeToContent.WidthAndHeight;
        FontFamily = new("JetBrainsMono Nerd Font, JetBrains Mono, Cascadia Mono, Consolas");
        FontSize = 13;
        SetResourceReference(BackgroundProperty, "Bg");
        SetResourceReference(ForegroundProperty, "Fg");
        var frame = new Border { BorderThickness = new(2), Padding = new(12), Child = _cards };
        frame.SetResourceReference(Border.BorderBrushProperty, "Accent");
        Content = frame;
        SourceInitialized += (_, _) => Native.MakePassive(new WindowInteropHelper(this).Handle);
    }

    public void Step(int step)
    {
        if (!IsVisible)
        {
            _targets = _wm.SwitchTargets();
            if (_targets.Count == 0) return;
            // Com uma janela já em foco, o primeiro Tab vai para a anterior a ela.
            _selected = _targets[0].Hwnd == _wm.Active ? 0 : step > 0 ? -1 : 0;
            Build();
        }
        _selected = (_selected + step + _targets.Count) % _targets.Count;
        Highlight();
    }

    public void Commit()
    {
        if (!IsVisible) return;
        var target = _targets[_selected];
        Close_();
        _wm.GoTo(target.Hwnd);
    }

    public void Cancel() { if (IsVisible) Close_(); }

    void Close_()
    {
        foreach (var t in _thumbnails) Native.DwmUnregisterThumbnail(t);
        _thumbnails.Clear();
        Hide();
    }

    void Build()
    {
        _cards.Children.Clear();
        _cards.MaxWidth = SystemParameters.PrimaryScreenWidth * .9;
        var slots = new List<Border>();
        for (int i = 0; i < _targets.Count; i++)
        {
            var (h, title, space) = _targets[i];
            var icon = WindowIcons.Of(h);
            // O ícone fica por baixo: aparece quando o Windows não tem miniatura (janela minimizada).
            var slot = new Border { Height = ThumbHeight, Child = new Image { Source = icon, Width = 32, Height = 32 } };
            var label = new DockPanel { Margin = new(2, 8, 2, 0) };
            var badge = new TextBlock { Text = space, Margin = new(8, 0, 0, 0) };
            badge.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
            DockPanel.SetDock(badge, Dock.Right);
            label.Children.Add(badge);
            label.Children.Add(new Image { Source = icon, Width = 16, Height = 16, Margin = new(0, 0, 8, 0) });
            label.Children.Add(new TextBlock { Text = title, TextTrimming = TextTrimming.CharacterEllipsis });
            var card = new Border { Width = CardWidth, BorderThickness = new(2), Padding = new(8), Margin = new(4), Background = Brushes.Transparent, Cursor = Cursors.Hand, Child = new StackPanel { Children = { slot, label } } };
            int n = i;
            card.MouseLeftButtonUp += (_, _) => { _selected = n; Commit(); };
            _cards.Children.Add(card);
            slots.Add(slot);
        }
        Show();
        UpdateLayout();
        Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;
        Top = (SystemParameters.PrimaryScreenHeight - ActualHeight) / 2;
        for (int i = 0; i < slots.Count; i++) Thumbnail(_targets[i].Hwnd, slots[i]);
    }

    /// Miniatura ao vivo, desenhada pelo próprio DWM por cima do cartão.
    void Thumbnail(nint source, Border slot)
    {
        if (Native.DwmRegisterThumbnail(new WindowInteropHelper(this).Handle, source, out nint t) != 0) return;
        _thumbnails.Add(t);
        if (Native.IsIconic(source) || Native.DwmQueryThumbnailSourceSize(t, out var size) != 0 || size.X < 1 || size.Y < 1) return;
        double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var at = slot.TransformToAncestor(this).Transform(new(0, 0));
        double w = slot.ActualWidth * dpi, h = slot.ActualHeight * dpi, scale = Math.Min(w / size.X, h / size.Y);
        int tw = (int)(size.X * scale), th = (int)(size.Y * scale);
        int x = (int)(at.X * dpi + (w - tw) / 2), y = (int)(at.Y * dpi + (h - th) / 2);
        var p = new Native.THUMBNAIL { Flags = 1 | 4 | 8, Dest = new() { L = x, T = y, R = x + tw, B = y + th }, Opacity = 255, Visible = 1 };
        Native.DwmUpdateThumbnailProperties(t, ref p);
    }

    void Highlight()
    {
        for (int i = 0; i < _cards.Children.Count; i++)
        {
            var card = (Border)_cards.Children[i];
            if (i == _selected) card.SetResourceReference(Border.BorderBrushProperty, "Accent"); else card.BorderBrush = Brushes.Transparent;
        }
    }
}
