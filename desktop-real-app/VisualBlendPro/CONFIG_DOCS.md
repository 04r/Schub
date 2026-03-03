# VisualBlend Pro -- Configuration Reference

Everything in VisualBlend Pro is configurable through a single JSON file: **`actions.json`**
located next to the executable. Every field is optional -- omit anything and the default kicks in.

---

## Quick Start

Minimal config that just opens Notepad with `Ctrl + ;`:

```json
{
  "actions": [
    { "label": "Notepad", "type": "run", "command": "notepad.exe" }
  ]
}
```

That's it. Everything else uses sensible defaults.

---

## Full Schema

### Top Level

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `hotkey` | object | see below | Global keyboard shortcut to toggle the wheel |
| `wheel` | object | see below | Wheel layout: radius, spokes, max items |
| `hub` | object | see below | Center hub: size, logo, ESC label |
| `button` | object | see below | Default button styling for all actions |
| `widget` | object | see below | Volume/brightness widget styling |
| `mediaBar` | object | see below | Now-playing media bar |
| `overlay` | object | see below | Background blur, scrim, animation |
| `soundConfig` | object | see below | Sound effects settings |
| `accentColor` | string | `"#A1A1AA"` | Global accent color (hex) |
| `actions` | array | `[]` | List of wheel actions |

Backward-compatible aliases (still work, but nested objects take priority):

| Key | Alias for |
|-----|-----------|
| `sound` | `soundConfig.enabled` |
| `soundStyle` | `soundConfig.style` |
| `blurRadius` | `overlay.blurRadius` |
| `scrimOpacity` | `overlay.scrimOpacity` |
| `animSpeed` | `overlay.animSpeed` |

---

### `hotkey`

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `modifiers` | string[] | `["Ctrl"]` | Modifier keys: `"Ctrl"`, `"Alt"`, `"Shift"`, `"Win"` |
| `key` | string | `"OemSemicolon"` | Key name (WPF `Key` enum name, e.g. `"E"`, `"F1"`, `"OemSemicolon"`) |

