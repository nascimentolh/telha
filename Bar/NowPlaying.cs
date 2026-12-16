using Windows.Media.Control;
using Telha.App;

namespace Telha.Bar;

/// Música tocando em qualquer app (Spotify, navegador...), pela API de mídia do Windows.
static class NowPlaying
{
    static GlobalSystemMediaTransportControlsSessionManager? _manager;

    static async Task<GlobalSystemMediaTransportControlsSession?> Session() =>
        (_manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetCurrentSession();

    public static async Task<(string Text, bool Playing)> Read()
    {
        try
        {
            if (await Session() is not { } s) return ("", false);
            var m = await s.TryGetMediaPropertiesAsync();
            bool playing = s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            return (string.IsNullOrEmpty(m.Artist) ? m.Title : $"{m.Artist} · {m.Title}", playing);
        }
        catch (Exception e) { State.Log(e.Message); return ("", false); }   // o app pode fechar no meio da leitura
    }

    public static async void Toggle()
    {
        try { if (await Session() is { } s) await s.TryTogglePlayPauseAsync(); }
        catch (Exception e) { State.Log(e.Message); }
    }
}
