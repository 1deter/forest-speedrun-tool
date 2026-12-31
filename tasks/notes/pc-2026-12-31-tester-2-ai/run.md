# Session AI. "tester-2", 2026-12-31, 16:32 to 16:43 UTC

Dev build of 24a7d555b (it calls itself v0.24.541), test copy 2, slot 5, reports, uploads and sends off, speedrun.com key and site token empty. Four commands, one try each, no crash, no FAIL line, no step stopped. Five slot lists looked at before their load, all ANONYMOUS. Whole output: `output-*.txt`.

| Command | Result | What was seen |
|---|---|---|
| `32 --only 1` | 3 pass of 3; one difference in the pictures | ReplayFarViews off: at 180 m most plants there, 830 m off no large trees or bushes near, no hole in the ground, no warning (`off-830-run-replay.jpg`). From inside Cave 5: daylight, trees and plants as in the run at 180 m. **At 830 m a boulder of the run is missing in the replay, and a leafy branch the run's picture has not stands before the trunk** (`from-cave-830-run-replay.jpg`); the branch was noted on 26 December with the watcher on the surface. After it he is still in the cave |
| `40 --only 3 3w` | 6 pass of 6; one difference in the pictures | 3: Cave 5 as dark as live, black at the wake-up in both, then Cave 2 with his body and the lighter's hint; no trees, no black ground. 3w: the surface, Cave 5, the surface again, each with its own trees and walls, camera 0.0 m off. **Inside Cave 5 the replay is 2 to 3 times brighter than the run** (mean green 20 and 17 against 7 and 6; `cave5-run-replay-x3.jpg`, both made 3 times brighter) |
| `41 --only 3b` | 2 pass of 2, 4 pictures right | Two cubes in each choice, no field to type in, letters without effect, at the title and in a game (`tint-title-game.png`) |
| `45 --only 6` | PASS, 6 of 6 | 118 settings listed, 18 changed and all 18 kept over a restart of the game; `set no blood` finds its row and sets it |

The tint's cubes, pixels at their middle, opacity 0:

| | Row | Blue | Purple | Green |
|---|---|---|---|---|
| Title | 74 / 16 | (0,32,73) / (0,4,16) | (45,0,73) / (6,0,16) | (17,73,0) / (2,16,0) |
| In a game | 232 / 71 | (0,114,229) / (0,30,70) | (150,0,229) / (43,0,70) | (72,229,0) / (15,70,0) |

The strongest channel of each choice is the row's own brightness to within 3. The row does not change as the list opens. Title darker than in a game: row and list alike, as on 20 December (`pc-2026-12-20f/src-send.md`).

## The tasks

- **Closed: T-0735.** The 180 in its verify line is from the drawn cubes of 13 December; since T-1030 row and list are the game's own cubes, and they match.
- **Open: T-2010.** Step 8 was the last part and is played, but its behaviour names rocks, and one is missing at 830 m (I-1307). Not compared with v0.24.504, as the step's words ask.
- **Open: T-2193.** Its step 7 is right for DEATHS and GAME. Left: GENERAL over a restart and the log (`1 --only 6`), and step 8, the QA tab, which no script shows; I found no note that anyone saw it.
- T-2297 is open for `3b` and a first death by hand; `3` and `3w` were seen again here. T-0958, named by round 45, was closed before.

Filed: I-1307 (boulder and branch), I-1708 (Cave 5 brighter in the replay; cause not known).

## Script faults

1. `32` names T-2010 as open for "round 40's steps 3 and 3w", and 40 does not name T-2010 at all: nobody is told by the output that both are done.
2. `45` says `closes T-0958`, closed since 25 December.
3. The known line "the saved window size was 1920x1080" (the app's own copy of the registry) at each command; it alone makes the exit code 1.

## The PC afterwards

Game closed by the scripts, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed, the nested `TheForest\TheForest` not touched, all locks free, `game-copy.py off` run here. Copy 2 holds both files of 24a7d555b. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ai`. The slot list pictures and the game's own show no runner name; no picture of Settings > GENERAL was taken. No Windows Firewall question was seen in the pictures.
