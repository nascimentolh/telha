# Telha

**English** · [Português](README.pt-BR.md) · [Español](README.es.md)

An [Omarchy](https://omarchy.org)-style desktop for Windows 11: windows arrange themselves side by side, and almost everything happens from the keyboard.

> **Status:** experimental, newborn. It works, but expect rough edges.

![Alt+Tab with live thumbnails and each window's workspace](docs/alttab.png)

## The idea

People who use Omarchy, or read [Fabio Akita writing about it](https://akitaonrails.com/tags/omarchy/), want that: open a program and it lands in the right place, jump between workspaces with one key, one theme across everything. But not everyone can leave Windows.

Telha brings that experience into Windows, without switching systems and without gluing five tools together. It is a single program, written from scratch in C#/WPF on top of Windows' own APIs, with **no third-party packages**. When you quit, it puts windows, taskbar and colors back as they were.

The name: *telha* is Portuguese for roof tile.

```
 ┌───────────────┬───────┐
 │               │   2   │   Each new window splits
 │       1       ├───┬───┤   the focused one in half
 │               │ 3 │ 4 │   (dwindle, Hyprland's layout).
 └───────────────┴───┴───┘
```

## What it has

- **Automatic tiling** with gaps, animation, a border on the focused window and transparency on the others
- **10 workspaces** and a scratchpad, remembered when Telha restarts
- **Tabs:** several windows in the same spot, like Hyprland groups
- **Mouse:** `Super` + drag moves, with the right button it resizes
- **Bar:** workspaces with app icons, music, weather, tray, CPU and memory
- **Its own menus** for apps, Wi-Fi, sound (with per-app volume), themes and system
- **Its own Alt+Tab**, with live thumbnails from every workspace
- **Game mode** with a performance overlay
- **11 themes** from Omarchy, which also paint Windows Terminal and Windows' light/dark mode
- **English, Portuguese and Spanish**, following Windows or picked in the menu

![Sound menu](docs/som.png)

## Install

You need Windows 11 and the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/nascimentolh/telha
cd telha
dotnet build -c Release
bin\Release\telha.exe
```

To quit: `Super+Alt+Space` › **Quit Telha**. The same menu has the language and the option to start with Windows.

If it dies halfway and leaves windows hidden, this brings everything back:

```powershell
bin\Release\telha.exe --restore
```

## Games

When a game is in front, Telha steps aside: it does not tile, resize or decorate the game, hides the bar, turns off its mouse hook and does not let new windows pull you out of the match.

Games are recognized by the Steam, Epic, Xbox, Riot, GOG, EA and Ubisoft folders, and by the list Windows itself keeps. If it misses one, `Super+Ctrl+P` marks the program in front as a game, and Telha remembers.

The overlay shows FPS, frame time, 1% low, a frame graph, GPU, VRAM, CPU and RAM. `Super+Shift+P` turns it on and off.

- **Nothing is injected into the game.** The overlay is an ordinary window, and FPS comes from the events Windows itself emits (the method used by PresentMon).
- **FPS needs one permission.** Windows only shows those events to members of *Performance Log Users*. `Super+Alt+Space` › **Games** › **Allow the FPS counter** asks for administrator once; then sign out and back in. Everything else works without it.
- **GPU data is NVIDIA only** for now.
- In **exclusive fullscreen** the overlay may not show up. Use borderless mode.

## Shortcuts

`Super` is the Windows key. `Super+K` shows the full list.

| Shortcut | What it does |
|---|---|
| `Super+Enter` | Terminal |
| `Super+Space` | Open app |
| `Super+Alt+Space` | Telha menu |
| `Super+W` | Close window |
| `Super+arrows` | Move focus |
| `Super+Shift+arrows` | Swap windows |
| `Super+-` / `Super+=` | Move the split |
| `Super+J` | Toggle split direction |
| `Super+T` | Float / back to tiling |
| `Super+F` | Fullscreen |
| `Super+Alt+F` | Maximize, keeping the bar |
| `Super+1…0` | Go to workspace |
| `Super+Shift+1…0` | Move the window to a workspace |
| `Super+Shift+Alt+1…0` | Send the window without following it |
| `Super+Tab` | Next workspace |
| `Super+S` / `Super+Alt+S` | Scratchpad / send to it |
| `Super+A` | Group into tabs / ungroup |
| `Super+Alt+arrows` | Group with the neighbor |
| `Super+Shift+P` / `Super+Ctrl+P` | Performance overlay / treat as a game |
| `Super+Ctrl+W` / `Super+Ctrl+A` | Wi-Fi / sound |
| `Super+Ctrl+Shift+Space` | Themes |

To change a shortcut, edit [`App/Commands.cs`](App/Commands.cs) and rebuild.

## Known limits

- Only the main monitor is tiled; windows on the others are left alone.
- Programs running as administrator stay out, and shortcuts do not work while one of them has focus.
- `Super+L` always locks the screen: Windows does not give that key away.
- Hiding windows and switching the sound output rely on internal Windows interfaces, which an update may change.

## Privacy

Nothing is collected. The only internet access Telha makes by itself is to [wttr.in](https://wttr.in), every 30 minutes, for the weather; it guesses the city from your IP. Errors stay on your machine, in `%LOCALAPPDATA%\Telha\telha.log`.

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md).

## Credits and license

[MIT](LICENSE). Inspired by [Omarchy](https://github.com/basecamp/omarchy), the source of the shortcuts and theme palettes ([license notice](THIRD_PARTY.md)), and by [Hyprland](https://hypr.land). An independent project, not affiliated with them.
