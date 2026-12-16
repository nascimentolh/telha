using Microsoft.Win32;
using Telha.App;

namespace Telha.Themes;

/// Modo claro/escuro do Windows acompanhando o tema; o original volta ao sair.
static class WindowsMode
{
    const string Key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    static int Read(string name) => Registry.GetValue(Key, name, 1) as int? ?? 1;

    static void Write(int apps, int system)
    {
        if (Read("AppsUseLightTheme") == apps && Read("SystemUsesLightTheme") == system) return;
        Registry.SetValue(Key, "AppsUseLightTheme", apps, RegistryValueKind.DWord);
        Registry.SetValue(Key, "SystemUsesLightTheme", system, RegistryValueKind.DWord);
        // Avisa os apps abertos, em segundo plano para não esperar por app travado.
        Task.Run(() => Native.SendMessageTimeoutW(0xFFFF, 0x1A, 0, "ImmersiveColorSet", 2, 200, out _));
    }

    public static void Apply(Theme t)
    {
        if (State.Current.AppsLight == null)
        {
            (State.Current.AppsLight, State.Current.SystemLight) = (Read("AppsUseLightTheme"), Read("SystemUsesLightTheme"));
            State.Current.Save();
        }
        int light = t.IsLight ? 1 : 0;
        Write(light, light);
    }

    public static void Restore()
    {
        if (State.Current is not { AppsLight: { } apps, SystemLight: { } system }) return;
        Write(apps, system);
        (State.Current.AppsLight, State.Current.SystemLight) = (null, null);
        State.Current.Save();
    }
}
