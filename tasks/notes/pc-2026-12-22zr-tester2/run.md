# PC tester-2, 2026-12-22 from 19:28 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zq-tester2`. Stopped at the context cap (most of it went on reading in).

| What | Commit | Result |
|---|---|---|
| T-1210.md step 1, start lines | 45c5a6e9 | seen: `Replay world: watching (11/11)`, `Replay parts: watching 64 of 64 kinds (58 calls), not found: CutBush2.CutDownReal.` |
| Step 8, cut bushes: the pieces fly | 45c5a6e9 | PASS (6 bushes, 2 runs) |
| Step 8, mushrooms taken | 45c5a6e9 | **FAIL**: still drawn after they were taken |
| Step 8, berries | 45c5a6e9 | **not shown at all**, see below |
| Step 8, the rest; steps 9 to 14; T-1222; crooked logs; blood | 45c5a6e9 | not started |

Dev build of 45c5a6e9; view set by a probe, bushes cut by calling the game's `Hit`, mushrooms and berries taken with a held Take.

## Mushrooms stay (FAIL)
Run: two chanterelles eaten, at 15 to 17 s and 20 to 22 s. WATCH after a restore of a state from before the run: at 17.6 s the first still stands, though the bar says `USED MUSHROOMCHANTERELLE`. The same played at normal speed (`mushroom-replay.jpg`, 14.6 and 17.6 s) and paused (`run-and-replay.jpg`, 22.5 s: the second one too).

Start line: `the run changed 3 pickup(s), 1 bush(es), 0 tree(s); 0 found here now ... Not here yet: ... pickup 116 at (652.3, 93.1, -710.1)`.

Read live at 17.6 s, watcher 17 m away: what stands there is `Pool_PickUps/M_chanterelleclusteLow(Clone)`, the far view, with no script on it; the near view with the `AlternatingPickUp` is switched off. `WorldStage.PickupAround` looks for a collider with a `PickUp`, so from the code it cannot find the far view. The watcher's body does not move with the camera, so this should hold for every `LOD_PickUps` thing the watcher is not beside (a guess from the code; not tried with the watcher beside it, nor with sticks and rocks).

## The berry bush is missing
Run: twin berries at (828, 98, -707), about 180 m from the spot; a bush with berries in front of the runner. Replay at the same second: no bush, only the key prompt. Cause not looked into; the watcher stays 180 m away, so the zone that puts the bush there is probably not loaded. One handful was taken (`Twinberries_03`), whether the others stay could not be judged.

## Seen beside it
- The table's `Mushroom`, `Berry` and `CutPlant` have no instance and no prefab in the loaded game (read at the meadow). The mushrooms and berries tried here are `AlternatingPickUp` and go through `Game/WorldWatch`. `Mud` is four paint buckets in the world.
- On a spot with no start state a bush cut before is not whole again in WATCH (`Not here yet`): the watcher's world lacks it. Its pieces still fly.
- The fern's cut could not be judged: hidden in the grass.
- White sheen icons of a pickup (the eat symbol) are not in the replay, its key is.

## Handover
On **45c5a6e9** (`claude/project-thread-fkgxi3`):
1. Step 8, what is left: trip wire, water collector, sap, crane, zipline, rock thrower, lab doors and lamps, slide show, cave entrance beside mushrooms, cave panels.
2. Steps 9 to 14 of `tasks/notes/T-1210.md` there.
3. T-1222: the list in `tasks/notes/T-1222.md` on `claude/project-thread-m4auz9`, *To read live*; both lists and the pictures' paths to the coordinator.
4. A run with a fight and a wall: crooked logs, blood on the screen.

State: game closed, lock game-2 free, plugins, patchers, config, spots and runs put back, checkout unbound. Slot 4 unchanged. `runner.txt` and the window size not touched.
Tools `C:\ForestCopies\t40\tools`, they name the checkout eager-moore-f114d2 (build `tools/BridgeMcp` and `tools/ILScan` in your own first). Originals in `t40\keep\start40`, my runs in `t40\made40`, last probe number 706. The Dev build is ready: `t40\dll\45c5a6e9`.
- Start: `game-copy.py use C:\ForestCopies\2 --slot 4`, lock, `dll.py 45c5a6e9`, `spots0.py`, `cfgset.py dead`, `boot.py 4`, `ldr.py <n>` (put the number in `n.txt` too).
- **`R.py`**: `Script(tag)` sends a run as one batch with pictures at noted times, `watch(tag, extra=['restore <state>', ...])` takes the same moments in WATCH and lays both side by side. Example `s8b.py`. Capture a state before the run, else what it took is missing in WATCH.
- `tp`'s pitch did not turn the view here; `~Q Pitch 60` does. `~Q Names <part> <max>` lists objects by name, prefabs too, `~Q Of <type> <max>` by type.
