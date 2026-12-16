using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Telha.App;

namespace Telha.Games;

/// Decides whether a window belongs to a game: what the person said, then what Windows itself recorded
/// (the Game Bar list), then the folders where stores install games.
static partial class GameDetector
{
    static readonly Dictionary<uint, (string Path, bool Game)> Cache = [];

    [GeneratedRegex(@"\\(steamapps\\common|XboxGames|Epic Games|Riot Games|GOG Galaxy\\Games|GOG Games|EA Games|Ubisoft Game Launcher\\games)\\", RegexOptions.IgnoreCase)]
    private static partial Regex StoreFolders();

    [GeneratedRegex(@"\\(Epic Games\\Launcher|Riot Games\\Riot Client|steamapps\\common\\wallpaper_engine)\\", RegexOptions.IgnoreCase)]
    private static partial Regex NotGames();

    public static bool IsGame(nint h)
    {
        if (Environment.GetEnvironmentVariable("TELHA_SO") is { } only && Native.Title(h).StartsWith(only + " game")) return true;   // tests
        return Look(h).Game;
    }

    public static string PathOf(nint h) => Look(h).Path;

    public static void Mark(nint h, bool game)
    {
        if (PathOf(h) is not { Length: > 0 } path) return;
        State.Current.Games[path] = game;
        State.Current.Save();
        Cache.Clear();
    }

    static (string Path, bool Game) Look(nint h)
    {
        Native.GetWindowThreadProcessId(h, out uint pid);
        if (Cache.TryGetValue(pid, out var known)) return known;
        if (Cache.Count > 300) Cache.Clear();   // process ids get reused
        var path = ProcessPath(pid);
        return Cache[pid] = (path, path != "" && Decide(path));
    }

    static bool Decide(string path) =>
        State.Current.Games.TryGetValue(path, out bool said) ? said : InStore(path) || KnownToWindows(path);

    static bool InStore(string path) => StoreFolders().IsMatch(path) && !NotGames().IsMatch(path);

    static bool KnownToWindows(string path)
    {
        using var store = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore\Children");
        return store?.GetSubKeyNames().Any(n =>
        {
            using var k = store.OpenSubKey(n);
            return path.Equals(k?.GetValue("MatchedExeFullPath") as string, StringComparison.OrdinalIgnoreCase);
        }) == true;
    }

    static string ProcessPath(uint pid)
    {
        nint p = Native.OpenProcess(0x1000, false, pid);   // limited query: also works on elevated processes
        if (p == 0) return "";
        var s = new StringBuilder(1024);
        int size = s.Capacity;
        bool ok = Native.QueryFullProcessImageNameW(p, 0, s, ref size);
        Native.CloseHandle(p);
        return ok ? s.ToString() : "";
    }

    public static void SelfTest()
    {
        if (!InStore(@"D:\SteamLibrary\steamapps\common\Game\game.exe") || InStore(@"C:\Riot Games\Riot Client\RiotClientServices.exe")
            || InStore(@"C:\Program Files\Google\Chrome\Application\chrome.exe")) throw new Exception("selftest: game folders");
    }
}
