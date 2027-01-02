# Sitting 17 and T-0953's memory: tester-2 (a fresh one), 2027-01-02

Dev build of b50dc4814 (main e71600251 = v0.24.554 and notes), test copy 2, slot 5 (the list looked at before each start: ANONYMOUS), `alone`, sends to the round's own local site only.
Three starts: both files, the run file alone, both files with the allocation tracker. Pieces in `tools/`, everything printed in `output.txt`.

## Sitting 17

| Task | Result | Seen |
|---|---|---|
| T-1223 | **PASS, closed** | One liberty cap taken in a run without a start state, WATCHed 18 m off with the cap standing: `1 found here now (1 pickup(s) by their scene object)`. What it holds is `MushroomLibertyCap(Clone)` (`LOD_PickUps`), hidden after the take, not before. In the pictures the cap itself is behind his arm (`caps.jpg`: run, 18 m, 60 m; its key shows before the take and not after); the cap was seen on 2027-01-01 |
| why it was 0 | answered | The mushrooms are the pool's (`Pool_Greebles`) and exist only near the player. A run with a start state puts the watcher back at its spot before the count, 1.4 km from them: `Not here yet`. Neither last sentence (`Views that hold more`, `Another item's scene object`) came. From 60 m: 0 too, found later by its pickup, hidden after the take. The scene object: `High` = `M_libertycapclustertall`, its pickup `mushroomTrigger` (`AlternatingPickUp`, item 276), `_destroyTarget` = the view's root, so every renderer goes with it |
| T-2295 | **PASS, closed** | Round 30 step 3: played into the bush, and jumped back into it and played 0.8 s: both as in the run (`bush-in.jpg`), no bush script named |
| T-2153 | **PASS, closed** | A fern: at its edge, in its middle, past it, and jumped back into it: as in the run (`fern-down.jpg`: run and replay in pairs, the jump last). `touched` True in the run |
| T-1228 | **PASS, closed** | `watching 68 of 68 kinds (62 calls)`, no `CutBush2` named. Fern: its leaves part and fall (`fern-fly.jpg`, 0.2 s apart). Sapling: falls as its two sticks (`sap-fly.jpg`). Bush and tree by round 30 step 1, all its reads pass (`cut.jpg`) |

**Seen beside it, known (I-0423):** the burst of leaves of a cut sapling (`LeavesBurst(Clone)`, particles) is missing in the replay, `slow.jpg`, left the run, right the replay.

## T-0953, memory

Report off / on / off / on, standing still, the second 30 s of each window (the first holds the start). `overlay +` of the `Perf` line, KB/s:

| | off | on | off | on |
|---|---|---|---|---|
| the run file alone, as before: a new game each, the same place | 93.5 | 65.2 | 78.5 | 79.1 |
| both files, tracker on from the start, a practice spot | 23.3 | 15.8 | 23.0 | 16.2 |
| the tracker's own sum for the overlay, same windows | 15.4 | 14.5 | 14.8 | 14.7 |

- The report adds nothing that can be told from the noise. The 28 KB/s of the last sitting was one window each way; here the first pair differs by as much the other way round.
- `System.Boolean` is in none of the lists, on or off. They name the 15 largest kinds, the smallest about 0.6 KB/s; one a frame would be several KB/s.
- That the report really ran: `_perfSampler.Active` False / True, read in the second pair only (the first pair asked at a wrong place).
- The tracker sits in the practice file, so it can't be had with the run file alone. The overlay tick was 0.07 to 0.09 ms in all eight.

The task stays open: the `restart` row.

## Not played

Sitting 20 (T-1226, T-2010): not begun, the time was up.

## For who plays next

- The real E took no mushroom in `b3`; `hold Take 1.2` under the game's own prompt did (`b4`).
- After a jump of some hundred metres on the bar the first picture can lack the near plants: wait 2 s (`fern-fly.jpg`, first).
- `S.moment` takes about 1.8 s of the run: for pieces that fly, slow the game (`a9`) or step the replay (`a6`).

## The PC afterwards

Each start ended by the scripts with exit code 1: the known 1920x1080 line. Copy 2 holds both Dev files. Saves put back from `C:\ForestCopies\keep-tester2-0102-s17`. Window read again after the last game had closed.
`AllocationTrackerAtStartup` is false again. No game option touched. Website token empty. Steam running, not restarted. Locks free, `game-copy.py off` run.