Common key names: `A`-`Z`, `D0`-`D9`, `F1`-`F12`, `Space`, `Tab`, `OemSemicolon` (`;`),
`OemComma` (`,`), `OemPeriod` (`.`), `OemQuestion` (`/`), `OemMinus` (`-`), `OemPlus` (`=`),
`OemTilde` (`` ` ``), `OemOpenBrackets` (`[`), `OemCloseBrackets` (`]`).

Example -- Alt + E:
```json
"hotkey": { "modifiers": ["Alt"], "key": "E" }
```

---

### `wheel`

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `radius` | int | `170` | Distance from center to each button (px) |
| `maxActions` | int | `12` | Max number of actions shown on the wheel |
| `spokeColor` | string | `"#FFFFFF30"` | Color of the connecting lines (hex with alpha) |
| `spokeWidth` | number | `1` | Spoke line thickness |
| `spokeDash` | number[] | `[4, 3]` | Dash pattern for spokes. `[]` = solid line |
| `size` | int | `420` | (legacy) Unused but kept for compatibility |
| `title` | string | `"VisualBlend Pro"` | App title |

---

### `hub`

The circular center piece of the wheel.

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `radius` | int | `44` | Hub circle radius (px) |
| `background` | string | `"#F00D0D0F"` | Hub background color |
| `borderColor` | string | `"#2A2A2E"` | Hub border color |
| `borderWidth` | number | `1.5` | Hub border thickness |
| `showLogo` | bool | `true` | Show the radial logo inside the hub |
| `showEscLabel` | bool | `true` | Show "ESC" text below the logo |

---

### `button`

Default style for all action buttons on the wheel. Individual actions can override these.

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `width` | number | `150` | Button width (px) |
| `height` | number | `38` | Button height (px) |
| `fontSize` | number | `12` | Text size |
| `fontFamily` | string | `"Segoe UI"` | Font family name |
| `background` | string | `"#E8121214"` | Button fill color |
| `foreground` | string | `"#A1A1AA"` | Text color |
| `borderColor` | string | `"#2A2A2E"` | Border color |
| `cornerRadius` | number | `10` | Border radius |
| `hoverBackground` | string | `"#1E1E22"` | Background on mouse hover |
| `hoverForeground` | string | `"#FAFAFA"` | Text color on hover |
| `hoverBorderColor` | string | `"#3F3F46"` | Border on hover |
| `pressBackground` | string | `"#28282E"` | Background when clicked |

---

### `widget`

Style for interactive widgets (volume / brightness sliders).

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `width` | number | `170` | Widget container width |
| `height` | number | `52` | Widget container height |
| `barWidth` | number | `140` | Progress bar width inside widget |
| `barColor` | string | `"#A1A1AA"` | Filled portion color |
| `barBackground` | string | `"#FFFFFF30"` | Bar track background |
| `volumeStep` | int | `2` | % change per scroll tick (volume) |
| `brightnessStep` | int | `5` | % change per scroll tick (brightness) |

---

### `mediaBar`

The now-playing media display shown on the wheel overlay.

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `enabled` | bool | `true` | Show the media bar |
| `position` | string | `"top"` | Position: `"top"`, `"bottom"`, `"left"`, `"right"` |
| `marginX` | int | `0` | Horizontal offset from edge |
| `marginY` | int | `32` | Vertical offset from edge |
| `background` | string | `"#E8101012"` | Bar background |
| `borderColor` | string | `"#2A2A2E"` | Bar border color |
| `cornerRadius` | number | `12` | Bar corner radius |
| `titleFontSize` | number | `12` | Song title text size |
| `artistFontSize` | number | `10` | Artist text size |
| `showArtist` | bool | `true` | Show artist name |
| `showTime` | bool | `true` | Show time display (`1:23 / 3:45`) |
| `showPlayPause` | bool | `true` | Show play/pause button |
| `maxWidth` | int | `400` | Max width of the bar |
| `titleColor` | string | `"#D4D4D8"` | Title text color |
| `artistColor` | string | `"#52525B"` | Artist text color |
| `timeColor` | string | `"#52525B"` | Time text color |

---

### `overlay`

Controls the fullscreen overlay effect behind the wheel.

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `blurRadius` | int | `32` | Background blur strength (0 = no blur) |
| `scrimOpacity` | int | `65` | Dark overlay opacity (0-100) |
| `scrimColor` | string | `"#000000"` | Scrim tint color |
| `animSpeed` | string | `"Normal"` | `"Fast"`, `"Normal"`, or `"Slow"` |
| `openDurationMs` | int | `260` | Base open animation duration (ms) |
| `closeDurationMs` | int | `150` | Base close animation duration (ms) |

---

### `soundConfig`

| Key | Type | Default | Description |
|-----|------|---------|-------------|
| `enabled` | bool | `true` | Enable/disable all sound effects |
| `style` | string | `"Soft"` | Sound theme: `"Soft"`, `"Click"`, `"Retro"`, `"Minimal"`, `"Custom"` |

For `"Custom"`, place WAV/MP3/OGG/FLAC/M4A files in the `sounds/` folder next to the exe:
- `sounds/open.wav` -- played when wheel opens
- `sounds/close.wav` -- played when wheel closes
- `sounds/click.wav` -- played when an action is clicked

Non-WAV files are auto-converted on import.

---

### `actions[]`

Each action defines one button on the wheel.

| Key | Type | Required | Default | Description |
|-----|------|----------|---------|-------------|
| `label` | string | yes | `""` | Button text |
| `type` | string | no | `"run"` | Action type (see below) |
| `command` | string | no | `""` | What to execute |
| `icon` | string | no | none | Emoji/symbol prepended to label (e.g. `"🎵"`) |
| `color` | string | no | uses `button.background` | Override background color for this button |
| `width` | number | no | uses `button.width` | Override width for this button |
| `height` | number | no | uses `button.height` | Override height for this button |
| `fontSize` | number | no | uses `button.fontSize` | Override font size for this button |

#### Action Types

| Type | Description | `command` value |
|------|-------------|----------------|
| `run` | Launch a program | Executable path, e.g. `"notepad.exe"`, `"calc.exe"`. Supports `%ENV%` variables. |
| `uri` | Open a URL or protocol URI | `"https://youtube.com"`, `"spotify:"`, `"ms-settings:sound"`, `"ms-screenclip:"` |
| `shutdown` | Power action | `"poweroff"`, `"restart"`, `"logoff"` |
| `volume` | Interactive volume widget | Leave empty (`""`) |
| `brightness` | Interactive brightness widget | Leave empty (`""`) |

---

## Colors

All color values use hex strings. Supported formats:
- `"#RRGGBB"` -- e.g. `"#FF0000"` for red
- `"#AARRGGBB"` -- e.g. `"#80FF0000"` for 50% transparent red
- Named colors -- `"Red"`, `"White"`, `"Transparent"`, etc.

---

## Examples

### Minimal (3 buttons)

```json
{
  "actions": [
    { "label": "Notepad", "type": "run", "command": "notepad.exe" },
    { "label": "Screenshot", "type": "uri", "command": "ms-screenclip:" },
    { "label": "Shutdown", "type": "shutdown", "command": "poweroff" }
  ]
}
```

### Gamer Setup

```json
{
  "hotkey": { "modifiers": ["Alt"], "key": "G" },
  "overlay": { "blurRadius": 20, "scrimOpacity": 80, "animSpeed": "Fast" },
  "soundConfig": { "style": "Click" },
  "wheel": { "radius": 200, "spokeColor": "#FF606060" },
  "button": {
    "width": 160, "height": 42,
    "background": "#E8101020", "foreground": "#60A5FA",
    "hoverBackground": "#1A1A2E", "hoverForeground": "#93C5FD"
  },
  "hub": { "radius": 50, "background": "#F0080818" },
  "actions": [
    { "label": "Discord", "icon": "💬", "type": "run", "command": "%LOCALAPPDATA%\\Discord\\Update.exe --processStart Discord.exe" },
    { "label": "Screenshot", "icon": "📸", "type": "uri", "command": "ms-screenclip:" },
    { "label": "Game Bar", "icon": "🎮", "type": "uri", "command": "ms-gamebar:" },
    { "label": "Task Manager", "icon": "📊", "type": "run", "command": "taskmgr.exe" },
    { "label": "Volume", "type": "volume", "command": "" },
    { "label": "Restart", "icon": "🔄", "type": "shutdown", "command": "restart" }
  ]
}
```

### Streamer / Media

```json
{
  "hotkey": { "modifiers": ["Ctrl", "Shift"], "key": "Space" },
  "overlay": { "blurRadius": 40, "scrimOpacity": 70, "scrimColor": "#0A0A0F" },
  "soundConfig": { "style": "Minimal" },
  "mediaBar": {
    "position": "bottom",
    "marginY": 48,
    "background": "#F0080810",
    "cornerRadius": 16,
    "titleFontSize": 14,
    "maxWidth": 500
  },
  "button": { "cornerRadius": 14, "fontSize": 13 },
  "widget": { "volumeStep": 5, "brightnessStep": 10, "barColor": "#F472B6" },
  "actions": [
    { "label": "Spotify", "icon": "🎵", "type": "uri", "command": "spotify:" },
    { "label": "YouTube", "icon": "▶", "type": "uri", "command": "https://youtube.com" },
    { "label": "OBS", "icon": "🔴", "type": "run", "command": "obs64.exe" },
    { "label": "Volume", "type": "volume", "command": "" },
    { "label": "Brightness", "type": "brightness", "command": "" },
    { "label": "Sound Settings", "icon": "⚙", "type": "uri", "command": "ms-settings:sound" }
  ]
}
```

### Productivity Power User

```json
{
  "hotkey": { "modifiers": ["Ctrl"], "key": "OemSemicolon" },
  "overlay": { "blurRadius": 24, "scrimOpacity": 50, "animSpeed": "Fast" },
  "soundConfig": { "enabled": false },
  "mediaBar": { "enabled": false },
  "wheel": { "radius": 190, "maxActions": 8, "spokeWidth": 0.5, "spokeDash": [] },
  "hub": { "showLogo": false, "showEscLabel": true, "radius": 36 },
  "button": {
    "width": 140, "height": 34, "fontSize": 11,
    "background": "#E8181818", "foreground": "#D4D4D8",
    "cornerRadius": 8
  },
  "actions": [
    { "label": "Terminal", "type": "run", "command": "wt.exe" },
    { "label": "VS Code", "type": "run", "command": "code" },
    { "label": "Explorer", "type": "run", "command": "explorer.exe" },
    { "label": "Notepad", "type": "run", "command": "notepad.exe" },
    { "label": "Calc", "type": "run", "command": "calc.exe" },
    { "label": "Settings", "type": "uri", "command": "ms-settings:" },
    { "label": "Screenshot", "type": "uri", "command": "ms-screenclip:" },
    { "label": "Shutdown", "type": "shutdown", "command": "poweroff" }
  ]
}
```

### Aesthetic / Custom Colors per Button

```json
{
  "hotkey": { "modifiers": ["Alt"], "key": "Space" },
  "overlay": { "blurRadius": 50, "scrimOpacity": 75, "scrimColor": "#0F0014" },
  "soundConfig": { "style": "Retro" },
  "wheel": { "radius": 180, "spokeColor": "#40F472B6" },
  "button": {
    "width": 155, "height": 40, "cornerRadius": 12,
    "background": "#E8121218", "foreground": "#E4E4E7",
    "hoverBackground": "#1C1024", "hoverForeground": "#FAFAFA"
  },
  "hub": { "background": "#F00A0010", "borderColor": "#3F2060" },
  "actions": [
    { "label": "Spotify", "icon": "🎵", "color": "#E8102010", "type": "uri", "command": "spotify:" },
    { "label": "Discord", "icon": "💬", "color": "#E8101428", "type": "run", "command": "%LOCALAPPDATA%\\Discord\\Update.exe --processStart Discord.exe" },
    { "label": "Browser", "icon": "🌐", "color": "#E8141020", "type": "uri", "command": "https://google.com" },
    { "label": "Volume", "icon": "🔊", "type": "volume", "command": "" },
    { "label": "Screenshot", "icon": "📸", "color": "#E8181410", "type": "uri", "command": "ms-screenclip:" },
    { "label": "Shutdown", "icon": "⏻", "color": "#E8200808", "type": "shutdown", "command": "poweroff" }
  ]
}
```

---

## Tips for AI

If you want an AI to generate a config for you, paste this entire document as context and ask something like:

> "Create a VisualBlend Pro config with 6 actions for a developer workflow. Use Alt+D as the
> hotkey, blue accent colors, fast animations, no sound, and put the media bar at the bottom."

The AI will have the full schema and can generate valid JSON. Key things to mention:
- Which apps/URLs you want on the wheel
- Your preferred hotkey
- Color scheme (dark, light, colorful, monochrome)
- Animation speed preference
- Whether you want sound, media bar, volume/brightness widgets
- Any per-button customizations (icons, colors, sizes)

---

## File Location

The config file lives at the same directory as the `VisualBlendPro.exe` (or the `dotnet run`
output directory). When running via `dotnet run`, this is typically:

```
desktop-real-app/VisualBlendPro/bin/Debug/net6.0-windows10.0.19041.0/actions.json
```

You can also click **Edit actions.json** inside the app to open it in Notepad, or click
**Reload** after making manual edits.
