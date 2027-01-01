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

`tasks.py` refused to confirm both (evidence `--by tester-2`), so they stay open with their evidence.

## Sitting 3a, in part: the run file alone, a second start (`run-file/`, picture `run-file/line.jpg`)

The run file alone, at the title, on round 1's local site; site token empty. 15 pieces. No practice module in it.

| Task | Result | Seen |
|---|---|---|
| T-1441 | 1 in part, 2 and 4 PASS | **1.** A click on the row, F9 (a real key): the row says F9 with a reset mark; F9 opens the line, `/` does not. Reset by the mark: `/` opens it, F9 does not. NOT seen: the same after a new start of the game. **2.** `open edit hud` without quotes: Edit HUD open. **4.** `goto`, `watch`, `noclip`: `No command "..."`. 3 (AltGr) not tried |
| T-1442 | 1 and 4 PASS | `bind ` lists the free keys, X among them. **1.** `bind x open settings`; the letter in the open Plane spawn list goes into its filter (`X`, NO MATCH), no page opens. Without a list X opens Settings. **4.** `help` lists the commands; `alias kit open settings`, `kit`: Settings. Unbound and unaliased. NOT played: 2 (in a run), 3 (a practice line with the game closed) |
| T-1016 | 2 deaths of 3 PASS | The line open, the pointer at the top left: RESTART (the save loads again) and DEFAULT, first death (he wakes in the cave): pointer at its corner, seen, free, the line still open. NOT seen: the swing (the axe did not come to the hand), the death that ends at the title, the log line |
| T-1068 | NOT played | |

- Piece 3 printed `/ opens: True`: my helper's fault (it toggled a line that was closed already). Piece 5 is right.
- **The sitting's page is wrong about T-1016:** after the first death he hangs on a rope in the cave, and a hit does nothing (28 health before and after, line open or shut) until the player has lit the lighter, taken the axe and cut himself free. The line must be shut for that, so it can't stay open the whole way. I lit the lighter and stopped there.
- In the log of the RESTART death: the plugin's `Quick-load: account and achievement listeners not subscribed again`, beside `Steamworks is not initialized`. This start had no Steam.

## Left

T-1441 1 after a new start, and 3; T-1442 2 and 3; T-1016's axe and the death that ends at the title; T-1068 whole.

## The PC afterwards

Both games closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed (backup `C:\ForestCopies\keep-tester2-0101-545b`, kept), `game-copy.py off` run here.
Copy 2 holds the run file of 619f3f0cb alone now: deploy before the next test with both files.
`play-hands.py` ended both starts with code 1 for the known line about the saved window size (1920x1080).
The runs, spots and savestates made here stay in copy 2. No picture of Settings > GENERAL was taken.
