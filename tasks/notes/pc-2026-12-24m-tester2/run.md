# PC tester-2, 2026-12-24 from 10:39 UTC: v0.24.505's gates on copy 2; ended at the context cap

54f640de1 (calls itself v0.24.504), Dev build, copy 2, build id 12345678, slot 5, sends off. Files: `C:\ForestCopies\t65`, tools in `tools/`.

## Results against `T-2096.md`

| Item | Result |
|---|---|
| 2, the log | **PASS**: no bad line at the first start, the first replay, or after a WATCH with meat in the bag |
| 5, `T-2291.md` 2, 3, 4, 6 | **PASS** (run `zze`, ends 1,000 m off) |
| 6, `T-2290.md` 2, 3, 4, 6 | **PASS** (spot `zzm`, 6 pieces of meat in its start) |
| 4, `T-2010.md` 4 | **PASS** (run `zzh`, 1,780 m off) |
| 4, `T-2010.md` 3, 5, 6, 7 | **part** (below) |
| 7 official run, 8 seams | **not begun** |

**T-2291.** 2: ESC and save in the same moment, the log kept 3 + 2 plants not up yet. After the load 1 of 1,688 zones differs, one hollow log whose place was not found as the zone filled; the same one failed to come back in 1 of 3 plain
walks (by teleport) away and back without a replay. No v0.24.504 control (not needed, coordinator). 3: one thing taken before WATCH (the list says two), one 0.7 s after ESC: just those two gone. 4 (paused at 1,000 m) and 6: 0 zones differ.
**Trap:** a teleport 1 km away and back breaks 17 cages near (250, -693); the next save then writes them as taken, with no replay in it. Load the slot fresh before each round.

**T-2290.** After ESC every piece has the time left of WATCH less the seconds since, 0.27 to 0.29 s to the good in each round whatever the replay's length: ESC takes that long to put the bag back. Also after `compare last`, with two kinds of
different age, 3 pieces against the start's 5, one in the hand. 19.4 s left at WATCH and 28 s of replay (the list says 60): good at ESC, bad between 17 and 21 s after it. Save and load after ESC: as the same without a replay, to 0.3 s.
A second spot's start: not done. While a replay is paused the game's time stands still, so a long replay has to play.

**T-2010.**
- 3: one picture pair at 1,000 m (`zze`) and the nine of `zzh` at 1,780 m: large trees, shadows, bushes and small plants as in the run. **Left:** 400, 800, 1,200, 1,600 m (run F, not recorded here).
- 4: `felled-run.jpg` beside `felled-replay.jpg`. The tree by the plane stands, falls, is gone; also after 500 m away and back, and after jumps on the bar before, after, before. The plane axe, which the watcher owns, lies on the body until the
  run takes it, then it is gone. A bush was cut too, but it stands at the edge of the dark, so the picture does not prove it. Pictures of the replay are 1.4 to 1.8 s later than the run's: how long the shot took.
- 5: the trees round the watcher are there in the picture asked for together with ESC. Runner's place: 114 plants a moment after ESC, 0 when looked at again 50 s later; `all places of the replay asked again` is in the log. **Left:** the times in between, WATCH again while
  it runs, a Quick load, a spot that waits for the first move, the pause menu, a start 500 m off.
- 6: `Things` before WATCH and 50 s after ESC: 23 pickups and 90 bodies both times, no line differs. The plane axe is among what was near the runner.
- 7: the save during the replay and the thing taken at once after ESC with 400 m away and back: right (under T-2291). Zones after `zzh`: 0 differ. **Left:** the dumps, the bar dragged over 1 km then a save, the rain collector (run G).

## Next, in this order

1. T-2010 3 (run F), the rest of 5, then 7 (run G). 2. Item 7, the official run (`T-1690-in-game.md` 2, `T-2310-in-game.md`). 3. Item 8, the seams.
4. Then `I-1197-questions.md` at b6da5dfc1 on claude/project-thread-vl2mf7, steps 1 to 3 (4 if quick), with the run e2e-blueprints-103416. 5. T-2153 3's rest and 8.
**Wait for the coordinator's word before starting the game**: tester-1 needs the PC alone.

## Set up again

`python scripts/game-copy.py use C:\ForestCopies\2 --slot 5` in the new checkout (this one is switched off); copy `t65`, put the new checkout's name and folder into `tools\*.py`; `import g; g.e2e.ensure_cli()` once; take game-2; `launch.py`.
`tools/z.py` has everything (`load`, `slot_back`, `spot`, `watch`, `seek`, `esc`, `save_lines`, `snap`, `diff`, `bag`). WATCH needs `go <spot>` first. A run is in `d["Last"]` or Best: `cmpbest`. A load takes 20 to 90 s with both games up.
Spots `zze`, `zzm`, `zzh` and their runs are left in copy 2 (`zzh`: take the LAST run, the first two felled no tree in view). In the slot the watcher owns the plane axe; to record its taking, remove item 80 first, near no pickup.

## End

Game closed, game-2 free, slot 5 is as at the start (`saves-backup-t65-start`), config from before in `t65\config-start`. Keys empty, sends off. The window size (2560x1664) is still to be put back when the last tester ends. No new ids used.
