# The gate of v0.24.529, session 1, step 1. "tester-1", 2026-12-30, 05:45 to 05:53 UTC

Dev build of 0ba55c948 (it calls itself v0.24.528), main install, `alone` held, no other game running. Exe start with Steam closed, test settings in first, ANONYMOUS seen by real clicks before the first load.
Slot 1 of saves folder 0 was a copy of its slot 5, taken out again. The session stopped after step 1 at its context cap.

| Step | Result |
|---|---|
| 1. Start and loads | **FAIL by its letter**: one new `not found` warning (below); the coordinator's call: it does not hold the release, the fix goes into the next version. The rest is right |
| 2. T-2648, steps 1 to 5 | **not played**; the start's line of its step 2 is below |
| 3. Round 7 `1 2 2b 3` | **not played** |

## The new warning

    [Warning:ForestOverlay] TreeViews: the trees' pool was not found; destroyed models stay in it.

- A Full load soon after a Quick load. `tools/treepool.py`, twice each: 0.5 s between them, the warning both times; 8 s, neither time. It is said once a start of the game; the script sets its flag `_noPool` back to count.
- By the code, not proved: a Quick load plans looks at the trees 0.3, 1.5 and 4 s later (`TreeViews.LookLater`), and one of them runs while the Full load swaps the worlds, when the game has no pools. `Forget` comes too late or not at all there.
- No harm seen: that look returns with nothing done. Trees were not tested with it.

## The rest of step 1

- Quick, Full, Quick load back at (428, 78.48, -4) exactly, `'not found' 0, problems 0`.
- In place, ms, 12 loads: 160, 321 | 178 183 183 302 182 | after a Full load 198 206 212 215 213. The last gate had 181 and 212. In the 321 the game's own LoadNow took 283 of it, against 125 and 163 in two others; why was not looked for.
- Timed spot, real W and R: 1.182 and 1.184 s; WATCH by its key, real ESC back to the panel (`step1.jpg`).
- One exception, the known `A Pool with the name 'Trees' not found` of a Full load (docs/game-notes.md); `GameObjects can not be made active when they are being destroyed` twice, in earlier gates' notes too. The other warnings are the set-up's (Steam closed, the dead site address) or known at the start.

The start's line, whole:

    Point lists: 18 kind(s) of building looked after, by WallChunkArchitect._multiPointsPositions, CoasterArchitect._multiPointsPositions, DockArchitect._multiPointsPositions, FloorArchitect._multiPointsPositions, FloorArchitect._holes, FoundationArchitect._multiPointsPositions, RaftArchitect._multiPointsPositions, RaftArchitect._holes, RoofArchitect._multiPointsPositions, RoofArchitect._holes, StairsArchitect._multiPointsPositions, StairsArchitect2._multiPointsPositions.

After a Quick load, whole:

    Point lists: 2 list(s) cut after the load in place, 4 extra entries gone (WallChunkArchitect 4 -> 2, WallDefensiveGateArchitect 4 -> 2), 0.1 ms.

The finish frames there: 19.2 ms, then 6.3 ms.

## For the next tester

- **The test save has a gate and a log wall of its own**, at (674, -697) and (630, -693), beside the rounds' flat place. So each load has a `Point lists:` line, and "without a gate: no such line" can't be read in it.
- `tests/rounds/99_point_lists.py` is T-2648's steps as a round: `python scripts/play-round.py 99 --by tester-1 --main --alone --only gate slot kept`, then `--only kinds`. **Never played yet**: expect a mistake of its own. The holes are made by the game's `AddSquareHole`, called over the bridge on the finished floor and roof; whether they show was not tried.
- It needs slot 1 in saves folder 0 (a copy of slot 5), the test settings (`tools/prep.py`) and Steam closed. `tools/restore.py` puts back from a copy of the config, plugins and patchers folders in `C:/ForestCopies/t104/start`, to be made first.
- The kept swollen state: `C:/ForestCopies/kept/e2e-show-taking-src.fosave`.

## The PC afterwards

v0.24.528's released files and updater, config byte-equal to the start (117 files), saves equal (the two `Slot5.e2e-backup` folders seen at the start were tester-2's and are gone, not by me), `runner.txt` lists the live site's line only.
Game closed, Steam runs through explorer.exe, locks free, my copy of the config deleted. Nothing was sent to speedrun.com or the live site. No evidence recorded in the task file.

`window-size.py`, whole (read 2560x1664, not full screen, through WMI afterwards; no write was needed, the size had not changed):

    window size: the author's window size is kept: 2560x1664
    window size: the author's window size is 2560x1664, as it was
