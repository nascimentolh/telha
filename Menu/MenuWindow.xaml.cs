using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using Telha.App;
using Telha.Tiling;

namespace Telha.Menu;

/// Stay: escolher não fecha o menu. Level: a linha ganha um controle de 0 a 100.
sealed record Item(string Text, string Detail, Action? Run)
{
    public bool Stay { get; init; }
    public Level? Level { get; init; }
}

sealed class Level(int initial, Action<int> apply) : INotifyPropertyChanged
{
    int _value = initial;
    public event PropertyChangedEventHandler? PropertyChanged;

    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, 0, 100);
            if (v == _value) return;
            _value = v;
            apply(v);
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }
}

/// Uma janela só para tudo: launcher, menu principal, temas, sistema e lista de atalhos.
partial class MenuWindow : Window
{
    readonly WindowManager _wm;
    IReadOnlyList<Item> _items = [];
    Action<string>? _prompt;

    public MenuWindow(WindowManager wm)
    {
        InitializeComponent();
        _wm = wm;
        Search.TextChanged += (_, _) => Filter();
        Secret.PasswordChanged += (_, _) => Hint.Visibility = Secret.Password == "" ? Visibility.Visible : Visibility.Hidden;
        Deactivated += (_, _) => Hide();
        List.PreviewMouseLeftButtonUp += (_, e) =>
        {
            if ((e.OriginalSource as FrameworkElement)?.DataContext is Item i
                && (i.Level == null || e.OriginalSource is TextBlock)) Choose(i);   // arrastar o volume não é escolher
        };
        PreviewKeyDown += OnKey;
    }

    public void Open(string hint, IReadOnlyList<Item> items)
    {
        if (IsVisible && Hint.Text == hint) { Dismiss(); return; }   // mesmo atalho de novo fecha
        Reveal(hint, items, null);
    }

    /// Troca os itens sem reabrir, se este menu ainda estiver na tela. Mantém a busca e a seleção.
    public void Update(string hint, IReadOnlyList<Item> items)
    {
        if (!IsVisible || Hint.Text != hint || _prompt != null) return;
        var selected = (List.SelectedItem as Item)?.Text.TrimStart(' ', '●', '○');
        _items = items;
        Filter();
        if (List.Items.OfType<Item>().FirstOrDefault(i => i.Text.TrimStart(' ', '●', '○') == selected) is { } same) List.SelectedItem = same;
    }

    /// Pede uma senha.
    public void Prompt(string hint, Action<string> done) => Reveal(hint, [], done);

    void Reveal(string hint, IReadOnlyList<Item> items, Action<string>? prompt)
    {
        _items = items;
        _prompt = prompt;
        Secret.Password = "";
        Secret.Visibility = prompt != null ? Visibility.Visible : Visibility.Collapsed;
        Search.Visibility = prompt == null ? Visibility.Visible : Visibility.Collapsed;
        Hint.Text = hint;
        Search.Text = "";
        Filter();
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        Top = SystemParameters.PrimaryScreenHeight * .22;
        Show();
        Frame.BeginAnimation(OpacityProperty, new DoubleAnimation(0, .97, TimeSpan.FromMilliseconds(120)));
        Native.Activate(new WindowInteropHelper(this).Handle);
        Activate();
        if (prompt != null) Secret.Focus(); else Search.Focus();
    }

    void Dismiss()
    {
        Hide();
        Secret.Password = "";
        _wm.Focus(_wm.Active);
    }

    void Choose(Item item)
    {
        if (item.Run == null) return;
        if (!item.Stay) Dismiss();
        item.Run();
    }

    void OnKey(object s, KeyEventArgs e)
    {
        int step = e.Key switch { Key.Down => 1, Key.Up => -1, Key.Tab => 1, Key.PageDown => 8, Key.PageUp => -8, _ => 0 };
        if (step != 0 && List.Items.Count > 0)
        {
            List.SelectedIndex = Math.Clamp(List.SelectedIndex + step, 0, List.Items.Count - 1);
            List.ScrollIntoView(List.SelectedItem);
        }
        else if (e.Key is Key.Left or Key.Right && (List.SelectedItem as Item)?.Level is { } level) level.Value += e.Key == Key.Left ? -5 : 5;
        else if (e.Key == Key.Escape) Dismiss();
        else if (e.Key == Key.Enter && _prompt != null)
        {
            if (Secret.Password == "") return;
            var (done, password) = (_prompt, Secret.Password);
            Dismiss();
            done(password);
        }
        else if (e.Key == Key.Enter && List.SelectedItem is Item i) Choose(i);
        else return;
        e.Handled = true;
    }

    void Filter()
    {
        var q = Search.Text.Trim();
        Hint.Visibility = Search.Text == "" ? Visibility.Visible : Visibility.Hidden;
        List.ItemsSource = q == "" ? _items : _items
            .Select(i => (i, Rank: Rank(i, q))).Where(x => x.Rank >= 0).OrderBy(x => x.Rank).Select(x => x.i).ToList();
        List.SelectedIndex = 0;
        if (List.SelectedItem != null) List.ScrollIntoView(List.SelectedItem);
    }

    /// 0 = começa com, 1 = alguma palavra começa com, 2 = contém, -1 = não bate. Ignora acento e caixa.
    static int Rank(Item item, string q)
    {
        var c = CultureInfo.InvariantCulture.CompareInfo;
        const CompareOptions o = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        if (c.IsPrefix(item.Text, q, o)) return 0;
        if (item.Text.Split(' ', '-').Any(p => c.IsPrefix(p, q, o))) return 1;
        return c.IndexOf(item.Text + " " + item.Detail, q, o) >= 0 ? 2 : -1;
    }
}
