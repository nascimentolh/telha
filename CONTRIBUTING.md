# Contributing to Telha

**English** · [Português](CONTRIBUTING.pt-BR.md) · [Español](CONTRIBUTING.es.md)

Bug reports, ideas and code are welcome, in English, Portuguese or Spanish.

## Reporting a bug

Open an [issue](https://github.com/nascimentolh/telha/issues) with:

- your Windows version (`winver`) and how many monitors you use;
- what you did, what you expected and what happened;
- the end of `%LOCALAPPDATA%\Telha\telha.log`, if it exists.

Before attaching a screenshot, check what shows **behind** the transparent windows.

## Running and testing

```powershell
dotnet build -c Release
bin\Release\telha.exe --selftest   # layout logic, instant
pwsh tests\e2e.ps1                 # end to end, with fake windows
pwsh tests\terminais.ps1           # with your open Windows Terminals; puts each one back
```

The last two use your real desktop and keyboard. Close Telha, leave the PC alone for 15 seconds and wait about a minute. They abort if focus leaves the test windows.

The `TELHA_SO` variable makes Telha see only windows whose title starts with that prefix (or that have that class) and leave the rest alone. That is how the tests isolate themselves, and it is handy for experimenting.

## Where things are

| Folder | What it has |
|---|---|
| `App/` | Startup, shortcuts and commands, saved state, Windows calls |
| `Tiling/` | Layout tree, workspaces, focus, animation, tabs, border |
| `Hotkeys/` | Global keyboard and mouse |
| `Bar/` | Bar, tray, music, weather |
| `Menu/` | The menu every other one uses |
| `Games/` | Game detection, FPS, sensors and the overlay |
| `Languages/` | Every text, in the three languages |
| `Network/`, `Sound/`, `Switcher/`, `Themes/` | Wi-Fi, sound, Alt+Tab, themes |

One folder per feature, no layers. To get started, read `Tiling/Tree.cs` (pure logic, with a test at the end) and `App/Commands.cs`.

## What guides the project

1. **No third-party dependencies.** Only .NET and the Windows APIs.
2. **Give everything back on exit.** If your code changes something in Windows or in another program's window, it has to undo it in `Restore()` and in `--restore`, even after a crash. Save the original value in `State` before changing it.
3. **Never block the keyboard.** The hook only decides and queues; the work happens on the UI thread.
4. **Little code.** The smallest change that solves it. No settings for what nobody asked for.
5. **When in doubt, do as Omarchy does.** New shortcut: check which one it uses first.

## Sending a change

- One subject per pull request, explaining the problem it solves.
- `--selftest` and `tests\e2e.ps1` passing. Changed window behavior? Add a check.
- New comments and commit messages in English, saying why. Part of the older code still has comments in Portuguese.
- New text on screen: write it in English inside `T("...")` and add the translations to `Languages/Text.cs`.

Good first contributions: multiple monitors, another language (`Languages/Text.cs`), AMD and Intel GPU sensors (`Games/Gpu.cs`) and new themes (`Themes/Theme.cs`).

By contributing, you agree to license your code under the [MIT license](LICENSE).
