using Telha.App;
using Telha.Menu;
using Windows.Devices.Enumeration;
using static Telha.Languages.Text;

namespace Telha.Sound;

/// Som no lugar da tela de Configurações do Windows.
static class SoundMenu
{
    static string Hint => T("Sound");

    public static async void Open(MenuWindow menu)
    {
        menu.Open(Hint, Volumes(menu));   // na hora; os dispositivos chegam em seguida
        await Refresh(menu);
    }

    static async Task Refresh(MenuWindow menu)
    {
        try
        {
            var items = new List<Item>();
            foreach (var flow in Enum.GetValues<Flow>())
            {
                if (Master(menu, flow) is { } master) items.Add(master);
                var current = CoreAudio.DefaultId(flow);
                foreach (var d in await DeviceInformation.FindAllAsync(flow == Flow.Output ? DeviceClass.AudioRender : DeviceClass.AudioCapture))
                {
                    if (!d.IsEnabled || EndpointId(d.Id) is not { } id) continue;
                    items.Add(new((id == current ? "  ● " : "  ○ ") + d.Name, id == current ? T("in use") : "",
                        async () => { CoreAudio.SetDefault(id); await Refresh(menu); }) { Stay = true });
                }
            }
            items.AddRange(Apps());
            items.Add(new(T("Windows sound settings"), "", () => Commands.Open("ms-settings:sound")));
            menu.Update(Hint, items);
        }
        catch (Exception e) { State.Log(e); }   // os volumes continuam na tela
    }

    static IReadOnlyList<Item> Volumes(MenuWindow menu) =>
        [.. Enum.GetValues<Flow>().Select(f => Master(menu, f)).OfType<Item>(), .. Apps()];

    static Item? Master(MenuWindow menu, Flow flow)
    {
        if (CoreAudio.Read(flow) is not { } now) return null;
        return new(flow == Flow.Output ? T("Volume") : T("Microphone"), now.Muted ? T("muted") : "",
            async () => { CoreAudio.ToggleMute(flow); await Refresh(menu); })
            { Stay = true, Level = new(now.Level, v => CoreAudio.SetLevel(flow, v)) };
    }

    static IEnumerable<Item> Apps() => CoreAudio.Apps().Select(a => new Item(a.Name, "", null) { Level = new(a.Level, a.Set) });

    /// \\?\SWD#MMDEVAPI#{0.0.0.00000000}.{guid}#{classe} -> {0.0.0.00000000}.{guid}
    static string? EndpointId(string deviceId) =>
        deviceId.Split('#') is { Length: >= 3 } p && p[1].Equals("MMDEVAPI", StringComparison.OrdinalIgnoreCase) ? p[2].ToLowerInvariant() : null;
}
