# ForestOverlay

A speedrun and practice tool for **The Forest**: timer and splits, practice
spots, savestates and live game information, in one plugin.

> Early but usable. Expect rough edges.

## Install

Close the game, open **PowerShell** (Start menu -> type `powershell`) and paste:

```powershell
irm https://forest.deter.cloud/install.ps1 | iex
```

It finds The Forest in your Steam library, installs the BepInEx mod loader
if you don't have it, and puts `ForestOverlay.dll` in `BepInEx\plugins`.
Then start the game and press **F2**. ([What the script does](site/ForestSite/wwwroot/install.ps1).)

<details>
<summary>By hand</summary>

1. Download [BepInEx 5.4 (win x64)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5)
   and unzip it into the game folder, next to `TheForest.exe`.
2. Create `BepInEx\plugins` there and put
   [`ForestOverlay.dll`](../../releases/latest) in it.

</details>

**Updates** install themselves: the **Updates** tab offers a new release,
click Download and restart the game. **ModAPI** works alongside; the first
launch asks for one restart.

## Using it

**F2** opens the window; everything lives in its tabs. Keys are rebindable
in the **Settings** tab.

| Key | Action |
|---|---|
| `F2` | Open the window |
| `F5` | Hide / show all overlay UI |
| `F6` / `F7` | Save a spot here / restart it (past 30 s into a timed attempt: hold it) |
| `F12` | Manual split |
| `[` | Abort run (past 30 s into the run: hold it) |
| `Keypad *` | Freecam |

## Features

- **Information** (reads the game, never changes it): speed, item counts,
  100% checklist, timer and splits with ghost deltas.
- **Run helpers**: quick-load on death, and a fix for loads getting slower
  each reload.
- **Practice only** (marks the session `PRACTICE`): spots and segments,
  savestates, teleports, freecam, collider views.

## Run legality

The Forest's speedrun moderators have **not** ruled on this tool yet. Don't
assume any of it is allowed in submitted runs until they have.

## Development

Build, data files and the dev tools: [`docs/development.md`](docs/development.md).
