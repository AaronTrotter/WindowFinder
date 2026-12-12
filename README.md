# WindowFinder

A tiny Windows tray app for finding lost windows and moving windows between monitors. Handy when a window opens off screen after you unplug a monitor, or when you'd rather click than remember `Win+Shift+Arrow`.

![The WindowFinder tray menu, with a lost window's submenu open](docs/menu.svg)

- One C# file, about 500 lines. Easy to read before you run it.
- No installer, no settings files, no network access, no telemetry.
- Builds with the C# compiler already on every Windows 10 and 11 PC. No SDK or Visual Studio needed.

## What it does

Click the tray icon (three small monitors) with either mouse button to see every open window with its app icon. Lost windows are marked **[lost, off screen]** and minimized ones **[minimized]**.

- **Click a window** to focus it. Minimized windows are restored, and lost windows are brought to the monitor you're working on.
- **Hover a window** for more:
  - **Bring here**: move it to the monitor you're working on (the one with the last window you used).
  - **Move to** Left / Middle / Right monitor. Names follow your layout in Windows display settings.
  - Focus, Maximize, Minimize, Restore, Center on its monitor.
- **Rescue lost windows** moves every off-screen window to the monitor you're working on.
- **Start with Windows** toggle.

Monitors are read fresh every time the menu opens, so plugging screens in or out just works.

![A window lost off the right-hand monitor being brought back to the middle one](docs/rescue.svg)

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl+Alt+Left / Right | Move the active window one monitor left / right |
| Ctrl+Alt+Up | Maximize / restore |
| Ctrl+Alt+Down | Minimize |
| Ctrl+Alt+Home | Rescue lost windows to this monitor |

If another app already uses one of these, WindowFinder tells you which in a tray notification and carries on without it.

## Install

**Download:** grab `WindowFinder.exe` from the [latest release](../../releases/latest). It is built from this source by GitHub Actions; the release lists its SHA-256 so you can check it. The exe is not code-signed, so Windows SmartScreen may warn the first time you run it (More info, then Run anyway).

**Or build it yourself:**

```
git clone https://github.com/AaronTrotter/WindowFinder.git
cd WindowFinder
build.cmd
```

Then, optionally:

- `install.cmd` starts WindowFinder with Windows (current user only) and runs it.
- `uninstall.cmd` stops it and removes it from startup.

The **Start with Windows** item in the tray menu does the same thing as these two scripts.

## Requirements

Windows 10 or 11 with .NET Framework 4.x (built in). Works with any number of monitors and mixed scaling (DPI).

## How it works

- Windows are listed with `EnumWindows`, keeping only what the taskbar would show (visible, titled, not a tool window, not on another virtual desktop).
- A window counts as lost when less than 100x50 pixels of it is inside any monitor's working area.
- A window-event hook remembers the last window you used, so "the monitor you're working on" still means your monitor after the tray menu steals focus.
- Moves keep the window's relative position, scaled to the new monitor and clamped inside it. Maximized windows stay maximized.

## License

[MIT](LICENSE)
