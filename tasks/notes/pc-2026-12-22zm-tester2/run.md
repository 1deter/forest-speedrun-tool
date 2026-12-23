# PC tester-2, 2026-12-22 from 14:48 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zl-tester2`.

| What | Commit | Result |
|---|---|---|
| PR 147 | 73ba00fe | PASS |
| Finish frame | a88d7165 against v0.24.490 | FAIL, new: about 120 ms against 24 to 33 |
| Finish frame | 50b68d4a | better, not settled: 36, 17, 150 ms |
| PR 141, start-up lines | f49a7975 | two calls not found (below) |
| PR 141, trees, bushes, pickups | f49a7975 | started, no verdict |
| Inventory in replays, part B | | not started |

## Handover (stopped at the session's context cap)
1. **PR 141, T-1210** at f49a7975 (build in `t35\dll`, on the copy): finish it, see below. Then "everything that moves".
2. **Finish frame on 50b68d4a**: more runs, or measure the garbage made at the finish. Then steps 7 to 11 of PR 145's text; most important a run over 2 minutes with a fight and a wall or floor built in it, watched to the end, then sent through a local site.
3. **Inventory in replays, T-1277**, build **e7ede88e** (in `t35\dll`), not the branch's head: `tasks/notes/T-1277.md`. First its two log lines whole to the coordinator, then steps 1, 3, 4 with pictures side by side, then 5. It replaces questions 7 to 10.
4. Part B (enemy states, sounds, fire, babies, worms, `swimBite`).

State: game closed, lock game-2 free, config, spots and runs put back, `runner.txt` unchanged, nothing saved in Slot 4. My runs and the checkpoint state: `C:\ForestCopies\t35\made35`.
Tools `C:\ForestCopies\t35\tools`; they name this checkout (sweet-kalam-e88f4f) and write to `out5`, notes go in `note5`, sources of the builds in `src`. `python spots.py` adds the t28 / t29 spots; the `t35 wood` spot is in `tools/wood-spot.txt` here. Probe number 616 (`n.txt`).
- `ff.py <commit> <probe n> [runs]`: puts a build in, starts the game, 31 s runs, frames at the finish and the collection count. `-` as the number keeps the running game.
- `wood.py <tag>` records, `woodw.py <tag>` watches it at the same times. The run's time is read about a second after the shot, so `woodw.py` is up to a second late: fix that before comparing a moving thing.
- Hovering in the bag for T-1277: posted clicks don't work; `InventoryItemView.OnMouseEnterCollider` looks like the call (read in IL, not tried).

## PR 147 at 73ba00fe: PASS (`pr147-finish.jpg`, `pr147-timer-scales.png`)
- No checkpoints: no table, no best possible time. First run no DELTA line; slower +0.982 red; best -1.021 gold; Delta column off no line.
- With a checkpoint, and resumed at the last checkpoint: table and best possible time are there.
- The finish screen's rules (title, headings, first row, over the summary) at 25 scales, 0.6 to 1.5: none missing.
- Timer separators and the replay bar's outline at 7 scales, 1 to 0.667, by eye: there.
- Scales set by the layout size, no real window resized. Not seen: graph grid lines, snap guides, a green delta.
- One timer shot, as the count went from 2 to 3, shows "FOUND / 201" with no number. Seen once, not looked into.

## Finish frame (`finish-frames.txt`)
31 s, four cannibals awake. Longest frame at the finish, ms (GC = a garbage collection in that second):

| Build | Runs |
|---|---|
| v0.24.490 | 24, 29, 33, 28, none with GC; the very first run 147, GC not counted |
| a88d7165 | 123, 119, 126, all with GC |
| 50b68d4a | 36, 17 without GC, 150 with GC |

The second before the finish: nothing over 15 ms. Two other games were running on the PC. That a88d7165 brings on the collection by making more garbage is a guess.

## PR 141 at f49a7975
- `Replay world: watching (10/11).`
- `Replay parts: watching 44 of 44 kinds (47 calls), not found: WallDefensiveGate.ToggleDoorStatusAction.`
- **The missing world call is the clothing one, as far as the code shows:** `WorldWatch` looks for `TheForest.Items.World.ClothingPickup` or `ClothingPickup`; the game's type is `TheForest.Player.Clothing.ClothingPickup` (IL), with a `DoDestroy()`. So taken clothing is probably not recorded; not tried.
- **The gate's** `ToggleDoorStatusAction` is declared on its base `WallDoor`, and the search is `DeclaredOnly`. PartTable lines naming either type are in the coordinator's message.
- A 31 s run: stick, green bush, a tree half chopped (one notch), a tree felled. All six `wm` lines and one trunk are in the file.
- WATCH (`pr141-wood.jpg`, run left, replay right): the felled tree leans, then the stump stands as in the run. After ESC `timeScale` 1, sticks 1 and health 100 as before, no error.
- **Open:** the log says 4 changed things, "2 found here now". Which two were missing was not looked up. The notch and the bush going at its second can't be judged from these pictures. Not done: steps 4, 5, 7, 8, the bush, tree and stick used again after ESC, a fern or sapling (none near).
