# Session 3 of v0.24.530's gate, steps 3 and 4 (T-2160.md). "tester-2", 2026-12-30, from 09:14 UTC

Dev build of f88a84e95 (calls itself v0.24.529), test copy 2, slot 5, Steam closed, tester-1 in the main install at the same time.
Before every load: the game's own path read, saves folder 0, `SteamAPI_Init() failed` in the log of that start. Set-up as in ../pc-2026-12-30-tester-2-gate530-s3 (582b4ab0c); `tools/` holds what was run.

Trees: A a big maple (620.8, 94.3, -712.2), B a thin pine (613.9, 98.3, -722.6). States: W both whole, N A half cut (4 chunks, two hit), F both felled.

## T-2801

| Step | Result | What was read, 2 s after each load |
|---|---|---|
| 3 | PASS | F by Full load, then Quick twice: A 1 stump child each time, `CurrentView` null, none standing. B no stump at all, as the game does it |
| 4 | PASS | N by Quick (from F) and by Full: A stands with `Mapple3Big_Cut`, notch as captured, B whole. W by Quick after N and after F: both stand with models, 0 stumps |
| 6 | PASS | After 3 Quick loads of F: 1 stump. 62 m off and back: still there. Its `_hp` set to 1, one real swing of the plane axe (`press Fire1`): it breaks to pieces, nothing inside (`stump-chopped.jpg`) |

Lines whole:
- `trees: 2 regrown (not cut at capture), 1 half-chopped as captured (1 waiting for their view)` (N after F)
- `trees: 1 regrown (not cut at capture; 1 half-chopped or falling)` (W after N)
- `trees: 1 half-cut or falling one(s) taken away (felled at capture), 1 destroyed model(s) taken out of their pool` (F after N)
- `trees: 2 regrown (not cut at capture)` (W after F)
- `Savestate after the load: trees: 1 half-chopped as captured (0 waiting for their view).` (N, Full)
- `NatureKeeper: 25 second stump(s) taken away from trees felled before.` (F over F; 24 where A stood before. The save holds about 24 other felled trees)
- `TreeViews: 1 destroyed model(s) taken out of the trees' pool, 0 tree(s) stood with no model, 0 have one now (0.3 ms).`

## T-2800

| Step | Result | What was read |
|---|---|---|
| 1 | PASS | Quick load, then Full: 0.5 s three times, 2 s once, `_noPool` set back before each. No `TreeViews:` warning, `_noPool` stays False, both trees stand each time |
| 2 | PASS with the allowed line | Quick load, then the game's own exit (`MenuMain.OnExitMenu`) after 1.2 s and after 3.7 s: the warning `TreeViews: the trees' pool was not found; destroyed models stay in it.` came BOTH times. By the log it stands after `scene 'TitleSceneLoader' loaded`, so in the short scene before the title. The scene loaded straight to the title (no loader) after 1.0 s: no warning |

## T-2649

| Step | Result | What was read |
|---|---|---|
| 4 | PASS | Lake 13, not swum in since the start: centre (0, 0, 0), size (22.44, 5.1, 13.21). Swimming the centre moves (-1.42, 0, -1.2). Walked out on foot: the same numbers as before |
| 5 | PASS | Swim, RESTART: Lake 13 six times, Lake 4 (in the snow) six times (once he was not in the water yet), the water in the sinkhole cave once: bounds back at (0, 0, 0) each time; looked at from beside it after the last: drawn |
| 6 | PASS | WATCH of a run at Lake 13 begun swimming in Lake 13, and swimming in Lake 4: above, just above, below and above again as live (`lake-swim-watch.jpg`: top row live, then the two). ESC: he is in the water, the surface is there, he swims on |

- **Do two lakes share one mesh: no.** 26 lakes and ponds with a mesh, 26 instance ids. BigLake and the ocean have no `MeshFilter`.
- `lossyScale` of the lakes: 3.67 to 31.1 (Lake 13: 7.52, 14.66, 7.29).
- Lines whole: `Lake bounds: default Instance put back, the game had left it 15 outside its own place, where it is not drawn.`, the same with 25, 44 and 77 (77: RESTART out of the cave). No warning with that prefix. The 12 RESTARTs of step 5 out of Lakes 13 and 4 gave a line at most for one of them each: read by the bounds, not by the line.
- The run's "half" picture has the eye 0.7 m above the water, so half in was not looked at here.

## The keys on the book's CRAFTING page (a read for later, no run)

Own book, page `14 0 Info_CraftingIndex`. Three active `ActionIcon`s, all with `_follow._inBook` true, `_inHud` and `_inInventory` false, `_minDepth` 1, `_maxDepth` 20.
Path: `HudGui/HUD_Ngui/Camera_Book/IconHolderBook`, layer 8, lossyScale 0.0028. Targets below `SurvivalBook/Pages/14 0 Info_CraftingIndex/`, layer 22. All widgets `isVisible` true.

| Icon | World position | `_action` | `_label` | `_sprite` | `_follow._target`, its position | Viewport in BookCam |
|---|---|---|---|---|---|---|
| `LabelAction(Clone)` | (50.51, 86.95, 413.93) | Inventory | `Tab` | `c_button` | `ActionIcon - Inventory` (648.46, 96.60, -693.21) | (0.38, 0.45, 2.57) |
| `SpriteAction(Clone)` | (51.44, 87.32, 413.46) | Combine | none (null) | `Right_Mouse_Button` | `ActionIcon - Combine` (648.39, 96.70, -692.94) | (0.56, 0.59, 2.10) |
| `SpriteAction(Clone)` | (51.74, 86.67, 413.42) | Combine | none (null) | `Right_Mouse_Button` | `ActionIcon - Combine` (648.49, 96.51, -692.85) | (0.64, 0.32, 2.06) |

| Camera | on / active | mask | orthographic | size | fieldOfView | depth | near, far | position |
|---|---|---|---|---|---|---|---|---|
| `HudGui.BookCam` = `Camera_Book` | yes / yes | 256 (layer 8) | no | 5 | 60 | 96 | 0.1, 6 | (51.16, 87.11, 411.36) |
| `HudGui.bookUICam` | a GameObject field: **the same `Camera_Book`** | | | | | | | |
| `HudGui.ActionIconCams` = `ActionIconCamera` | **off** / yes | 256 | no | 1.6 | 60 | 95 | 0.01, 40 | (60.01, 86.96, 414.95) |

Both cameras clear Depth, no target texture. In `ActionIconCams` the icons are behind it: (5.04, 0.51, -1.02), (3.30, 0.29, -1.49), (3.13, 0.66, -1.53).

**Whose picture: `BookCam`'s.** Off, or its object (`bookUICam`) off: `Tab` and both mouse pictures are gone, nothing else changes; back on: they are back (`keys-bookcam-off-on-off-on.jpg`, off, on, object off, on).
**Other pages with keys: none.** 46 pages opened by their links, each read 0.4 s after: icons in `IconHolderBook` on the CRAFTING page alone.

## Left

- T-2801 step 7 (RESTART's cost): not played here, tester-1 plays it. `tools/cost.txt` is a script for it that was never run (it needs `tools/trees.txt` run first).
- Three lines under *Not done* of ../pc-2026-12-30-tester-2-gate530-s3/run.md, and the showcase leftovers of T-2651.md: nothing of them was played.
- The clean-up of the round said only: the saved window size was 1920x1080 before it. `window-size.py show` said 2560x1664 before the start and after the close. `back` was not run: tester-1 still had its game.
