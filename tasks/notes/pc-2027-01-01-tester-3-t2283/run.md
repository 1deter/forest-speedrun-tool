# T-2283, second mend, in game: tester-2 (a fresh one), 2027-01-01

Dev build of d7f1ee4d1 (calls itself v0.24.549), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, sends off, new recordings. All printed: `output.txt`; pieces: `tools/` (`m1` the run, `b2` L1, `b3` L2 and L3, `d1` / `d2` the bush).

**L1 and L2 pass, L3 beside them too.** Counts are `ParticleSystem.particleCount` of `Fire(Clone)`, seconds after its `lit`.

| Step | Result | Seen |
|---|---|---|
| L1 (decides) | PASS | Jumped, paused, from before the fire to 5.1 / 6.1 / 6.8 / 8.5 s: 19 / 9 / 2 / 0. The same replay played: 20 at 4.56, 16 at 5.37, 10 at 5.98, 4 at 6.59, 0 at 7.19 and later. Inside it 8.5 -> 3 -> 6.1: 0, 20, 9. At 8.5 s no flame in the picture. At the run's own two pictures (7.7 and 10.0 s) 0 and no flame in both |
| L1, standing still | PASS | Paused at 6.1 s, read again 1.5 s later: 9 and 9 |
| L2 (decides) | PASS | On from 6.1 s: 5 at 6.5, 0 from 7.11 on, the object gone by 10.56; no new flare |
| L3, from before the light after the jump to 8.5 s | PASS | The flame starts anew: 5 at 0.51, 13 at 1.32, 20 from 2.13 to 4.56, 16, 10, 4, 0 at 7.19 |
| L3, 1.7 s | PASS | 17 |
| L3, the bush | PASS | Three flames, two lit together, the third 3 s later. In the game 6.3 s after the first two: 20, 6, 6. Jumped to 5.1 / 6.0 / 6.5 s: 20, 19, 19 / 20, 10, 11 / 20, 5, 5. Played on to 8.6 s one is left, with 0. The bush is as dark as in the run. After leaving no `Fire(Clone)` |
| A clean start | PASS | Both watch lines there, the only error line is Steam's `SteamAPI_Init() failed`, known for copies |

The game's own count for the thrown one (`m1`) was read by three calls after the clock, so it is up to about 0.4 s later than its time says (8 at "5.5 s"); the replay's played counts are from one call and are the ones to compare with.

`jumped.jpg`, left then right: run at 7.7 s, replay there; replay jumped to 5.1, 6.1; 3, 8.5; run at 10.0 s, replay there; the bush 6.5 s after the light, run and replay.

For the next piece: run files are `.run.fpk` now, `raw()` in `lib9.py` reads nothing useful; take the light's time from `tools/look.sh <spot>` (from the repo's root).
