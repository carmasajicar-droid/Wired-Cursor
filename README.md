# Wired Cursor 0.3.26 beta

[Windows ZIP and releases](https://github.com/carmasajicar-droid/Wired-Cursor/releases)

Portable Windows 10/11 desktop cursor companion. Black Smoke, Ink Cat and Smoke Spirit follow a laser dot. Plush Fox, Fire Fox (Gold, Coal, Gas) and Pixel Fire Fox follow a toy paw without a laser. This beta adds fox-specific trot, gallop, directional jumps and foot-contact trails.

## Preview

Actual renderer output from the 0.3.26 beta, shown on a synthetic desktop. Enlarged detail views illustrate the cursor effects; they are not the default cursor size.

![Animated preview of Wired-Cursor](docs/media/demo.gif)

![Screenshot gallery of Wired-Cursor](docs/media/gallery.png)

## Run and exit

Extract the ZIP and run `WiredCursor.exe`. Requires .NET Framework 4.x; no installation or administrator rights required. Select skin, size and diagnostics in the tray. Left-click tray icon toggles pause. Right-click tray icon to exit; emergency shortcuts are Ctrl+Alt+Shift+Q and Ctrl+Alt+Shift+X. Normal input remains available; the ordinary Windows cursor may remain visible.

## Build

Run `./build.ps1` in Windows PowerShell; the executable will be built in `bin`.

## Beta limitations

Autonomous animation checks passed. Live mixed-refresh performance, occasional visual stretching during movement, and cursor visibility have not been fully verified. This is a preliminary release, not a stable build. Source license has not yet been specified.