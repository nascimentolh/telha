using System.IO;
using System.Text.Json;

namespace Telha.App;

/// O que precisa sobreviver a um crash: tema, o que está escondido ou transparente e as configurações originais do Windows.
sealed class State
{
    public string Theme { get; set; } = "tokyo-night";
    public string? Language { get; set; }   // null = o do Windows
    public HashSet<long> Hidden { get; set; } = [];
    public HashSet<long> Translucent { get; set; } = [];
    /// "janela:processo" -> workspace, para reabrir o Telha sem embaralhar tudo.
    public Dictionary<string, int> Homes { get; set; } = [];
    public int? TaskbarState { get; set; }
    public int? AppsLight { get; set; }
    public int? SystemLight { get; set; }
    public bool Overlay { get; set; } = true;
    /// Programs the person marked as game (true) or not a game (false), by path.
    public Dictionary<string, bool> Games { get; set; } = [];
    public bool Transparency { get; set; } = true;

    static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Telha");
    static readonly string FilePath = Path.Combine(Folder, "state.json");

    public static string LogPath => Path.Combine(Folder, "telha.log");
    public static readonly State Current = Load();

    static State Load()
    {
        Directory.CreateDirectory(Folder);
        try { return JsonSerializer.Deserialize<State>(File.ReadAllText(FilePath)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException) { return new(); }
    }

    public void Save()
    {
        File.WriteAllText(FilePath + ".tmp", JsonSerializer.Serialize(this));
        File.Move(FilePath + ".tmp", FilePath, true);
    }

    public static void Log(object what) => File.AppendAllText(LogPath, $"{DateTime.Now:s} {what}\n");
}
