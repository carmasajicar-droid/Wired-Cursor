# Wired Cursor 0.3.29 beta

[Windows ZIP and releases](https://github.com/carmasajicar-droid/Wired-Cursor/releases)

<!-- REPO-STATS-BEGIN -->
[![All release downloads](https://img.shields.io/github/downloads/carmasajicar-droid/Wired-Cursor/total?label=Downloads&style=for-the-badge&color=bd152b)](https://github.com/carmasajicar-droid/Wired-Cursor/releases) [![Current beta downloads](https://img.shields.io/github/downloads/carmasajicar-droid/Wired-Cursor/v0.3.29-beta/total?label=Current%20beta&style=for-the-badge&color=bd152b)](https://github.com/carmasajicar-droid/Wired-Cursor/releases/tag/v0.3.29-beta)

![Repository views, 14 days](https://img.shields.io/badge/Views%20%2814d%29-30-444444?style=for-the-badge) ![Unique visitors, 14 days](https://img.shields.io/badge/Visitors%20%2814d%29-1-444444?style=for-the-badge)

<sub>Release asset downloads update automatically. Views and unique visitors: official GitHub Traffic, Dec 19, 2026 – Jan 1, 2027; snapshot Jan 2, 2027. Downloads are not unique people. [Owner traffic statistics](https://github.com/carmasajicar-droid/Wired-Cursor/graphs/traffic).</sub>
<!-- REPO-STATS-END -->

Portable Windows 10/11 desktop cursor companion. Black Smoke, Ink Cat and Smoke Spirit follow a laser dot. Plush Fox, Fire Fox (Gold, Coal, Gas) and Pixel Fire Fox follow a toy paw without a laser. Fox-specific trot, gallop and directional jumps now include head and ear movement. Fire Fox has distributed smoke and simulated heat shimmer; Pixel Fire Fox has pixelated smoke and trails. Ink Cat has downward-flowing ink and varied splatters; Smoke Spirit is formed from smoke without an opaque body.

## Preview

Actual renderer output from the 0.3.29 beta, featuring six updated effect skins on a synthetic background (detail 3× and actual size 1:1).

![Animated preview of Wired-Cursor](docs/media/demo.gif)

![Screenshot gallery of Wired-Cursor](docs/media/gallery.png)

## Run and exit

Extract the ZIP and run `WiredCursor.exe`. Requires .NET Framework 4.x; no installation or administrator rights required. Select skin, size and diagnostics in the tray. Left-click tray icon toggles pause. Right-click tray icon to exit; emergency shortcuts are Ctrl+Alt+Shift+Q and Ctrl+Alt+Shift+X. Normal input remains available; the ordinary Windows cursor may remain visible.

## Build

Run `./build.ps1` in Windows PowerShell; the executable will be built in `bin`.

## Beta limitations

Autonomous animation and effects checks passed. Heat shimmer is simulated without desktop capture. Smoke Spirit can be low contrast on dark backgrounds. Live mixed-refresh performance, visual transitions, and cursor visibility have not been fully verified. This is a preliminary release, not a stable build. Source license has not yet been specified.