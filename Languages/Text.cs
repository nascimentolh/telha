using System.Globalization;
using System.Text.RegularExpressions;
using Telha.App;

namespace Telha.Languages;

/// Every visible text. English is the key itself, so a missing translation shows up in English.
/// New language: add a column here and a line in All.
static class Text
{
    /// Code, own name and culture used when Windows is set to another language.
    public static readonly (string Code, string Name, string Culture)[] All =
        [("en", "English", "en-US"), ("pt", "Português", "pt-BR"), ("es", "Español", "es-ES")];

    static readonly Dictionary<string, (string Pt, string Es)> Table = new()
    {
        ["Terminal"] = ("Terminal", "Terminal"),
        ["Open app"] = ("Abrir aplicativo", "Abrir aplicación"),
        ["Telha menu"] = ("Menu do Telha", "Menú de Telha"),
        ["System menu"] = ("Menu do sistema", "Menú del sistema"),
        ["Keyboard shortcuts"] = ("Atalhos", "Atajos"),
        ["Browser"] = ("Navegador", "Navegador"),
        ["Files"] = ("Arquivos", "Archivos"),
        ["Close window"] = ("Fechar janela", "Cerrar ventana"),
        ["Float / back to tiling"] = ("Flutuar / voltar ao mosaico", "Flotar / volver al mosaico"),
        ["Fullscreen"] = ("Tela cheia", "Pantalla completa"),
        ["Maximize (keeps the bar)"] = ("Maximizar (a barra continua)", "Maximizar (la barra se queda)"),
        ["Toggle split direction"] = ("Trocar direção da divisão", "Cambiar dirección de la división"),
        ["Move split left"] = ("Divisória para a esquerda", "Mover división a la izquierda"),
        ["Move split right"] = ("Divisória para a direita", "Mover división a la derecha"),
        ["Move split up"] = ("Divisória para cima", "Mover división hacia arriba"),
        ["Move split down"] = ("Divisória para baixo", "Mover división hacia abajo"),
        ["Next workspace"] = ("Próximo espaço", "Espacio siguiente"),
        ["Previous workspace"] = ("Espaço anterior", "Espacio anterior"),
        ["Last used workspace"] = ("Último espaço usado", "Último espacio usado"),
        ["Show/hide scratchpad"] = ("Mostrar/esconder scratchpad", "Mostrar/ocultar scratchpad"),
        ["Send window to scratchpad"] = ("Mandar janela para o scratchpad", "Enviar ventana al scratchpad"),
        ["Group into tabs / ungroup"] = ("Agrupar em abas / desfazer grupo", "Agrupar en pestañas / desagrupar"),
        ["Next tab in group"] = ("Próxima aba do grupo", "Pestaña siguiente del grupo"),
        ["Previous tab in group"] = ("Aba anterior do grupo", "Pestaña anterior del grupo"),
        ["Show/hide bar"] = ("Mostrar/esconder barra", "Mostrar/ocultar barra"),
        ["Themes"] = ("Temas", "Temas"),
        ["Toggle transparency"] = ("Ligar/desligar transparência", "Activar/desactivar transparencia"),
        ["Toggle gaps"] = ("Ligar/desligar espaçamento", "Activar/desactivar márgenes"),
        ["Sound"] = ("Som", "Sonido"),
        ["Bluetooth"] = ("Bluetooth", "Bluetooth"),
        ["Wi-Fi"] = ("Wi-Fi", "Wi-Fi"),
        ["Task Manager"] = ("Gerenciador de Tarefas", "Administrador de tareas"),
        ["Lock"] = ("Bloquear", "Bloquear"),
        ["Focus window {0}"] = ("Focar janela {0}", "Enfocar ventana {0}"),
        ["Swap with window {0}"] = ("Trocar com a janela {0}", "Intercambiar con la ventana {0}"),
        ["Group with window {0}"] = ("Juntar em abas com a janela {0}", "Agrupar con la ventana {0}"),
        ["on the left"] = ("à esquerda", "a la izquierda"),
        ["on the right"] = ("à direita", "a la derecha"),
        ["above"] = ("acima", "de arriba"),
        ["below"] = ("abaixo", "de abajo"),
        ["Go to tab {0} in group"] = ("Ir para a aba {0} do grupo", "Ir a la pestaña {0} del grupo"),
        ["Go to workspace {0}"] = ("Ir para o espaço {0}", "Ir al espacio {0}"),
        ["Move window to workspace {0}"] = ("Levar janela ao espaço {0}", "Llevar ventana al espacio {0}"),
        ["Send window to workspace {0} and stay"] = ("Mandar janela ao espaço {0} sem ir junto", "Enviar ventana al espacio {0} sin seguirla"),
        ["Open…"] = ("Abrir…", "Abrir…"),
        ["Apps"] = ("Aplicativos", "Aplicaciones"),
        ["Windows taskbar"] = ("Barra do Windows", "Barra de Windows"),
        ["tray, notifications"] = ("bandeja, notificações", "bandeja, notificaciones"),
        ["Start with Windows"] = ("Iniciar com o Windows", "Iniciar con Windows"),
        ["on"] = ("ligado", "activado"),
        ["off"] = ("desligado", "desactivado"),
        ["Language"] = ("Idioma", "Idioma"),
        ["Same as Windows"] = ("O mesmo do Windows", "El mismo de Windows"),
        ["Windows settings"] = ("Configurações do Windows", "Configuración de Windows"),
        ["System"] = ("Sistema", "Sistema"),
        ["Quit Telha"] = ("Sair do Telha", "Salir de Telha"),
        ["puts Windows back as it was"] = ("volta o Windows ao normal", "deja Windows como estaba"),
        ["Sign out"] = ("Sair da conta", "Cerrar sesión"),
        ["Restart"] = ("Reiniciar", "Reiniciar"),
        ["Shut down"] = ("Desligar", "Apagar"),
        ["current"] = ("atual", "actual"),
        ["Switch window (all workspaces)"] = ("Trocar de janela (todos os espaços)", "Cambiar de ventana (todos los espacios)"),
        ["Move window"] = ("Mover janela", "Mover ventana"),
        ["Resize window"] = ("Redimensionar janela", "Redimensionar ventana"),
        ["Switch workspace"] = ("Trocar de espaço", "Cambiar de espacio"),
        ["drag"] = ("arrastar", "arrastrar"),
        ["right-button drag"] = ("arrastar com o botão direito", "arrastrar con el botón derecho"),
        ["mouse wheel"] = ("roda do mouse", "rueda del ratón"),
        ["Space"] = ("Espaço", "Espacio"),
        ["Looking for networks…"] = ("Procurando redes…", "Buscando redes…"),
        ["No Wi-Fi adapter"] = ("Nenhum adaptador de Wi-Fi", "Ningún adaptador de Wi-Fi"),
        ["Turn Wi-Fi on"] = ("Ligar Wi-Fi", "Activar Wi-Fi"),
        ["Turn Wi-Fi off"] = ("Desligar Wi-Fi", "Desactivar Wi-Fi"),
        ["it is off"] = ("está desligado", "está desactivado"),
        ["Could not list networks"] = ("Não deu para listar as redes", "No se pudieron listar las redes"),
        ["Windows may require location to be on"] = ("o Windows pode exigir a localização ligada", "Windows puede exigir la ubicación activada"),
        ["Windows network settings"] = ("Configurações de rede do Windows", "Configuración de red de Windows"),
        ["connected"] = ("conectado", "conectado"),
        ["saved"] = ("salva", "guardada"),
        ["open"] = ("aberta", "abierta"),
        ["needs password"] = ("pede senha", "pide contraseña"),
        ["Password for {0}"] = ("Senha de {0}", "Contraseña de {0}"),
        ["Scan again"] = ("Procurar de novo", "Buscar de nuevo"),
        ["Disconnect from {0}"] = ("Desconectar de {0}", "Desconectar de {0}"),
        ["Wrong password, try again ({0})"] = ("Senha errada, tente de novo ({0})", "Contraseña incorrecta, inténtalo de nuevo ({0})"),
        ["error"] = ("erro", "error"),
        ["Wi-Fi failed"] = ("Wi-Fi falhou", "Falló el Wi-Fi"),
        ["Could not connect to {0}"] = ("Não conectou em {0}", "No se pudo conectar a {0}"),
        ["Back"] = ("Voltar", "Volver"),
        ["in use"] = ("em uso", "en uso"),
        ["Windows sound settings"] = ("Configurações de som do Windows", "Configuración de sonido de Windows"),
        ["Volume"] = ("Volume", "Volumen"),
        ["Microphone"] = ("Microfone", "Micrófono"),
        ["muted"] = ("mudo", "silenciado"),
        ["System sounds"] = ("Sons do sistema", "Sonidos del sistema"),
        ["click to pause"] = ("clique pausa", "clic para pausar"),
        ["click to play"] = ("clique toca", "clic para reproducir"),
        ["wheel: adjust, right click: mute"] = ("roda: ajusta, botão direito: mudo", "rueda: ajustar, clic derecho: silenciar"),
        ["Tray icons (right click: Windows taskbar)"] = ("Ícones da bandeja (botão direito: barra do Windows)", "Iconos de la bandeja (clic derecho: barra de Windows)"),
        ["Network"] = ("Rede", "Red"),
        ["Memory in use"] = ("Memória em uso", "Memoria en uso"),
        ["Games"] = ("Jogos", "Juegos"),
        ["overlay, FPS"] = ("painel, FPS", "panel, FPS"),
        ["Performance overlay"] = ("Painel de desempenho", "Panel de rendimiento"),
        ["Performance overlay in games"] = ("Painel de desempenho nos jogos", "Panel de rendimiento en los juegos"),
        ["Show the overlay now"] = ("Mostrar o painel agora", "Mostrar el panel ahora"),
        ["Treat this app as a game / stop"] = ("Tratar este app como jogo / parar", "Tratar esta app como juego / dejar de hacerlo"),
        ["Treat {0} as a game"] = ("Tratar {0} como jogo", "Tratar {0} como juego"),
        ["{0} is not a game"] = ("{0} não é um jogo", "{0} no es un juego"),
        ["FPS counter"] = ("Contador de FPS", "Contador de FPS"),
        ["Allow the FPS counter"] = ("Permitir o contador de FPS", "Permitir el contador de FPS"),
        ["asks for administrator once"] = ("pede administrador uma vez", "pide administrador una vez"),
        ["needs permission (Games menu)"] = ("precisa de permissão (menu Jogos)", "necesita permiso (menú Juegos)"),
        ["Done. Sign out and back in to finish"] = ("Pronto. Saia da conta e entre de novo para concluir", "Listo. Cierra sesión y vuelve a entrar para terminar"),
        ["Permission not granted"] = ("Permissão não concedida", "Permiso no concedido"),
    };

