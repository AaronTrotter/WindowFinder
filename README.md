# WindowFinder

A small Windows tray app for finding lost windows and moving them between monitors, without needing the Windows key.

## What it does

Click the tray icon (three small monitors) with either mouse button to list every open window, with its app icon. Lost windows are marked `[lost, off screen]` and minimized ones `[minimized]`.

- **Click a window** to focus it. Minimized windows are restored, and lost windows are brought to the monitor you're working on.
- **Hover a window** for:
  - **Bring here**: move it to the monitor you're working on (the one holding the last window you used).
  - Move to Left / Middle / Right monitor (names follow your monitor layout in Windows display settings).
  - Focus, Maximize, Minimize, Restore, Center on its monitor.
- **Rescue lost windows** moves every off-screen window to the monitor you're working on.
- **Start with Windows** toggle.

Monitors are read fresh every time the menu opens, so adding or removing screens just works.

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+Alt+Left / Right | Move the active window one monitor left / right |
| Ctrl+Alt+Up | Maximize / restore |
| Ctrl+Alt+Down | Minimize |
| Ctrl+Alt+Home | Rescue lost windows to this monitor |

If another app already owns a shortcut, a tray notification says which.

## Build

One C# file, built with the compiler that ships with Windows (.NET Framework 4.x), no SDK needed:

```
build.cmd
```

It stops a running copy, rebuilds `WindowFinder.exe` and starts it again.

## Install

`install.cmd` adds WindowFinder to your startup programs (`HKCU\...\Run`) and starts it. It assumes the app lives in `H:\Software\WindowFinder`; edit the path if yours is elsewhere.
