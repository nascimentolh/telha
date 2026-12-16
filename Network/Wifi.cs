using System.Diagnostics;
using Telha.App;
using Telha.Menu;
using Windows.Devices.Radios;
using Windows.Devices.WiFi;
using Windows.Networking.Connectivity;
using Windows.Security.Credentials;
using static Telha.Languages.Text;

namespace Telha.Network;

/// Menu de Wi-Fi no lugar do painel do Windows.
static class Wifi
{
    const string Hint = "Wi-Fi";

    public static async void Open(MenuWindow menu)
    {
        menu.Open(Hint, [new(T("Looking for networks…"), "", null)]);
        try
        {
            var adapter = (await WiFiAdapter.FindAllAdaptersAsync()).FirstOrDefault();
            if (adapter == null) { menu.Update(Hint, [new(T("No Wi-Fi adapter"), "", null), WindowsSettings]); return; }
            var radio = (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == RadioKind.WiFi);
            if (radio is { State: not RadioState.On })
            {
                menu.Update(Hint, [new(T("Turn Wi-Fi on"), T("it is off"), () => Switch(menu, radio, RadioState.On)), WindowsSettings]);
                return;
            }
            menu.Update(Hint, await Items(menu, adapter, radio));   // o que o Windows já sabe, na hora
            await adapter.ScanAsync();
            menu.Update(Hint, await Items(menu, adapter, radio));
        }
        catch (Exception e)   // sem permissão de localização, adaptador ocupado, removido no meio...
        {
            State.Log(e);
            menu.Update(Hint, [new(T("Could not list networks"), T("Windows may require location to be on"), null), WindowsSettings]);
        }
    }

    static Item WindowsSettings => new(T("Windows network settings"), "", () => Commands.Open("ms-settings:network"));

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
                    n.Ssid == current ? (T("connected"), (Action?)null) :
                    saved.Contains(n.Ssid) ? (T("saved"), () => ConnectSaved(n.Ssid)) :
                    open ? (T("open"), () => Connect(menu, adapter, n, null)) :
                    (T("needs password"), () => AskPassword(menu, adapter, n, T("Password for {0}", n.Ssid)));
                return new Item(n.Ssid, $"{label}  {"▂▄▆█"[..Math.Clamp((int)n.SignalBars, 1, 4)],-4}", run);
            }).ToList();

        items.Add(new(T("Scan again"), "", () => Open(menu)));
        if (current != null) items.Add(new(T("Disconnect from {0}", current), "", adapter.Disconnect));
        if (radio != null) items.Add(new(T("Turn Wi-Fi off"), "", () => Switch(menu, radio, RadioState.Off)));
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
            if (r.ConnectionStatus == WiFiConnectionStatus.InvalidCredential) AskPassword(menu, adapter, n, T("Wrong password, try again ({0})", n.Ssid));
            else Failed(menu, n.Ssid, r.ConnectionStatus.ToString());
        }
        catch (Exception e) { State.Log(e.Message); Failed(menu, n.Ssid, T("error")); }
    }

    static void Failed(MenuWindow menu, string ssid, string why) =>
        menu.Open(T("Wi-Fi failed"), [new(T("Could not connect to {0}", ssid), why, null), new(T("Back"), "", () => Open(menu))]);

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
