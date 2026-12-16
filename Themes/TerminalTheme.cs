using System.IO;
using System.Text.Json;
using Telha.App;

namespace Telha.Themes;

/// Pinta o Windows Terminal por um "fragmento", sem editar o settings.json do usuário.
static class TerminalTheme
{
    static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    static readonly string Folder = Path.Combine(Local, "Microsoft", "Windows Terminal", "Fragments", "Telha");
    static readonly string Settings = Path.Combine(Local, "Packages", "Microsoft.WindowsTerminal_8wekyb3d8bbwe", "LocalState", "settings.json");

    static readonly string[] Names = ["black", "red", "green", "yellow", "blue", "purple", "cyan", "white",
        "brightBlack", "brightRed", "brightGreen", "brightYellow", "brightBlue", "brightPurple", "brightCyan", "brightWhite"];

    public static void Apply(Theme t)
    {
        if (!File.Exists(Settings)) return;
        try
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Settings), new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var name = "Telha " + t.Name;
            var scheme = new Dictionary<string, string>
            {
                ["name"] = name, ["background"] = t.Bg, ["foreground"] = t.Fg, ["cursorColor"] = t.Accent, ["selectionBackground"] = t.Dim
            };
            foreach (var (key, hex) in Names.Zip(t.Ansi.Split(' '))) scheme[key] = hex;
            var profiles = json.RootElement.GetProperty("profiles").GetProperty("list").EnumerateArray()
                .Where(p => p.TryGetProperty("guid", out _))
                .Select(p => new { updates = p.GetProperty("guid").GetString(), colorScheme = name, padding = "12" });
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "telha.json"), JsonSerializer.Serialize(new { profiles, schemes = new[] { scheme } }));
            Reload();
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException or KeyNotFoundException or InvalidOperationException) { State.Log(e); }
    }

    public static void Remove()
    {
        if (!Directory.Exists(Folder)) return;
        try { Directory.Delete(Folder, true); Reload(); }
        catch (IOException e) { State.Log(e); }
    }

    /// O Terminal relê tudo quando a data do settings.json muda; o conteúdo fica intacto.
    static void Reload() { if (File.Exists(Settings)) File.SetLastWriteTimeUtc(Settings, DateTime.UtcNow); }
}
