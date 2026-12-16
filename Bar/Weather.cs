using System.Net.Http;

namespace Telha.Bar;

/// Temperatura local pelo wttr.in, que deduz a cidade pelo IP.
static class Weather
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    /// null se não deu (sem rede, serviço fora): a barra só não mostra.
    public static async Task<(string Temperature, string Detail)?> Read()
    {
        try
        {
            var parts = (await Http.GetStringAsync($"https://wttr.in/?format=%t|%C|%l&lang={Languages.Text.Code}&m")).Trim().Split('|');
            return parts.Length == 3 && parts[0].EndsWith("°C") ? (parts[0].TrimStart('+'), $"{parts[1]}, {parts[2]}") : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return null; }
    }
}
