# T-2838 played: the flames of burning cannibals in replays. "tester-1", 2026-12-31, 07:20 to 07:40 UTC

Dev build of fe092b4d4, main install, ANONYMOUS slot list seen before the load, uploads and sends off. `output.txt` = every piece's output, `tools/` = the pieces
(`play-hands.py do`, in the order p0, q1, q1b, d, d2, e0, e, e2, p3, p3w, p4, c2, c3; then m6 and m7 for read 2, which use names set in the console before them).
The kept scripts had two faults: `EnemyHealth` has no `Douse` (I set `douseMult` 2, then `Burn`), and WATCH came 6.5 s after the light. Mine types `watch <spot>` first and presses Enter in the same batch:
Enter within 2.2 s of the light, the replay on at 2.6 to 3.4 s.

| Step | State |
|---|---|
| 1, a run **without any cannibal** (as the step says) | **FAIL, twice** (`step1-fail.jpg`): the cannibal is gone, its flames stand in the air until about 7 s into the replay (first try: still seen at 7.4 s, no particles by 12.4 s; second: seen at 4.7 s, nearly out at 7.2 s). Their renderers read enabled the whole time |
| 1, a run **that recorded cannibals** | **PASS** (`step1-with-cannibal.jpg`): no flame seen at 2.1, 4.7, 7.3, 10.0 and 12.6 s, though the three flame objects are there with 60 to 100 particles; renderers read off. The cannibals in the later pictures are the run's own copies |
| 1, left early (the run with cannibals) | **PASS**: left 9.6 s after the light; no flame seen at 12.0 s (0 particles), objects gone at 16.8 s |
| 2, no start state, a run that recorded cannibals, on the surface | **PASS**: the burning one and its flames unseen at 2.2, 5.3 and 8.3 s; after leaving it is there, burnt skin, health 86, not burning on. A cave was not tried, nor a run without cannibals |
| 3, a burning cannibal of the run, paused jumps | **PASS** (`step3-body.jpg`: run, first jump, jumped back or played): two runs, five moments of the burn, and back to the first in each: flames on the body every time, never beside it |
| 3, a thicker ball? | **Yes, once clearly** (`step3-thicker.jpg`: run, jump, played 2 s up to it): close by, at 15.78 s, the jump shows more and wider fire at chest and hip than the run. From 14 to 19 m away no clear difference |
| 4, played through | **PASS**: played for 2 s up to a moment, the flames look as in the run (third picture of `step3-thicker.jpg`). I played 2 s pieces, not the whole replay |

**Why step 1 fails** (log, then code): both failing replays log `live enemies not touched (the run recorded none)`, the passing ones `live enemies 23 hidden`.
`PracticeRunModule.Actors.cs:74` calls `ReplayEnemies.Hide()` only when the run recorded an enemy, so without one nothing of the mend runs. The restore still takes the
cannibal away, and its flames burn on. By the same line a run without cannibals and without a start state would leave the watcher's own cannibal itself in view: read, not played.

## The reads

1. `EnemyFireBody(Clone)` and both `EnemyFireArms(Clone)` while one burns: `main.simulationSpace` = **World**, `startLifetime` 4. So a jump's dense ball in place of a trail is possible, as note 3 of T-2838.md says.
2. Read from the prefabs, **not from ones in flight**: my thrown bottles were all `Molotov_unlit(Clone)` (five throws, the lighter key and the game's own light call), and no cannibal threw a bomb.
   - `Molotov`: in flight only a mesh flame (`fireSmall_base (1)/FireSmall`), **no ParticleSystem**. In `SmirBroken`, the broken one: four `FlamesParticleEffect` **World** (lifetime 4), each with a `Light` system **Local** (3).
   - A cannibal's bomb, `mutantFireBomb` (`mutantScriptSetup.thrownFireBombGo`): `heldFire` **World** (lifetime 1), the only system outside `SmirBroken`, so a trail in flight if it is lit there. In `SmirBroken`: `Fire` World (1), four `FlamesParticleEffect` World (4), their `Light` systems Local (3).

No ball of fire of unknown origin was seen. No crash, no exception; the log's three warnings are the known ones.

## The PC afterwards

- v0.24.536's release files are back (sums equal to the release's), denis's config (117 files), patchers and saves (48 files) are equal to the start; my spots, runs and slot 1 of folder 0 are gone. `TheForest\TheForest` not touched.
- Window size 2560x1664, put back with `window-size.py back`. The round said 1920x1080 at its start, where the script read 2560x1664 before and after.
- Game closed, Steam runs (not restarted), my locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. Nothing sent anywhere.
- tester-2 took game-2 at 07:33 and kept the save folder while my slot 1 was in it; I told that session (its `back` would bring slot 1 and `Slot1.e2e-backup` of folder 0 back, both copies of slot 5).
- Pictures, the log and the kept saves: `C:/ForestCopies/t129`.
