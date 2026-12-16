using System.Diagnostics;
using Telha.App;
using Telha.Menu;
using Windows.Devices.Radios;
using Windows.Devices.WiFi;
using Windows.Networking.Connectivity;
using Windows.Security.Credentials;

namespace Telha.Network;

/// Menu de Wi-Fi no lugar do painel do Windows.
static class Wifi
{
    const string Hint = "Wi-Fi";

    public static async void Open(MenuWindow menu)
    {
        menu.Open(Hint, [new("Procurando redes…", "", null)]);
        try
        {
            var adapter = (await WiFiAdapter.FindAllAdaptersAsync()).FirstOrDefault();
            if (adapter == null) { menu.Update(Hint, [new("Nenhum adaptador de Wi-Fi", "", null), WindowsSettings]); return; }
            var radio = (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == RadioKind.WiFi);
            if (radio is { State: not RadioState.On })
            {
                menu.Update(Hint, [new("Ligar Wi-Fi", "está desligado", () => Switch(menu, radio, RadioState.On)), WindowsSettings]);
                return;
            }
            menu.Update(Hint, await Items(menu, adapter, radio));   // o que o Windows já sabe, na hora
            await adapter.ScanAsync();
            menu.Update(Hint, await Items(menu, adapter, radio));
        }
        catch (Exception e)   // sem permissão de localização, adaptador ocupado, removido no meio...
        {
            State.Log(e);
            menu.Update(Hint, [new("Não deu para listar as redes", "o Windows pode exigir a localização ligada", null), WindowsSettings]);
        }
    }

    static Item WindowsSettings => new("Configurações de rede do Windows", "", () => Commands.Open("ms-settings:network"));

    static async Task<IReadOnlyList<Item>> Items(MenuWindow menu, WiFiAdapter adapter, Radio? radio)
    {
        var current = (await adapter.NetworkAdapter.GetConnectedProfileAsync())?.WlanConnectionProfileDetails?.GetConnectedSsid();
        var saved = NetworkInformation.GetConnectionProfiles().Where(p => p.IsWlanConnectionProfile)
            .Select(p => p.ProfileName).ToHashSet();

        var items = adapter.NetworkReport.AvailableNetworks.Where(n => n.Ssid != "")
            .GroupBy(n => n.Ssid).Select(g => g.MaxBy(n => n.NetworkRssiInDecibelMilliwatts)!)   // uma linha por rede, no melhor sinal
            .OrderByDescending(n => n.Ssid == current).ThenByDescending(n => saved.Contains(n.Ssid)).ThenByDescending(n => n.NetworkRssiInDecibelMilliwatts)
            .Select(n =>
            {
                bool open = n.SecuritySettings.NetworkAuthenticationType == NetworkAuthenticationType.Open80211;
                var (label, run) =
                    n.Ssid == current ? ("conectado", (Action?)null) :
                    saved.Contains(n.Ssid) ? ("salva", () => ConnectSaved(n.Ssid)) :
                    open ? ("aberta", () => Connect(menu, adapter, n, null)) :
                    ("pede senha", () => AskPassword(menu, adapter, n, $"Senha de {n.Ssid}"));
                return new Item(n.Ssid, $"{label}  {"▂▄▆█"[..Math.Clamp((int)n.SignalBars, 1, 4)],-4}", run);
            }).ToList();

        items.Add(new("Procurar de novo", "", () => Open(menu)));
        if (current != null) items.Add(new($"Desconectar de {current}", "", adapter.Disconnect));
        if (radio != null) items.Add(new("Desligar Wi-Fi", "", () => Switch(menu, radio, RadioState.Off)));
        items.Add(WindowsSettings);
        return items;
    }

    static void AskPassword(MenuWindow menu, WiFiAdapter adapter, WiFiAvailableNetwork n, string hint) =>
        menu.Prompt(hint, password => Connect(menu, adapter, n, password));

    static async void Connect(MenuWindow menu, WiFiAdapter adapter, WiFiAvailableNetwork n, string? password)
    {
        try
        {
            var r = password == null
                ? await adapter.ConnectAsync(n, WiFiReconnectionKind.Automatic)
                : await adapter.ConnectAsync(n, WiFiReconnectionKind.Automatic, new PasswordCredential { Password = password });
            if (r.ConnectionStatus == WiFiConnectionStatus.Success) return;
            if (r.ConnectionStatus == WiFiConnectionStatus.InvalidCredential) AskPassword(menu, adapter, n, $"Senha errada, tente de novo ({n.Ssid})");
            else Failed(menu, n.Ssid, r.ConnectionStatus.ToString());
        }
        catch (Exception e) { State.Log(e.Message); Failed(menu, n.Ssid, "erro"); }
    }

    static void Failed(MenuWindow menu, string ssid, string why) =>
        menu.Open("Wi-Fi falhou", [new($"Não conectou em {ssid}", why, null), new("Voltar", "", () => Open(menu))]);

    /// O perfil salvo já tem a senha.
    static void ConnectSaved(string ssid)
    {
        var p = new ProcessStartInfo("netsh.exe") { CreateNoWindow = true, UseShellExecute = false };
        foreach (var a in (string[])["wlan", "connect", $"name={ssid}"]) p.ArgumentList.Add(a);
        Process.Start(p)?.Dispose();
    }

    static async void Switch(MenuWindow menu, Radio radio, RadioState state)
    {
        try
        {
            await radio.SetStateAsync(state);
            if (state == RadioState.On) { await Task.Delay(1500); Open(menu); }
        }
        catch (Exception e) { State.Log(e.Message); }
    }
}
