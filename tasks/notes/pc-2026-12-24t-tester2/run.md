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

