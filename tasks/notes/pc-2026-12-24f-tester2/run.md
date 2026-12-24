# PC tester-2, 2026-12-24 06:43 to 07:05 UTC: v0.24.503, T-2190, T-2192, T-1970 and most of T-1588 36

947312b0a, Dev build (calls itself v0.24.502), copy 2, build id 12345678 (saves folder 0). Goes on from `../pc-2026-12-24e-tester2c/run.md`. Stopped at the session's context cap. New pictures and texts: `C:\ForestCopies\t57`.

## Results

| Step | State |
|---|---|
| T-2190 1, 2, 3, 7 | **PASS**. 7 at the title and in a save, real ENTER: the menu stands in the next frame, no other window between |
| T-2190 6 | **PASS** with real Esc: the Find box, an open list, Edit HUD (page, list, menu, game), F2 over a replay (menu, replay, game). **OPEN: a category page on Runs** (run file alone) |
| T-2192 1, 2, 3, 4, 5, 8, 9 | **PASS**. 5 needs no finished run on screen: with one it answers "a run is timed" |
| T-2192 14 | **PASS** typed: hide, show, hide with stay (closes the line). The hide key itself was pressed with nothing of the HUD on screen: not seen |
| T-2192 13 | **OPEN** (run file alone) |
| T-1970 1, 2, 3 (with T-2191) | **PASS** at the title, 1920x1080, real mouse: the first step after a move lights its row, on rows and off them |
| T-1588 36, log cabin | **PASS**: hit twice, repaired whole, three times: 133 meshes at every 0.02 s jump and at 1x, 133 in the run (`repc3.py x`). Not 237: the plot's neighbours count in |
| T-1588 36, other kinds | **PASS**: Wall, Shelter, HouseBoat (on land), TreePlatform, Staircase: count unchanged round the repair, by jumps and at 1x (`rep2.py`) |
| T-1588 36, rest | **NOT TESTED**: a foundation, a dock, a cabin on a raft that floats |
| T-1588 37 | **OPEN** |
| T-2193 1 to 5 | **OPEN** |

The search menu was driven over the bridge (`Toggle`, `_s.Type`, `Enter`); real `/`, F2, ENTER and Esc were pressed at the title and in the save.

## Seen, not filed

- `watch` lists timed spots only: an untimed one from `savespot` answers "No spot", not "no finished run of it yet".
- A wall's replay at 1x, 0.62 s after the repair, as the runner is moved away and the wall goes to its far mesh: one sample had no wall mesh at all, the next (0.045 s later) the far one. Seen once; whether the run does the same was not sampled.
- I-0667's exception (Mesh key) once, in the `rep2.py` run.
- Folder 0's `Slot1` is gone: made 02:50 UTC by an earlier test, the folder it was in changed at 06:50:20 UTC. I was in slot 5 then and deleted nothing by hand; tester-1's e2e run was on at about that time. Who removed it is not known. A copy is in `saves-backup-t56-start`. `Slot5` equals the t56 start.

## Go on from here (`C:\ForestCopies\t56\tools`; mine are copied in `tools/` here)

1. T-1588 37: logs into a log holder one by one, sticks into a blueprint, a log knocked off a cabin; each within 0.05 s of the run. `rep2.py` is the pattern (scripts that import `b23` need an argument).
2. Run file alone (move `ForestOverlay.Practice.dll` to `t56\held`), local site on 5095: T-2193 1 to 5, T-2192 13, T-2190 6's category page.
3. Rests: T-1588 36's three kinds; T-2151 6; T-2150 5 (60 s of rain on a collector after RESTART) and 7; the cooked count on a fresh load without a replay; items 10 to 12.

`n.py`: `go()` lines, `pic()` a sheet, `typ()` a typed line, `rows()` the search list, `k()` and `click()` real input. Real input needs the `alone` lock: `bash C:/ForestCopies/t57/al.sh script.py` takes it and frees it.

## End

My game closed, all locks free. Copy 2: main config file back as at my start (`t57\config-start`), `panels.txt` gone, practice file in, uploads off. Left: three spots of mine in the copy (`Test one`, `spot 06:50:21`, `T57 run`).
Not put back, as before: copy 2's config against `t56\config-start`, and the window size (1920x1080; 2560x1664 at the very end).
