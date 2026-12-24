# PC tester "tester-1", 2026-12-24 from 05:50 UTC: the T-2010 probe

v0.24.503's Dev build (947312b0a), main install, saves folder 0, throwaway slot, sends off, tester-2 on copy 2 beside it.

## Step 1, the toggles: nothing can fall

1,537 toggles, 12 kinds, **0 bodies that could fall**. Nearly all switch mesh and particle renderers; the rest are lights, the sound of a cave, foam, and 13 loaders of a model.
Nothing found in 3 of them, all gulls. So step 5 has no places to look at.

## Step 2, do things stand by the runner: way A alone is NOT enough, with the culling grid too it is

Counts within 80 m of the stop, 10 s after the jump, the watcher at (650, -693). 2 s and 5 s gave the same numbers.

| Stop | Plants: run | probe off | probe on | Trees: run | off | on |
|---|---|---|---|---|---|---|
| 400 m | 116 | 76 | 76 | same | same | same |
| 800 m | 61 | 0 | 31 | 26 | 0 | 26 |
| 1200 m | 74 | 0 | 58 | 1 | 0 | 1 |
| 1600 m | 27 | 0 | 5 | 22 | 0 | 22 |
| sea bed | 267 | 268 | 268 (264) | - | - | - |

- Probe on: trees, bushes and rocks wear the very looks of the run at every stop. What is still missing from the plants is loose ground stones (`Rock(Clone)`), known and decided (decisions.md, T-1226); at 400 m they are missing as shipped too.
  Not from "taken" ones: the same after a fresh load. Mushrooms do come (8 of 8 at 800 m).
- **But the pictures did not agree with the counts**: with the probe on the big trees by the runner were still not to be seen (`far-trees.jpg`, middle column). They are there, their `MeshRenderer` is switched off.
  Cause (IL, then seen live): `CullingGrid.Update` takes `LocalPlayer.Transform`'s place and has renderers on only within 250 m of it (cells of 75 m). `_circlePosition` stayed at the watcher.
  **This is why large trees are missing already at 400 m in the shipped version** (top row, middle).
- `tools/Zu1.cs.txt` (a second probe) lends that one method the replay camera's place too, while `Zt1` is on. Then the picture is the run's, tree for tree, shadows too, at 400, 800 and 1600 m (right column).
  After ESC the grid is back at the watcher. It only switches renderers.
- `Zt1 Looks` counts a tree whose renderer is off as standing: judge trees by the picture.
- `ot.py`'s run: no proof either way. Its picture faces away from any near tree and the counts were equal with the probe off (trees 30 and 30, watcher 694 m off, a fresh load).
- The fresh load before each WATCH was done for one of the two rounds with the probe on (same numbers), not for the round with it off.
