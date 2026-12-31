# Session AG. "tester-2", 2026-12-31, 16:04 to 16:19 UTC

Dev build of 28b9ce440 (calls itself v0.24.541), test copy 2, slot 5; reports, uploads and sends off, speedrun.com key and site token empty. Four starts of the game, no crash; the slot list said ANONYMOUS all four times. Whole output: `output-38.txt`, `output-10.txt`, `output-14.txt`, `output-14-alone.txt`.

| Command, step | Result | What was seen |
|---|---|---|
| `38` 1t, a deadfall trap sprung | PASS | 0 meshes differ before and after; the two skinned sticks and the fallen sticks lie within 3 mm of the run's (`trap-run-replay.jpg`: run left, replay right) |
| `38` 1t, set again and sprung again | NOT SEEN | script: after Take was held 2.5 s the trap still read `sprung = True` |
| `38` 2b, a neighbour of the base broken | PASS | 0 differ; the right-hand shelter goes in the replay as in the run, the others stand (`base-run-replay.jpg`: run left, replay right; whole above, one gone below) |
| `38` 2b, a shelter hit and repaired in the base | NOT PROVED | script: the hit only leaned its parts about a degree, which it counts as no change, so it compared no lists of hit and repaired. In the pictures of both moments the shelters in view stand in run and replay |
| `10` 1, two RESTARTs close together | PASS | 14 of 14 cannibals 5 s later, five times at 0.5 s and five times at 0.9 s. The log's `waited ... ms` lines were not looked at: the next start wrote over that log |
| `14` 2, RESTART and Quick load in the walk | PASS, 8 of 8 | 0.7 and 2.1 s after Take, in and out, with and without a start state: 0.0 m from the place, cave state right, walks 3 m after, the log ends the walk |
| `14 --alone` 2e, WATCH in the walk out, real ESC | PASS | the replay plays; after ESC he stands inside, the cave's walls round him, walks 0.4 m, does not fall (`watch-out-inside-door.jpg`). Log: `the runner back at the door, in cave05` |

## Script faults (not mended, not tried again)

- `38` 1t: the held Take does not set the trap again. `enableTrapReset` ran and he was put 1.2 m from the trap's reset place; why it did not take is not known.
- `38` 2b: a leaf shelter has no part that comes off, so its hit is too small for `did()`, and the repair is never compared.

## The tasks

- **Closed: T-1175** (10 step 1; the other restarts on 22 December). **T-1624**: the sprung trap today, a building broken again after a load in 38 step 2l on 27 December, the rest of steps 17 to 20 on 23 December. **T-2230**: its last open part, the way out left by the real ESC.
- **Open: T-1891.** Missing: a trap set again, and a building repaired in a large base (never missing for a frame).

## The PC afterwards

Game closed, Steam runs and was not restarted, window 2560x1664, saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, locks free, `game-copy.py off` run here. The Dev build of 28b9ce440 stays in copy 2. "The saved window size was 1920x1080" came in every round: known, not touched. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ag`.
