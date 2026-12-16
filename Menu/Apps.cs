namespace Telha.Menu;

/// Todos os apps do Menu Iniciar (Win32 e Store), lidos da pasta virtual AppsFolder.
static class Apps
{
    public static IReadOnlyList<Item> All { get; private set; } = [];

    /// Relê em segundo plano; o launcher abre na hora com a lista anterior.
    public static void Refresh()
    {
        var t = new Thread(() =>
        {
            try
            {
                var list = new List<Item>();
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!;
                foreach (dynamic i in shell.NameSpace("shell:AppsFolder").Items())
                {
                    string name = i.Name, id = i.Path;
                    list.Add(new(name, "", () => App.Commands.Open("explorer.exe", $"shell:AppsFolder\\{id}")));
                }
                All = list.OrderBy(i => i.Text, StringComparer.CurrentCultureIgnoreCase).ToList();
            }
            catch (Exception e) { App.State.Log(e); }
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }
}
