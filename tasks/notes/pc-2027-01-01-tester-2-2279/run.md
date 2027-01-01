# T-2279 and T-2278 in game: tester-2, 2027-01-01

Dev build of 7f199f022 (the coming v0.24.548, calls itself v0.24.547), both files in test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site. One start of the game. All printed: `output.txt`; pieces: `tools/` (`tools/do.sh <piece>`). States captured with this build: `e2e-t2279-sleep` (five sleepers), `e2e-t2278-calm` (the five asleep and three awake 20 to 30 m off, captured 0.3 s after they were put there; whether one had noticed him was not read), `e2e-t2278-awake` (ten awake, fighting). The clean-up of the hands removed them.

| Step | Result | Seen |
|---|---|---|
| T-2279 1 (decides) | **PASS** | `toNoise` sent to each new body: 0.68 to 0.78 s, 0.26 to 0.35 s after the placement, and 0.31 to 0.41 s on the first RESTART after a Full load. All five `sleeping` and lying as captured in the wait and 5 s into the run, 3 of 3; the log: `5 woken as they were placed (first seen in randomWait / setSleeping), put back 5 time(s)` (`noise.jpg`). On the first RESTART after the slot the noise went to the old bodies, so that one counts only as a plain one: right |
| T-2279 2 (decides) | **PASS, 5 of 5** | One sleeper of the state made a kind its family never spawns (`tools/miss.py`): `1 not spawned`, 1.50 s. The other four asleep in the wait and 5 s into the run. The first after a Full load: 3 had woken by themselves (`walkToNoiseSource / wait`), all put back: the fault of 577aacfb5, mended. Another: 1 woken, put back. The third had the noise by script (`missing.jpg`). First after the slot with this state: not played, the state was made later |
| T-2279 3 (decides) | **PASS, 3 of 3** | Run past, then at them: the whole family up, he is hit. Twice a swing of the axe right after the first move: 115 to 15 health, all up within 3.5 s, he is hit back (`hit.jpg`). In the first of the three the health was not read |
| T-2279 4 | NOT READ | The held key of the script started the run at once |
| T-2279 5 | PASS with sleepers alone (2), see A | |
| T-2279 6 | not played | |
| T-2278 1 (decides) | **PASS, 7 of 7** | In the wait each `_BASE` 0 to 2 degrees off the state's `turns` line, 3 to 10 awake ones each time; two of them the first after a Full load, one of these with sleepers near by (`turns.jpg`). `_BASE` read a few frames before the capture agrees with the file: 255.7 / 252.9, 67.9 / 67.9, 166.4 / 166.2, 74.8 / 72.3 |
| T-2278 2 (decides) | **PASS** | 2, 5 and 10 s into the run: who runs 4 m and more in 0.25 s faces where he goes, 0 to 10 degrees (three in a turn: 31, 38, 66). Shorter steps, up to 3 m, at any angle, backwards too: in the fights. He is hit in each |
| T-2278 3 (decides) | **PASS** | World stopped by script 0.8 to 1.1 s after the placement: 0 degrees for every awake one, 4 Quick loads (one into the fight) and a Full load; they move off by themselves within 2 to 5 s. See B |
| T-2278 4 | PASS | Sleepers as captured in the same states |
| T-2278 5, 6, 7 | not played | |

RESTARTs looked at: **21, right 21** (14 with sleepers alone, 4 with both, 3 with ten awake).

## A. Sleepers beside awake ones, a Quick load with no wait

All asleep as captured at 0.8 to 1.5 s in the 5 Quick loads and the Full load read there. Then the family got up in 5 of 9 (the log's `0 of 5 asleep`, `walkToNoiseSource` at about 3 s): a fight was going on round him before the load and the awake ones come. That is after the 1.2 s the mend covers. Whether it was so before this build was not played. With sleepers alone: asleep 6 s later, 2 of 2, one of them with `5 woken, put back 5`.

## B. The first 0.7 s after a load with no wait

The new bodies stand in a group at the camp, 5 to 13 m from their places, until about 0.7 s (Quick) and 0.8 to 0.9 s (Full) after `PlacedTime`; then they are on their places, turned right. So the notes' "turned at 0.5 s" can't be read at 0.5 s. During a wait for the first move it is not seen. Likely the game's own spawn routine, not looked into, nor whether it was so before.

## The clean start, loads, log

- First start: loaded slot 5, no `[Error]` line of the plugin in the whole game.
- From the game: once `NullReferenceException ... mutantSearchFunctions.setToRescueRunPos` in a fight (not in earlier notes), once the pair `'toTrack' couldn't be started` on an inactive cannibal (known), twice `A Pool with the name 'Trees' not found` at a Full load (known).
- Full load 6.9 s with the sleepers, all right after it; seven in all.
- Quick load: 197 ms with the sleepers and 194 to 231 ms with both (all in-place loads and RESTARTs of the game: 167 to 231, twice 325 and 345). The builds before: 166 to 248, a few of 302. Not longer.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Save folder: 0 of 48 files changed (`C:\ForestCopies\keep-tester2-0101-20`, kept). Window size put back and read: 2560x1664; the round's `PROBLEM` line about 1920x1080 is the known one. The game's options not touched. Copy 2 holds both Dev files of 7f199f022. A second start was begun by a slip and ended before the game came up; its two locks were freed.