    public static event Action? Changed;

    /// Chosen in the menu, or the Windows display language, or English.
    public static string Code { get; private set; } = Resolve();
    public static CultureInfo Culture { get; private set; } = CultureOf(Code);

    static string Resolve()
    {
        var wanted = State.Current.Language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return All.Any(l => l.Code == wanted) ? wanted : "en";
    }

    /// Keeps the regional variant of the user (en-GB, es-MX) when it is the same language.
    static CultureInfo CultureOf(string code) =>
        CultureInfo.CurrentCulture.TwoLetterISOLanguageName == code ? CultureInfo.CurrentCulture : new(All.First(l => l.Code == code).Culture);

    /// null follows Windows.
    public static void Use(string? code)
    {
        State.Current.Language = code;
        State.Current.Save();
        Code = Resolve();
        Culture = CultureOf(Code);
        Changed?.Invoke();
    }

    public static string T(string english, params object[] args)
    {
        var text = !Table.TryGetValue(english, out var t) ? english : Code switch { "pt" => t.Pt, "es" => t.Es, _ => english };
        return args.Length == 0 ? text : string.Format(text, args);
    }

    public static void SelfTest()
    {
        static string Slots(string s) => string.Concat(Regex.Matches(s, @"\{\d\}").Select(m => m.Value).Order());
        foreach (var (en, (pt, es)) in Table)
            if (pt == "" || es == "" || Slots(pt) != Slots(en) || Slots(es) != Slots(en)) throw new Exception("selftest: translation of " + en);
    }
}
