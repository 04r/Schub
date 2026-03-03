# VisualBlend Pro

A Windows desktop app that shows a radial wheel overlay on a global hotkey. Launch apps, take screenshots, control volume and brightness, shut down, and more—all from a customizable radial menu. Runs in the system tray and is fully configurable via JSON.

![Windows](https://img.shields.io/badge/Windows-10%2F11-blue)
![.NET](https://img.shields.io/badge/.NET-6.0-purple)
![License](https://img.shields.io/badge/License-MIT-green)

## Features

- **Radial wheel overlay** — Blurred background, dynamic spokes, hub with logo
- **Actions** — Run apps, open URIs, volume/brightness sliders, shutdown/restart
- **In-wheel live editor** — Drag, resize, rename, recolor, add/delete actions; changes saved to config
- **Media bar** — Now Playing (title, artist, play/pause) when wheel is open
- **Custom sounds** — Open/close/click (WAV, MP3, OGG, FLAC, M4A)
- **Highly configurable** — Hotkey, wheel layout, hub, buttons, overlay, accent color—all via `actions.json`

## Prerequisites

- **Windows 10/11**
- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) (or newer)

## Quick Start

1. Clone the repo and open a terminal in the project folder:

```powershell
cd desktop-real-app\VisualBlendPro
dotnet run
```

2. Press **Ctrl + ;** to open/close the wheel.

3. Close the window to **hide to tray** (it keeps running). Use the tray icon → **Exit** to quit.

## Build & Publish

### Run from source

```powershell
cd desktop-real-app\VisualBlendPro
dotnet run
```

### Build release (single exe)

```powershell
cd desktop-real-app\VisualBlendPro
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Or use the helper script:

```powershell
cd desktop-real-app\VisualBlendPro
.\publish.ps1
```

Output: `bin\Release\...\win-x64\publish\` or `publish\win-x64\` (with script)

Copy `actions.json` next to the exe (or edit the one in the publish folder).

### Framework-dependent (smaller)

```powershell
dotnet publish -c Release -r win-x64 --self-contained false
```

Requires .NET 6 runtime installed on the target machine.

## Configuration

Edit `actions.json` (next to the exe or in `desktop-real-app\` when developing), then click **Reload config** in the app.

### Action types

| Type      | Description                    | Example `command`                          |
|-----------|--------------------------------|--------------------------------------------|
| `run`     | Launch app/command             | `notepad.exe`, `calc.exe`                  |
| `uri`     | Open URI                       | `ms-screenclip:` (Snip), `https://...`     |
| `volume`  | Volume slider widget           | `""`                                       |
| `brightness` | Brightness slider widget   | `""`                                       |
| `shutdown`| Power actions                  | `poweroff`, `restart`, `logoff`            |

### Minimal config

```json
{
  "actions": [
    { "label": "Notepad", "type": "run", "command": "notepad.exe" }
  ]
}
```

Full schema and options: see [CONFIG_DOCS.md](desktop-real-app/VisualBlendPro/CONFIG_DOCS.md).

## Project structure

```
kbds/
├── desktop-real-app/
│   ├── actions.json          # Config (copied to output)
│   └── VisualBlendPro/       # WPF app
│       ├── CONFIG_DOCS.md    # Full config reference
│       └── ...
├── index.html, app.js        # Browser prototype (optional)
└── README.md
```

## License

MIT — see [LICENSE](LICENSE).

---

**Note:** This app uses `RegisterHotKey` for the global shortcut. Some anti-cheat software may flag overlay/hotkey apps. Use at your own risk.
