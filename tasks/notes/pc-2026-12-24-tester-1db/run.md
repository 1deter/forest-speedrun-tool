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
  Cause (IL, then seen live): `CullingGrid.Update` takes `LocalPlayer.Transform`'s place and has renderers on only in cells of 75 m whose middle is within 356 m of it (`_onRadius` 250 + a cell's diagonal). `_circlePosition` stayed at the watcher.
  **This is why large trees are missing already at 400 m in the shipped version** (top row, middle).
- `tools/Zu1.cs.txt` (a second probe) lends that one method the replay camera's place too, while `Zt1` is on. Then the picture is the run's, tree for tree, shadows too, at 400, 800 and 1600 m (right column).
  After ESC the grid is back at the watcher. It only switches renderers.
- `Zt1 Looks` counts a tree whose renderer is off as standing: judge trees by the picture.
- `ot.py`'s run: no proof either way. Its picture faces away from any near tree and the counts were equal with the probe off (trees 30 and 30, watcher 694 m off, a fresh load).
- The fresh load before each WATCH was done for one of the two rounds with the probe on (same numbers), not for the round with it off.

## Steps 4 to 7, both probes on (`Zt1`, `Zu1`) against both off: PASS, nothing in a save differs

Slot: a base 1,590 m from the watcher: rain collector (12), sap collector (3), garden with a seed, drying rack with 3 pieces of meat, rabbit trap. The run: 23 s there in heavy rain.
Every round from a fresh load of the same slot.

- **4, before WATCH and 15 s after ESC.** Dumps: 0 objects added or removed, and the same kinds changed in both pairs: clock, time of day, hunger and thirst, the cook and decay times of food. Collector: `_amount` and
  `_lastUpdateTime` unchanged in both. Sap 3, trap, garden: unchanged. The dumps list neither `AnimalSpawnZone` nor `animalController`, nor `MaxAnimalsTotal` or `fishCountOffset`: animals' spawn counts are in no save of this kind.
- **5, during the replay** (at the base): a dump there against the one before WATCH: the same kinds as in 4, on and off alike. A real save there (paused at 18.3 s), loaded again: **0 of 1,688 plant zones differ**, on and off;
  the collector down from 11.9904 to 11.9885 (on) and 11.9884 (off), so down and alike. 23 `weaponInfo` and a `Digger` go and come under new names with the probes off as well.
- **6, a pickup 1,730 m off** (Timmy's drawing, taken out of the bag first; there was no weapon that the slot does not own): there until the runner takes it, gone after, back after ESC, bag unchanged, still there when the watcher goes to it.
  **One difference to know:** pickups the watcher already OWNS are asked by the full cycle at ESC, wherever they are: the plane's passenger list was destroyed and the plane axe hidden, 1,780 m from the watcher and far from the runner.
  With the probes off both stood. No save holds it, and the game does it when the watcher walks there. By the letter of step 6 ("no pickup line missing") that is one line missing.
- Bodies that can fall: the same list on and off; crates move by 0.1 m in both.
- **7, ESC at the base.** Runner's place: no plants, no looks left, at once, after 1 s and 5 s, as before WATCH. Watcher: looks and plants within 80 m as before WATCH at once.
  **Large trees within 200 m of the watcher: drawn 13 of 202 in the frame of ESC, 116 two frames later, 170 in the third (0.22 s), and 170 was the number before WATCH.** The first frame after ESC is long (up to 0.18 s for two, a screenshot in it): for step 3.
- Two pairs with the probes off, one with them on for 4; one each for 5; two rounds on for 6, none off; one on for 7. In the first pair with them off `Zt1 Things` failed: it asks for the type `PickUp`, the game's is
  `TheForest.Items.World.PickUp` (fixed in my copy, one word).

## CullingGrid, the IL in words

- `Update` reads one thing of `LocalPlayer`: the static `Transform`, twice (is it there; its position, read once). x and z go into its own `_circlePosition`; everything after that uses only `_circlePosition`.
  Nothing it calls reads `LocalPlayer`. Without a player transform it keeps the last place.
- Then: the block of cells around the circle; each one near enough gets this frame's number and joins `_activeCells`; that list is sorted by distance; a cell whose state differs has all its renderers switched on or off; cells no longer on leave the list.
  All in one frame, no spreading over frames.
- In: `CullingGridRenderer.OnEnable` registers its renderer in the cell of the place it has **at that moment** (no later move) and it takes that cell's state; `OnDisable` takes it out and switches it on.
- Caves: nothing in the game's code switches the grid off there (only the console command `toggleCullingGrid`), and in a cave it was seen on, its circle at the player.
- So two ways without swapping `LocalPlayer.Transform`: a transpiler on that one position read in `Update`, or none of `Update` at all while lent. A prefix that only writes `_circlePosition` does nothing: `Update` overwrites it first.

## State and handover (this session reached its context cap)

- Step 3 (frames, alone on the PC) NOT run. Worth it: nothing in 4 to 7 speaks against building. Look above all at the ESC frame and at the grid switching many cells in one frame at a jump.
- Restored: v0.24.502's release files, config, runner.txt, saves folder equal to my backup, the borrowed slot out, my dumps moved to the scratchpad; game closed, game lock free, Steam left running.
  The game started on saves folder 0 with Steam running each time (one start), so Steam needed no restart.
- To go on: scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\535058060499\scratchpad\r`. `slot1-base` = the slot with the far base (put it at `TheForest\0\SinglePlayer\Slot1`), then `bash sw.sh d503`, `python t/tools/load.py 1`, `python t/tools/lp.py`,
  then load `zu/out/Zu1.dll` (as `t/tools/w2.py` does). `restore.py go` deleted the runs `zzo` (stops at 400 to 1600 m) and `zzr` (the rainy one) from the config: record again with `zg.py rec` and `recr.py` (a minute each; `recr.py` wants
  `fil2.py`'s last line first, the rain takes 35 s). Frames: `call static:Zt1 Frames true` ... `false`.
- `scripts/e2e.py` wants the bridge tool in `tools/BridgeMcp/bin/cli`: a copy of `bin/Release/net8.0` does.
