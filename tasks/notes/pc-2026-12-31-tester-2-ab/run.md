# Session AB. "tester-2", 2026-12-31, 15:20 to 15:40 UTC

Dev build of 4596125fd (v0.24.541), test copy 2, slot 5; reports, uploads and sends off, speedrun.com key and site token empty. Two starts of the game, no crash; the slot list said ANONYMOUS both times. Whole output: `output-5.txt`, `output-9.txt`.

| Command, step | Result | What was seen |
|---|---|---|
| `5` 3s, RESTART with a start state | PASS | on the ground and in the air: camera and runner at the capture's place, the world stands, the axe in the hand and in the picture. On a rope: by hand, not played |
| `5` 4, attackers beside him | PASS but for two lines NOT READ (4c, 4h) | captured at 100 and at 40 health: 100 and 40 in all 12 waits each and at the first move, no death; hurt again after it (60); option off: hurt (76). No hit was put back in a wait: script fault, below |
| `5` 4l, lighter and axe after a Full load | PASS | 3 of 3: both in the hands, the lighter in view with its flame (`lighter-in-wait.jpg`: loads 1 to 3, then the option off); hands up 0.3 to 0.5 s later, the world stops after 1.63 to 1.75 s; only the axe 1.26 s, empty hands 1.31 s; option off: the world goes on, both in the hands |
| `9` 1, sapling and green bush | PASS, 10 of 10 | cut and whole follow the newer and the older capture: in the captures' session, after the save was loaded again, after a cut by the game's own call, after a Full load; both still stand 5 s later (`sapling-bush-back.jpg`; the bush's picture is taken from inside it, so its whole outline is not seen) |
| `9` 1i, the tape | PASS | there, gone, there, gone, there |

## Script fault

- `5` step 4, lines 4c and 4h (I-1706): they want one or more hits put back in the waits. Since T-2513 (v0.24.514) no hit lands in the wait at all, so by the code the count stays 0 and T-1271 can't close by this script. Not mended, not tried again.

## The tasks

- **Closed: T-1418** (4l). **T-1563** (9 step 1). **T-1385**: sapling, bush and tape today; its cave panels in `../pc-2026-12-30-tester-2-s2b` (36, 33, 36, 33, 36).
- **Open: T-1271.** Its last fault, the lighter not in view in the wait, is right now, and hits put back were seen on 24 December (`../pc-2026-12-24ae-tester2`), before T-2513. What is missing is only 4c and 4h, which ask for what the tool no longer does.

## The PC afterwards

Game closed, Steam runs and was not restarted, window 2560x1664, saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, `game-copy.py off` run here. The Dev build of 4596125fd stays in copy 2. "The saved window size was 1920x1080" came in both rounds: known, not touched. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ab`.
