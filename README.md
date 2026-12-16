# Forest Overlay

Speedrun timer, splits and boards for **The Forest**, in game.

![A run in progress with the timer and splits](docs/img/run.jpg)

> Early but usable. The Forest's speedrun moderators have **not** ruled on
> this tool: until they do, assume a run made with it cannot be submitted
> to speedrun.com.

## Install

1. Close the game.
2. Open **PowerShell** (Start menu, type `powershell`) and paste:

   ```powershell
   irm https://forest.deter.cloud/install.ps1 | iex
   ```

3. Start the game and press **F2**. With ModAPI, restart the game once.

The script finds The Forest in the Steam library, adds the BepInEx mod
loader if it is missing, and asks whether to add the practice tool (Enter
skips it). ([What it runs](site/ForestSite/wwwroot/install.ps1).)

<details>
<summary>By hand</summary>

1. Unzip [BepInEx 5.4 (win x64)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5)
   into the game folder, next to `TheForest.exe`.
2. Create `BepInEx\plugins` there and put
   [`ForestOverlay.dll`](../../releases/latest) in it. For the practice
   tool, add `ForestOverlay.Practice.dll` from the same release.

</details>

## Open it

**F2**, or **OVERLAY** in the pause menu.

<img src="docs/img/pause-menu.jpg" alt="OVERLAY in the game's pause menu" width="300">

![The window: tabs along the top, the Runs tab's category list below](docs/img/runs.jpg)

| Tab | What it holds |
|---|---|
| **Runs** | Categories, boards, **PLAY** |
| **Inventory** | Item counts |
| **100%** | The checklist |
| **Deaths** | What a death does |
| **Settings** | Keys, HUD, timer |
| **Updates** | New versions, the tool switch |

**Edit HUD** (top right) puts values on screen: speed, position, items.

## Two tools

One install, one running at a time. **Updates** switches; the game restarts.

| | Run tool | Practice tool |
|---|---|---|
| Runs for the boards | Yes | No |
| Timer, splits, ghost deltas | Yes | Yes |
| Fix for loads slowing down | Yes | Yes |
| Spots, savestates, teleports | | Yes |
| Map, freecam, collider views | | Yes |

The practice tool shows **PRACTICE** beside the title.

## Start a run

Run tool: **Runs**, pick a category, **PLAY**. The timer starts and ends by
the category's rules; the board is on
[forest.deter.cloud](https://forest.deter.cloud).

## Keys

Rebind them in **Settings**.

| Key | Action | Tool |
|---|---|---|
| `F2` | Open Forest Overlay | Both |
| `F5` | Hide / show all overlay UI | Both |
| `F3` | Hide / show the finish screen | Both |
| `[` | Abort the run | Both |
| `F12` | Manual split (never in a board run) | Both |
| `F7` | Start / restart the run | Run |
| `F6` | Save a spot here | Practice |
| `F7` | Restart the spot | Practice |
| `Keypad *` | Freecam | Practice |

Past 30 s into a run, `F7` and `[` need a 0.5 s hold.

## Development

[`docs/development.md`](docs/development.md)
