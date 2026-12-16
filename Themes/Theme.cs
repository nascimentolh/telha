using System.Windows;
using System.Windows.Media;

namespace Telha.Themes;

/// Paletas dos temas do Omarchy (github.com/basecamp/omarchy, MIT).
sealed record Theme(string Name, string Bg, string Fg, string Accent, string Dim, string Glow, string Ansi)
{
    public static readonly Theme[] All =
    [
        new("tokyo-night", "#1a1b26", "#a9b1d6", "#7aa2f7", "#444b6a", "#ad8ee6",
            "#32344a #f7768e #9ece6a #e0af68 #7aa2f7 #ad8ee6 #449dab #787c99 #444b6a #ff7a93 #b9f27c #ff9e64 #7da6ff #bb9af7 #0db9d7 #acb0d0"),
        new("catppuccin", "#1e1e2e", "#cdd6f4", "#89b4fa", "#585b70", "#f5c2e7",
            "#45475a #f38ba8 #a6e3a1 #f9e2af #89b4fa #f5c2e7 #94e2d5 #bac2de #585b70 #f38ba8 #a6e3a1 #f9e2af #89b4fa #f5c2e7 #94e2d5 #a6adc8"),
        new("gruvbox", "#282828", "#d4be98", "#7daea3", "#5a524c", "#d8a657",
            "#3c3836 #ea6962 #a9b665 #d8a657 #7daea3 #d3869b #89b482 #d4be98 #3c3836 #ea6962 #a9b665 #d8a657 #7daea3 #d3869b #89b482 #d4be98"),
        new("nord", "#2e3440", "#d8dee9", "#81a1c1", "#4c566a", "#b48ead",
            "#3b4252 #bf616a #a3be8c #ebcb8b #81a1c1 #b48ead #88c0d0 #e5e9f0 #4c566a #bf616a #a3be8c #ebcb8b #81a1c1 #b48ead #8fbcbb #eceff4"),
        new("everforest", "#2d353b", "#d3c6aa", "#7fbbb3", "#475258", "#d699b6",
            "#475258 #e67e80 #a7c080 #dbbc7f #7fbbb3 #d699b6 #83c092 #d3c6aa #475258 #e67e80 #a7c080 #dbbc7f #7fbbb3 #d699b6 #83c092 #d3c6aa"),
        new("kanagawa", "#1f1f28", "#dcd7ba", "#7e9cd8", "#727169", "#957fb8",
            "#090618 #c34043 #76946a #c0a36e #7e9cd8 #957fb8 #6a9589 #c8c093 #727169 #e82424 #98bb6c #e6c384 #7fb4ca #938aa9 #7aa89f #dcd7ba"),
        new("rose-pine", "#faf4ed", "#575279", "#56949f", "#9893a5", "#907aa9",
            "#f2e9e1 #b4637a #286983 #ea9d34 #56949f #907aa9 #d7827e #575279 #9893a5 #b4637a #286983 #ea9d34 #56949f #907aa9 #d7827e #575279"),
        new("matte-black", "#121212", "#bebebe", "#e68e0d", "#8a8a8d", "#D35F5F",
            "#333333 #D35F5F #FFC107 #b91c1c #e68e0d #D35F5F #bebebe #bebebe #8a8a8d #B91C1C #FFC107 #b90a0a #f59e0b #B91C1C #eaeaea #ffffff"),
        new("osaka-jade", "#111c18", "#C1C497", "#509475", "#53685B", "#D2689C",
            "#23372B #FF5345 #549e6a #459451 #509475 #D2689C #2DD5B7 #F6F5DD #53685B #db9f9c #63b07a #E5C736 #ACD4CF #75bbb3 #8CD3CB #9eebb3"),
        new("ristretto", "#2c2525", "#e6d9db", "#f38d70", "#948a8b", "#a8a9eb",
            "#72696a #fd6883 #adda78 #f9cc6c #f38d70 #a8a9eb #85dacc #e6d9db #948a8b #ff8297 #c8e292 #fcd675 #f8a788 #bebffd #9bf1e1 #f1e5e7"),
        new("catppuccin-latte", "#eff1f5", "#4c4f69", "#1e66f5", "#acb0be", "#ea76cb",
            "#bcc0cc #d20f39 #40a02b #df8e1d #1e66f5 #ea76cb #179299 #5c5f77 #acb0be #d20f39 #40a02b #df8e1d #1e66f5 #ea76cb #179299 #6c6f85"),
    ];

    public bool IsLight { get { var c = Parse(Bg); return c.R + c.G + c.B > 382; } }

    public static Theme Find(string name) => All.FirstOrDefault(t => t.Name == name) ?? All[0];

    public static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    /// #RRGGBB -> 0x00BBGGRR, o formato do DWM.
    public static int ColorRef(string hex) { var c = Parse(hex); return c.R | c.G << 8 | c.B << 16; }

    public void ApplyTo(ResourceDictionary r)
    {
        foreach (var (key, hex) in new[] { ("Bg", Bg), ("Fg", Fg), ("Accent", Accent), ("Dim", Dim) })
            r[key] = new SolidColorBrush(Parse(hex));
        r["Wallpaper"] = Wallpaper();
    }

    /// Papel de parede desenhado com as cores do tema: dois brilhos e uma malha de telhas.
    DrawingBrush Wallpaper()
    {
        var all = new RectangleGeometry(new(0, 0, 2560, 1080));
        GeometryDrawing Blob(string hex, byte alpha, double x, double y, double rx, double ry)
        {
            var c = Parse(hex); c.A = alpha;
            return new(new RadialGradientBrush(c, Color.FromArgb(0, c.R, c.G, c.B))
                { Center = new(x, y), GradientOrigin = new(x, y), RadiusX = rx, RadiusY = ry }, null, all);
        }
        var line = Parse(Fg); line.A = 14;
        var tile = new DrawingBrush(new GeometryDrawing(null, new Pen(new SolidColorBrush(line), 1.5),
            Geometry.Parse("M0,0 A40,40 0 0 0 80,0 M-40,40 A40,40 0 0 0 40,40 M40,40 A40,40 0 0 0 120,40")))
            { TileMode = TileMode.Tile, Viewport = new(0, 0, 80, 80), ViewportUnits = BrushMappingMode.Absolute,
              Viewbox = new(0, 0, 80, 80), ViewboxUnits = BrushMappingMode.Absolute };
        var g = new DrawingGroup();
        g.Children.Add(new GeometryDrawing(new SolidColorBrush(Parse(Bg)), null, all));
        g.Children.Add(Blob(Accent, 90, .15, 1.0, .55, .9));
        g.Children.Add(Blob(Glow, 70, .9, .05, .5, .8));
        g.Children.Add(new GeometryDrawing(tile, null, all));
        return new(g) { Stretch = Stretch.UniformToFill };
    }
}
