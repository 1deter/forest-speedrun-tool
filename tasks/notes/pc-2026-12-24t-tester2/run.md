# PC tester-2, 2026-12-24 14:04 UTC on: copy 2, v0.24.506

Folder 0 (slot list says ANONYMOUS, build id 12345678), slot 5, sends off, keys and token empty, `RecordActors = true`. Runs recorded on 0e6a4fc17, all replays judged on the
Dev build of cce96caf0 (deployed 14:11, before any judged replay) unless said. Files `C:\ForestCopies\t70`, tools in `tools/`.

## Item 6, T-2292: PASS (and the rest of item 2)
Run `e2e-burnP` (58.2 s, at 729,-664 and 591,-540): a bush alone; then a bush, a pine and a sapling lit together, a fourth bush cut 1.4 s after its light; a bush the runner walks into and stands in. Lit with the game's `Burn`.
- Log after the first replay: `6 plant(s) burn, 6 found here now, with 23 flame(s)`; no bush script `not as expected`, no `could not be shown`, no `FoodKeeper` line, no exception. That is all of item 2 but for what a run with own fires adds.
- All 23 flames at the run's places; first and last seen within 0.1 s of the run (samples every 0.1 s), particles at their peak within 3. The jump to 0 at the start of one flame is the recorder's file, begun before the seek.
- 16 pairs of pictures at the same moments: same darkness, the pieces fall and go, the pine burns and stands there unburnt, the cut bush and its flame gone at the cut, the bush the runner stands in lies and is dark. The pieces do not fall the same way as in the run.
- Step 7: ESC at 20 s, a Quick load at 20 s, a save after an ended replay and a load of it: 5 plants near, none burning, none dark, no flame; the 18 bushes within 60 m the same before and after. Back to 3 s right after the smoke came: no smoke.
- Not seen: a plant lit by its neighbour. Two bushes 4.6 m apart did not light each other in the run.
- Seen on 0e6a4fc17: watched in the world in which the run itself was made (no start state, not loaded again), the bushes the run burnt are gone here, so their flames stand in empty air (`6 plant(s) burn, 1 found here now`). After a load of the save it is right.

## Item 5, T-2311: FAIL. Flames go out 2.0 s before the run's

Runs `e2e-burnF` (59.2 s: d lit and lives, b doused, lit and killed, a creepy doused, lit and killed) and `e2e-burnG` (26.9 s: c lit, again 5.9 s later, killed). Flames written every 0.1 s in the run and in WATCH (`ra5.py`, `ra5c.py`, `raw.py`, `rac.py`, `rai.py`).

| | Out in the run | Out in the replay |
|---|---|---|
| d, singed, lives | 19.60 | 17.62 |
| b, doused and killed (body) | 27.71 | 25.70 |
| c, lit twice, killed (body) | 24.88 | 22.88 |
| creepy (body) | first set 58.42, second set still lit at the end of the run (59.1) | one of its flames 56.50, three still lit at the end |

Starts, places and sizes (1.10, creepy 1.45) are right, c has no gap. It thins out as in the run, only 2 s too soon.
Cause, read live on `EnemyFireArms(Clone)`: `main.startLifetime` 4, `main.simulationSpeed` 2, so its last particles are gone 2 s after it makes no more. `ActorFlames.Fade` gives `startLifetime.constantMax` = 4 and the copy stops making particles 4 s before
the run's end; it needs dividing by `simulationSpeed`. In v0.24.505 they were too long instead (I-1200: 20.6 for 17.4).
Not judged: 5 (jumps while paused), as it rests on the same number.
Seen besides: in the run each creature gets a second set of the same flames 0.5 to 1 s after `Burn` was sent, on the same places; the replay shows one set (3 flames where the run has 6), so it is less dense. Whether a real molotov does that too: not looked at.

## Handover (session stopped at the 250k context cap, 14:25 UTC)

Done: item 6 with the rest of item 2 (pass), item 5 (fail, a fix is being built). **Next: the re-test of item 5 on the fix's commit, item 7 (not begun), item 8 (T-2295, step 6, T-2293, T-2294), item 9 (seams), then T-2310 2 and 4, T-2153 3's rest and 8.** Item 11 falls away.

1. New checkout: `game-copy.py use C:\ForestCopies\2 --slot 5` (this checkout was set `off`), `e2e.ensure_cli()` once, replace `vibrant-almeida-7a4e46` in `C:\ForestCopies\t70\{tools,old}\{g,ins}.py`, take the lock `game-2`.
2. A new commit: merge it into the thread's branch, then `./scripts/deploy.ps1` in the **PowerShell tool** (from Git Bash Windows refuses the script), game closed. The copy now holds the Dev build of cce96caf0.
3. `rel.py` starts the game (its close line was taken out: close first), `sl.py` shows the slot list, `ldb.py` loads slot 5 with the probes `Fp4` and `Bu1` and the cheats.
4. **Re-test of item 5 (about 3 minutes, no new recording):** `ldb.py`, then `raw.py e2e-burnG fg gg_rep` + `rai.py fg_run.txt gg_rep.txt`, then `raw.py e2e-burnF fa ff_rep` + `rai.py fa_run.txt ff_rep.txt`. Compare "lit .. - .." of the last set at the same place: 24.88, 19.60, 27.71. A creepy's end needs a run that goes on
   until its flames are out (the run ended too early: `all out` was judged wrongly, `q("Flames")` gives one line; read the `Rec` file instead).
5. **Load the save again before every WATCH of a run that burns or cuts plants here** (`ldb.py`), else the plants are gone in this world and the flames stand in empty air.
6. Item 7: `e1.py` has the hit (`GodMode false`, Health 100, four times `hitFromEnemy 12`, 0.15 s, Health 100, GodMode true); `fa.py`'s `begin` / `finish` make the run, as in `ra5.py`; `t70\unpack\rununpack.exe` unpacks a run for its `sx` lines. The way to open the bag by the bridge was not looked up.
7. Item 9: `e1.py own` and `rec` made the last seams run (`e2e-seamE`).

State: game closed, all locks free, slot 5 equal to `saves-backup-t70-start`, config as at the start, no server started, Steam running. **The window size in the registry reads 1920x1080, not 2560x1664**: not changed by this session, tester-1's game was running meanwhile and may have written it; left as it is.
Left in copy 2: runs and spots `e2e-burnP`, `e2e-burnF`, `e2e-burnG`, the savestate `b6-src`. Recorder files and pictures: `C:\ForestCopies\t70\out`.
