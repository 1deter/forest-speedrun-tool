# Small sessions O, P and M. "tester-2", 2026-12-31, from 05:29 UTC

Dev build of 25ac61eee (it calls itself v0.24.534), test copy 2, slot 5, alone on the PC. Every start through `pc-2026-12-31-tester-2-abc/tools/round-looked.py`: nothing loaded before the slot list was looked at, ANONYMOUS each time (`slot-list.jpg`). Whole output: `output-*.txt`.

| Step | Result | What was seen |
|---|---|---|
| O. 99 `--alone` | PASS, 24 of 24 lines, the pictures right | gate: 2 points over 10 RESTARTs and 6 WATCHes, states within 0.09 %, no growth line. It turns and shuts after RESTARTs and after the slot (`gate.jpg`: as built, turned, back; above after RESTARTs, below from the slot). Swollen state of 10.2 MB: cut to 2 points in 2.8 ms, the next capture 416 KB. Seven kinds of building the same after 3 RESTARTs, 2 WATCHes, a Full load and the slot (`holes.jpg`: floor and roof, at first, after the Full load, after the slot) |
| P. 7 `--alone --only 1`, first play | **1b FAIL**, the other 6 right | longest frame from the finish 58 ms, limit 50 |
| P. 7 `--alone --only 1 2 3`, step 1 again | PASS, 7 of 7 | 45 ms; `.run.fpk` there at once |
| P. step 2 | PASS, 8 of 8 | sent packed, 3468 KB as 295; the local site has it; longest frame 27 ms, the send's own step 2.6 ms, begun 201 frames after the finish |
| P. step 3 | PASS, 7 of 7 lines; picture 3f right but for a flame, see below | a run finished just before the game closed is there; the pin, the cleared times, WATCH from TIMES after a new start (`watch-pairs.jpg`: left the run, right the replay; bag, fight 2, bomb 2, fight 3) |
| M. 22 `--alone --only 9n`, twice | 3 right, **2 FAIL**, the same both times | see below |

A game closed right after a finish (T-2670's other line) was not played again, as the plan says: right on f88a84e95, `pc-2026-12-30-tester-1-gate530a/run.md`.

## The first finish (T-1234)

| | Frame, ms | Ours, ms | Save, ms |
|---|---|---|---|
| first play, first finish of the start | 58.2 | 48.9 | 9.1 |
| second play, first finish of the start | 45.1 | 36.3 | 6.7 |
| second play, second finish (step 2) | 26.6 | 21.2 | |

The plan's numbers to compare "ours" with: 24.5 without the tracker, 39.5 with it. Both first finishes are above the 24.5 here with the tracker off, the second finish is not. The steps the log names add up to 16.6 ms of the first play's 47.3 in update; what the rest is, no line says. In the first play I cut pictures and read git's log on the PC while the run went; not shown whether that reached the finish. So T-1234 stays open.

## A flame only in the replay (step 3, fight 1)

`flame-only-in-replay.jpg`, left the run at 9.238 s, right the replay paused at 9.245 s: a ball of fire at the left edge that the run's picture does not have; enemies and trees alike. The run had 8 thrown things and 2 explosions in it. What burns was not found out, the run's files are taken away by the round. Seen once.

## The two commands of 9n (T-1443)

- `cutdowntrees 50` works (the same numbers in both plays), the line is the script's fault: the answer is "Removed/Cut down/Total trees", 36 / 27 / 8628 before and 36 / 78 / 8628 after, so 51 more cut. `quiet` in `22_game_commands.py` reads the first number, it wants the second.
- `terrainpixelerror` does nothing that lasts: 37.8 before, after `200` and after `5`. By IL `DebugConsole::_terrainPixelError` sets `Terrain.activeTerrain.heightmapPixelError`, and `PlayerPreferences::Update` writes the option's own value over it every frame. By the plan it goes on `ConsoleCommands.Never`, as a task of its own.
- Rain: Raining, Heavy after 38 and 37 s, but the picture shows only a few thin streaks in full daylight. `poison`: health 100 to 90 and to 89 in 15 s. `spawnmutant armsy`, `killclosestenemy`: right.
