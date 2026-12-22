# PC tester-2, 2026-12-22 from 15:12 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zm-tester2`. Stopped by the usage limit.

| What | Commit | Result |
|---|---|---|
| Andromeda Bridge watch | - | in no kept log (61 searched) |
| T-1277 start-up lines, steps 1, 3 | e7ede88e | done (below) |
| T-1277 step 4, run and replay side by side | e7ede88e | FAIL, three differences; the rest matches |
| T-1277 step 5, the watcher's own bag | e7ede88e | PASS |
| T-1281 and T-1277 again | 5ec108fd | build made and started once; nothing tested |
| Installer (T-1280, PR 148, e50b0dbf) | | not started |
| PR 145 steps 8 to 11 | 50b68d4a | not started |
| World changes of PR 141 | fixed commit to come | not started |

## T-1277 at e7ede88e
- `Replay inventory: camera copied, field of view 67, depth 20, effects: PostProcessingBehaviour ScionPostProcess BleedBehavior.`
- `Replay inventory: copy made in 204 ms, 62 of 62 recorded part(s), 275 change(s).`
- `Replay inventory: the run recorded 62 part(s) in 35 material(s), 275 change(s).` 47 s run, 372 `g` lines.
- **Matches** in the pictures I looked at (`t1277-e7ede88e-hover.jpg`, `-mat.jpg`, `-craft.jpg`; run left, replay right): the same items at the same places, the hovered one lit, stick and rock on the mat, booze and cloth, the lit cog, the crafted molotov.
- **Different:**
  1. The cursor is an arrow in the run and a large white hand in the replay, in every picture.
  2. The faint grey cog on the mat, there while the items on it make nothing, is missing in the replay.
  3. The watcher's own world marker (a small house) is drawn over the bag in the replay.
- The item card and the mat's key hints are missing (T-1281's part), and the crafting puff (known).
- The sun patches moved in the run's first pictures; its later ones match the replay.
- Step 5: 1705 facts (each object of the real bag: on / off, place, materials; amounts, hands, health, view, `timeScale`) the same with the replay's bag on screen, after ESC, and after opening and closing the real bag. Its hover works. No warning or error in the log. Sounds were not listened to.
- Not covered: only one stick was on the mat, not two; spreading heaps, feathers, stash or tray; step 2 (cost), 6, 7. Slot 4 is not on Hard: the bag stops the game's time there.
- Runs record none of this with `[Runs] RecordActors = false`, which is what the copy's config has: set it to true before starting the game.

## Handover
1. T-1281 with T-1277 on **5ec108fd** (in `t36\dll`, also in the copy's plugins now). `bagrec.py` is extended for it, untried: two sticks, water skin, meat, club, and an upgrade with sap and feathers; `Labels` writes the interface pieces on screen to `out5/labels.txt` (step 7). No clothing yet. Are the three differences gone there?
2. Then the installer, PR 145, PR 141 as in the table.

State: game closed, lock game-2 free, config, spots and runs put back, nothing saved in Slot 4 (copy in `saves-backup-t36-start`), `runner.txt` not touched.
Tools `C:\ForestCopies\t36\tools`, they name this checkout (kind-jennings-0b4672); runs in `made36`; probe number 623.
- `build.sh <commit>` builds into `dll`; `rec.py true`; `spots.py` with the game up; `bagrec.py <tag>` records, `bagw.py <tag>` watches at the same times, makes the pairs and compares the watcher's bag.
- Hovering works by setting `VirtualCursor._position` (probe `Bag Cur <item> <on the mat> <n>`): the game's own ray does the rest. Clicks: bridge `press Combine`.
