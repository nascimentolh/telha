# Contribuir a Telha

[English](CONTRIBUTING.md) · [Português](CONTRIBUTING.pt-BR.md) · **Español**

Los reportes de errores, las ideas y el código son bienvenidos, en inglés, portugués o español.

## Reportar un error

Abre una [issue](https://github.com/nascimentolh/telha/issues) con:

- tu versión de Windows (`winver`) y cuántos monitores usas;
- qué hiciste, qué esperabas y qué pasó;
- el final de `%LOCALAPPDATA%\Telha\telha.log`, si existe.

Antes de adjuntar una captura, revisa lo que se ve **detrás** de las ventanas transparentes.

## Ejecutar y probar

```powershell
dotnet build -c Release
bin\Release\telha.exe --selftest   # lógica del mosaico, instantáneo
pwsh tests\e2e.ps1                 # de punta a punta, con ventanas falsas
pwsh tests\terminais.ps1           # con tus Windows Terminal abiertos; devuelve cada uno a su lugar
```

Los dos últimos usan tu escritorio y tu teclado de verdad. Cierra Telha, deja el PC quieto 15 segundos y espera cerca de un minuto. Se cancelan si el foco sale de las ventanas de prueba.

La variable `TELHA_SO` hace que Telha vea solo las ventanas cuyo título empieza con ese prefijo (o que tienen esa clase), sin tocar el resto. Así se aíslan las pruebas, y sirve para experimentar.

## Dónde está cada cosa

| Carpeta | Qué tiene |
|---|---|
| `App/` | Inicio, atajos y comandos, estado guardado, llamadas a Windows |
| `Tiling/` | Árbol del mosaico, espacios, foco, animación, pestañas, borde |
| `Hotkeys/` | Teclado y ratón globales |
| `Bar/` | Barra, bandeja, música, clima |
| `Menu/` | El menú que usan todos los demás |
| `Games/` | Detección de juegos, FPS, sensores y el panel |
| `Languages/` | Todos los textos, en los tres idiomas |
| `Network/`, `Sound/`, `Switcher/`, `Themes/` | Wi-Fi, sonido, Alt+Tab, temas |

Una carpeta por funcionalidad, sin capas. Para empezar, lee `Tiling/Tree.cs` (lógica pura, con prueba al final) y `App/Commands.cs`.

## Qué guía el proyecto

1. **Sin dependencias de terceros.** Solo .NET y las API de Windows.
2. **Devolver todo al salir.** Si tu código cambia algo en Windows o en la ventana de otro programa, tiene que deshacerlo en `Restore()` y en `--restore`, incluso después de una caída. Guarda el valor original en `State` antes de cambiarlo.
3. **Nunca bloquear el teclado.** El hook solo decide y encola; el trabajo ocurre en el hilo de la interfaz.
4. **Poco código.** El menor cambio que resuelve. Sin opciones para lo que nadie pidió.
5. **En la duda, como lo hace Omarchy.** Atajo nuevo: mira antes cuál usa.

## Enviar un cambio

- Un tema por pull request, explicando el problema que resuelve.
- `--selftest` y `tests\e2e.ps1` pasando. ¿Cambiaste el comportamiento de las ventanas? Agrega una comprobación.
- Comentarios y mensajes de commit nuevos en inglés, diciendo el porqué. Parte del código antiguo aún está comentada en portugués.
- Texto nuevo en pantalla: escríbelo en inglés dentro de `T("...")` y agrega las traducciones en `Languages/Text.cs`.

Buenas primeras contribuciones: varios monitores, otro idioma (`Languages/Text.cs`), sensores de GPU AMD e Intel (`Games/Gpu.cs`) y temas nuevos (`Themes/Theme.cs`).

Al contribuir, aceptas licenciar tu código bajo la [licencia MIT](LICENSE).
