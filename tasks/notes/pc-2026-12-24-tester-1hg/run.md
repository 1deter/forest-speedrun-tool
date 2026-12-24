# PC tester "tester-1", 2026-12-24 15:55 to 16:20 UTC: v0.24.507 gates 7, 5, most of 6; gate 8 NOT DONE; ended at the context cap

Main install, Dev build of 238d8071e, exe start, saves folder 0, borrowed save in Slot 1, local site on 5085.

## Gate 7, T-2254 steps 1 to 4: PASS
A new run `zz-h` (1920x1080): a finished shelter's house at 4 m and a stick marker's flag at 3 m, both with their R. Recorded once, watched at three sizes, changed during the replay.
Distance of the card from its camera (the scale is 0.002778 everywhere):

| Screen | Replay: house, flag | The game's own card, standing there |
|---|---|---|
| 1920x1080 | 3.7125, 3.7125 | 3.7125 (house and flag in the run, house again after it) |
| 2560x1440 | 4.9500, 4.9500 | 4.9500 (house) |
| 1280x720 | 2.4750, 2.4750 | 2.4750 (house and flag) |

Place on the screen 0.4886, 0.4397 against 0.4885, 0.4392 in the run: under 1 pixel. Picture `gate7.jpg`: left the run, middle the game's own at that size, right the replay
(rows: house 1080 / 1440 / 720, flag 1080 / 1440 / 720; in the flag rows the result panel covers the middle).
The size followed each change of the resolution with the replay paused. Step 6: the line is not in the log. Step 5 not looked at.

## Run P and gate 5, T-2297 steps 1, 3, 5, 7: PASS
Runs `zz-f` (no start state, 57.4 s) and `zz-s` (start state, 49.9 s): the first death by a fall, no enemy about (health 30, a drop of 95 m; with 100 the runner lives with 11),
woken in Cave 2 after 23 s, moved inside the cave to (-186.83, 53.45, 1011.40), then walked out by forward and *Take*, some steps, the end.

- The file of `zz-f`: `death` 4.477, `cave-enter` Cave 2 23.874, `cave-exit` Cave 2 34.479. Once each, no `cave-exit` before. The log has no cave entry from the capture.
- **Step 3** (and 2's shape): WATCH shows the surface with its trees, the cave from the wake-up, the surface after the exit; a jump back to before the death shows the surface again. No line `taken from its path`.
- **Step 1**, v0.24.505's official run of 48.403 s (a copy under a spot of its own: id, route and runner changed in the copy): the same, with `this run's first death captured the runner, taken from its path` once.
- **Step 5**, spot `zz-g` with the split `cave-enter-cave02`: the split was still open after the capture (split 1 came only when advanced by hand at 47.9 s).
- **Step 7**, watched from the beach 300 m off, with and without a start state: place (2 cm), look, hands, bag view and cave state as before. `ReplayFarViews` off, from a rock 8.3 m above the ground by Cave 2:
  still on the rock (1 cm).
- Not done: a run that ends still in Cave 2 (step 3's second half).

## Gate 6, T-2329 steps 1 to 4 and 7: PASS but for one part of step 3, not seen
Run `zz-e` (40.0 s): hit by a regular and a skinny cannibal within 5 s, then by an armsy, with the runner's health put back; it ends at a death by a cannibal. Practice run, practice file in.

- Step 1: the log has `hit-by-enemy (regularMale)`, `(skinnyMale)`, `(creepyArmsy)`. No virginia, cowman or baby tried.
- Step 2: all 13 `e|...|hit|` lines end with their kind (10 regularMale, 2 skinnyMale, 1 creepyArmsy).
- Step 3: the list says `Hit by cannibal x5` (3 regular and 2 skinny as one mark), `Hit by cannibal x3`, `Hit by armsy` on its own (`gate6-list.jpg`).
  **Not seen: the label at the place** (`Hit by an enemy: Cannibal`). Two pictures from the free view 6 m behind the place show no label and no figure of the runner. Not judged: denis's config has `Ghost = false`
  and I set the view and the camera's place over the bridge, not by V. To check: `Ghost` on, V pressed.
- Step 4: the run's file sent by hand to the local site (`tools/site6.py`; the plugin sent nothing, sends were off): the map says `13.4 s - Hit by an enemy: Cannibal`; the site's data has `Armsy` for the mutant.
- Step 7: three `hit-by-enemy` splits at 13.439, 14.538, 16.139, the times of the first three hits: one split a hit.
- Step 5 is run O's (tester-2). Step 6 not done.

`NullReferenceException` in `PlayerInventory.AddItemNF`: did **not** come again, in four loads with hits, deaths, a capture and a start state's restore.
In the log twice: `cutSceneAxeSetup.OnDisable`, a NullReferenceException, not looked into (nothing of ours in the one line).
Seen, not looked into: after `zz-e`, killed by cannibals and WATCHED during the death's scene, the runner lay at (710, 74, 179) on the surface.

## Left for the next session
1. **Gate 8** (`T-2328-in-game.md` 5): nothing done.
2. Gate 6: the label at the place, see above. Gate 5: a run that ends still in Cave 2.

## Set up again
As in `pc-2026-12-24-tester-1dl/run.md`, the same scratchpad (`...\400844941323\scratchpad`); its tools now point at the checkout `charming-lewin-b089a5` (the bridge server is built there).
- `keep\1hg`: the runs and spots of this session (`zz-f`, `zz-s`, `zz-g`, `zz-e`, `zz-h`, `zz-old`) and the log.
- `pf1.py beg`, `pf1.py out`, then `p507.fin()`: the fall, the walk out, the end. `rl.py` first (the first death counts once a load). `pf2.py <spot> <tag> <T...>`: WATCH with pictures, before and after.
- A finished building: `BuildProbe Stand`, `Make`, `Aim`, `Place`, `Build` (`lay` in `h7.py`). A start state: `starthere <spot>` through `commandline.Execute` (`pf4.py`).
- A run of another runner or category is offered only when the copy's `anchor|`, `route|` and runner id are the spot's and the PC's.
- `realreg.ps1` and `setreal.ps1` run from the PowerShell tool, not from `powershell -File`.

## End
Game closed, local site stopped, game lock free. v0.24.506's release files, config, patchers, `steam_appid.txt`, saves and `runner.txt` compared equal to the start; borrowed save out; the registry's window size set to 2560x1664; Steam running.
Tester-2's game was up on and off and shares the registry: read the window size again once it is closed. Nothing sent to speedrun.com or the live site.
