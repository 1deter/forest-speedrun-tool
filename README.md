# Forest Overlay

Speedrun timer, splits and boards for **The Forest**, in game. Practice
tools optional.

![A run in progress: run code, timer, splits and the input display](docs/img/run.jpg)

> Early but usable. Expect rough edges.

## Install

1. Close the game.
2. Open **PowerShell** (Start menu, type `powershell`) and paste:

   ```powershell
   irm https://forest.deter.cloud/install.ps1 | iex
   ```

3. Start the game and press **F2**.

The script finds The Forest in the Steam library, adds the BepInEx mod
loader if it is missing, and asks whether to add the practice tools.
([What it runs](site/ForestSite/wwwroot/install.ps1).)

<details>
<summary>By hand</summary>

1. Unzip [BepInEx 5.4 (win x64)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5)
   into the game folder, next to `TheForest.exe`.
2. Create `BepInEx\plugins` there and put
   [`ForestOverlay.dll`](../../releases/latest) in it. For the practice
   tools, add `ForestOverlay.Practice.dll` from the same release.

</details>

**ModAPI** works alongside; the first launch asks for one restart.

## Open it

<img src="docs/img/pause-menu.jpg" alt="OVERLAY in the game's pause menu" width="320" align="right">

**F2**, or **OVERLAY** in the pause menu.

| Tab | What it holds |
|---|---|
| **Runs** | Categories, boards, **PLAY** |
| **Inventory** | Item counts |
| **100%** | The checklist |
| **Deaths** | What a death does |
| **Settings** | Keys, HUD, timer |
| **Updates** | New versions, the tool switch |

**Edit HUD** (top right) puts values on screen: speed, position, items.

<br clear="right">

## Two tools

One install, one running at a time. **Updates** switches; the game restarts.

| | Run tool | Practice tool |
|---|---|---|
| Official runs | Yes | No |
| Timer, splits, ghost deltas | Yes | Yes |
| Spots, savestates, teleports | | Yes |
| Map, freecam, collider views | | Yes |

## Start a run

**Runs**, pick a category, **PLAY**. The timer starts and ends by the
category's rules, and the finish screen links the run's page on
[forest.deter.cloud](https://forest.deter.cloud).

## Keys

Rebind them in **Settings**.

| Key | Action |
|---|---|
| `F2` | Open Forest Overlay |
| `F5` | Hide / show the HUD |
| `F7` | Restart the run |
| `[` | Abort the run |
| `F3` | Hide / show the finish screen |

Practice tool:

| Key | Action |
|---|---|
| `F6` | Save a spot here |
| `F7` | Restart the spot |
| `F12` | Manual split |
| `Keypad *` | Freecam |

Past 30 s into an attempt, `F7` and `[` need a hold.

## Updates

The **Updates** tab offers a new version: **Download**, then restart the game.

## Run legality

The Forest's speedrun moderators have **not** ruled on this tool yet. Until
they do, assume a run made with it cannot be submitted.

## Development

[`docs/development.md`](docs/development.md)
