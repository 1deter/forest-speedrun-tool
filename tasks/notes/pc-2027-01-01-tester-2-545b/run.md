# Version 545, second part. tester-2, 2027-01-01: T-2855's mend, T-2854 step 2, the loads

Dev build of 619f3f0cb (it calls itself v0.24.544), both files, test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, website address a local one, site token empty.
One start, 21 pieces (`tools/`, `pre.py` goes before each), no crash. All printed: `output.txt`. Pictures: `loads.jpg`, `camp.jpg`.
Places as in the first part: surface (650, 95, -693), cave (1284, -70.6, 612.9); the savestate `t545b-away` (620, 95.05, -693) captured standing, the run `e2e-t545-c` made anew.

## T-2855: steps 1 to 6 PASS

Without the mend, in the first part: all 16 loads fell, 5 of 12 over a replay stayed in the ground.

| Step | Result | y, Grounded, `fall ended` in the load's line |
|---|---|---|
| 1, a surface savestate over a replay's cave moment (decides) | PASS, 8 of 8 | 95.05, True, none, each time |
| 2, the same, really standing in the cave (decides) | PASS, 6 of 6 | 95.05, True, none, each time |
| 3, Quick load and checkpoint over a cave moment | PASS, twice each | At their places, none. `Grounded` False while it says WAITING FOR THE FIRST MOVE; after one step True at 95.05 and 95.13 |
| 4, a savestate made in a cave | PASS | From the surface, in another cave, over a replay: on the cave floor at 67.92, True; no `ground solid` in the line. On foot out through the door: 68.28, True, 6 m further 69.18, True |
| 5, a surface savestate on the surface | PASS | 95.05, True, no `ground solid` (4 loads with no wait on; the others below) |
| 6, a death in the cave, reload in place | PASS, twice | 95.05, True. The second line has `fall ended (0.0 s in the air, 0 m/s)`: no fall |

Every line of 1, 2, 3 and 6 says `the ground solid before the load`. `dropped ... into the open ground` never came. `problems 0` in each line I read.
Step 6: the first death of the game both times (the capture), On death = Reload the save, in place; both settings put back.

**Not this fault, but it looks like it:** a surface savestate loaded while a start waits for the first move leaves the wait on: y right, `Grounded` False until he moves (two readings in pieces 8 and 14; done on purpose in 16: False after 3 and 6 s, True after a step). Loaded with no wait on, from the same snow camp: True. Whether a savestate should end that wait is not for me to say.

## T-2854, step 2 once: PASS

At the snow camp, one of five meds taken, WATCH at once from beside it, begun just before the run's cave, played into it: the camp's zones gone. After ESC other ids, the taken one still gone, the other four and all coins as before. Log: `2 plant zone(s) put back as they came in again`.
The printed `SEED OR MARKS DIFFER` for the meds is the taken one's mark going from 253 to 255 as the replay began: right.
The coin I meant to take was not taken (he stood too far off), so this is one thing from one zone.

In `camp.jpg` the ground at the right is bright after ESC and was not before. I take it for sunlight. A second WATCH there, 17, looked alike before, 1 s and 7 s after.
The hour was 23.38 before that second WATCH and 24.34 after it. I did not look into it.

## A clean start, a Quick load, a Full load: PASS

Started, loaded slot 5 by the script. Quick load 170 ms, `problems 0`. Full load in game after 4.9 s, 95.05, Grounded.
The whole log, 4295 lines as of the Full load: no error and no exception of the plugin's. Warnings: HarmonyX's `isBatchMode`, `FirstPersonCharacter not found yet` at the start, SteamAPI_Init (a start without Steam's launch).
