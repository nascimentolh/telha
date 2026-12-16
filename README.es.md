# Telha

[English](README.md) · [Português](README.pt-BR.md) · **Español**

Un escritorio al estilo de [Omarchy](https://omarchy.org) para Windows 11: las ventanas se organizan solas, una al lado de la otra, y casi todo se hace desde el teclado.

> **Estado:** experimental, recién nacido. Funciona, pero espera asperezas.

![Alt+Tab con miniaturas en vivo y el espacio de cada ventana](docs/alttab.png)

## La idea

Quien usa Omarchy, o lee a [Fabio Akita escribiendo sobre él](https://akitaonrails.com/tags/omarchy/), quiere eso: abrir un programa y que caiga en su lugar, saltar entre espacios con una tecla, un solo tema en todo. Pero no todo el mundo puede dejar Windows.

Telha lleva esa experiencia dentro de Windows, sin cambiar de sistema y sin juntar cinco herramientas. Es un único programa, escrito desde cero en C#/WPF sobre las API del propio Windows, **sin ningún paquete de terceros**. Al salir, deja las ventanas, la barra de tareas y los colores como estaban.

El nombre: *telha* es teja en portugués, y *tile* en inglés.

```
 ┌───────────────┬───────┐
 │               │   2   │   Cada ventana nueva divide
 │       1       ├───┬───┤   por la mitad la enfocada
 │               │ 3 │ 4 │   (dwindle, como en Hyprland).
 └───────────────┴───┴───┘
```

## Qué tiene

- **Mosaico automático** con márgenes, animación, borde en la ventana enfocada y transparencia en las demás
- **10 espacios** y un scratchpad, recordados cuando Telha se reinicia
- **Pestañas:** varias ventanas en el mismo lugar, como los grupos de Hyprland
- **Ratón:** `Super` + arrastrar mueve, con el botón derecho redimensiona
- **Barra:** espacios con los iconos de las apps, música, clima, bandeja, CPU y memoria
- **Menús propios** para aplicaciones, Wi-Fi, sonido (con volumen por app), temas y sistema
- **Alt+Tab propio**, con miniaturas en vivo de todos los espacios
- **Modo juego** con panel de rendimiento
- **11 temas** de Omarchy, que también pintan Windows Terminal y el modo claro/oscuro de Windows
- **Inglés, portugués y español**, según Windows o elegido en el menú

![Menú de sonido](docs/som.png)

## Instalar

Necesitas Windows 11 y el [SDK de .NET 10](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/nascimentolh/telha
cd telha
dotnet build -c Release
bin\Release\telha.exe
```

Para salir: `Super+Alt+Espacio` › **Salir de Telha**. En el mismo menú están el idioma y la opción de iniciar con Windows.

Si muere a mitad de camino y deja ventanas ocultas, esto lo trae todo de vuelta:

```powershell
bin\Release\telha.exe --restore
```

## Juegos

Con un juego delante, Telha se aparta: no lo encaja, no lo redimensiona ni lo decora, oculta la barra, apaga su gancho de ratón y no deja que las ventanas nuevas te saquen de la partida.

Los juegos se reconocen por las carpetas de Steam, Epic, Xbox, Riot, GOG, EA y Ubisoft, y por la lista que mantiene el propio Windows. Si alguno se escapa, `Super+Ctrl+P` marca el programa de delante como juego, y Telha lo recuerda.

El panel muestra FPS, tiempo de fotograma, 1% más lento, gráfico de fotogramas, GPU, VRAM, CPU y RAM. `Super+Shift+P` lo activa y desactiva.

- **No se inyecta nada en el juego.** El panel es una ventana común, y los FPS vienen de los eventos que emite el propio Windows (el método de PresentMon).
- **Los FPS necesitan un permiso.** Windows solo muestra esos eventos a los miembros del grupo *Usuarios del registro de rendimiento*. `Super+Alt+Espacio` › **Juegos** › **Permitir el contador de FPS** pide administrador una vez; después, cierra sesión y vuelve a entrar. Lo demás funciona sin eso.
- **Datos de GPU solo en NVIDIA**, por ahora.
- En **pantalla completa exclusiva** el panel puede no aparecer. Usa el modo sin bordes.

## Atajos

`Super` es la tecla Windows. `Super+K` muestra la lista completa.

| Atajo | Qué hace |
|---|---|
| `Super+Enter` | Terminal |
| `Super+Espacio` | Abrir aplicación |
| `Super+Alt+Espacio` | Menú de Telha |
| `Super+W` | Cerrar ventana |
| `Super+flechas` | Cambiar el foco |
| `Super+Shift+flechas` | Intercambiar ventanas |
| `Super+-` / `Super+=` | Mover la división |
| `Super+J` | Cambiar la dirección de la división |
| `Super+T` | Flotar / volver al mosaico |
| `Super+F` | Pantalla completa |
| `Super+Alt+F` | Maximizar, manteniendo la barra |
| `Super+1…0` | Ir al espacio |
| `Super+Shift+1…0` | Llevar la ventana al espacio |
| `Super+Shift+Alt+1…0` | Enviar la ventana sin seguirla |
| `Super+Tab` | Espacio siguiente |
| `Super+S` / `Super+Alt+S` | Scratchpad / enviar a él |
| `Super+A` | Agrupar en pestañas / desagrupar |
| `Super+Alt+flechas` | Agrupar con la vecina |
| `Super+Shift+P` / `Super+Ctrl+P` | Panel de rendimiento / tratar como juego |
| `Super+Ctrl+W` / `Super+Ctrl+A` | Wi-Fi / sonido |
| `Super+Ctrl+Shift+Espacio` | Temas |

Para cambiar un atajo, edita [`App/Commands.cs`](App/Commands.cs) y recompila.

## Límites conocidos

- Solo se organiza el monitor principal; en los demás las ventanas quedan libres.
- Los programas abiertos como administrador quedan fuera, y los atajos no funcionan mientras uno de ellos tiene el foco.
- `Super+L` siempre bloquea la pantalla: Windows no cede esa tecla.
- Ocultar ventanas y cambiar la salida de sonido dependen de interfaces internas de Windows, que una actualización puede cambiar.

## Privacidad

No se recopila nada. El único acceso a internet que Telha hace por su cuenta es a [wttr.in](https://wttr.in), cada 30 minutos, para el clima; deduce la ciudad por tu IP. Los errores quedan en tu máquina, en `%LOCALAPPDATA%\Telha\telha.log`.

## Contribuir

Mira [CONTRIBUTING.es.md](CONTRIBUTING.es.md).

## Créditos y licencia

[MIT](LICENSE). Inspirado en [Omarchy](https://github.com/basecamp/omarchy), de donde vienen los atajos y las paletas de los temas ([aviso de licencia](THIRD_PARTY.md)), y en [Hyprland](https://hypr.land). Proyecto independiente, sin relación con ellos.
