# Wired Cursor 0.3.17 — Black Smoke

[Windows (ZIP) — releases](https://github.com/carmasajicar-droid/Wired-Cursor/releases)

Portable Windows 10/11 desktop cursor utility with animated original cat skins. A laser pointer draws a subtle red beam and the kitten plays with the dot. In 0.3.17 the beam appears in irregular patches separated by transparent gaps; the pointer body stays in the work area, and the smoke trail is reduced.

## Run and exit

1. Extract the Windows ZIP and run `WiredCursor.exe`. Requires .NET Framework 4.x; no administrator rights or installation required.
2. Use the tray icon to select a skin, size, edge and other settings. Black Smoke is a black silhouette with yellow eyes; left/right click, middle click and scrolling have distinct reactions.
3. Right-click the tray icon to exit or use **Ctrl+Alt+Shift+Q**. **Ctrl+Alt+Shift+X** is the emergency cursor restore shortcut.

The overlay is intended to leave normal Windows input available. In some contexts the system cursor can still be visible. Multi-monitor and DPI positioning have been checked in isolated scenarios; full live desktop coverage remains to be verified. This is a preliminary release.

## Build from source

Run `./build.ps1` in Windows PowerShell with .NET Framework 4.x. The executable is built in `bin`.

Source license has not yet been specified.