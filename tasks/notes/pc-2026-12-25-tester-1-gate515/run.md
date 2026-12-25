# The gate of v0.24.515, session 1 (T-2117 items 1 to 3): PASS. "tester-1", 25 December 2026, 11:38 to 11:53 UTC

Commit 8c6346bed (calls itself v0.24.514), Dev build, both files, game copy 2, slot 5 (folder 0), 1920x1080, uploads off. God mode and no enemies on unless said.
"right" = `_logs`, both shoulder models, `logHeld`, empty right hand as the start has it, read about 5 s after, with a picture.
"bag" = every item and amount compared with a RESTART from land to the same start. "ground" = `Log(Clone)` within 10 m (the count was checked: two logs dropped by hand read as 2).

| `T-2514.md` | State |
|---|---|
| 1, swimming, RESTART to two logs, 3 times | **PASS** 3 of 3: two logs, bag the same, ground 0. Log line now `logs 0 -> 2`, never an "after N s" |
| 1, to one log; and with the head under (`Diving` true) to two | **PASS**: one, two; bag the same for the first. The second's bag was not read (my script ran out of time) |
| 3, Full load to two logs: from none, from two, from swimming, from the title | **PASS** 4 of 4: two logs, bag the same, ground 0 |
| 3, Full load to one log | **PASS** |
| 4, Full load to suit, lighter and two logs | **PASS**: suit worn and shown, lighter in the left hand and lit (`step4-lighter.jpg`: Quick load, Full load, 5 s later), two logs. Log: `the hands came up 0.5 s later` |
| 9, no own logs, WATCH a run with two, left by the switch and by ESC | **PASS**: 0 logs, axe in the hand |
| 9, two own logs, WATCH a run without, ESC | **PASS**: two logs; both dropped, the axe comes back |
| 9, RESTART 2 to 0, 0 to 2, 1 to 2 | **PASS**, right from the first frame read |
| 9, WATCH a run whose start is a Full load with two logs, ESC: own none, own two | **PASS**: none and the axe; two. Bag the same, ground 0 |
| 9, `ReplayKeepsOwnGame` off, that run, ESC in the load | **PASS**: no logs, axe in the hand |
| 9, off, ESC 0.83 s into the replay | **PASS**: no logs at once and 5 s later, axe in the hand. Log: `logs 2 -> 0, Axe Plane (equipped)` |
| 9, setting on, ESC in the load (not on the list) | **PASS** |

| `T-2117.md` item 3, the rest | State |
|---|---|
| Damage after a replay (`Stats.Hit` 10, god mode off) | **PASS**: in the replay 100 stays 100; 3 s after its end 100 to 90, again to 80. For a Full load start, a Quick load start, and after ESC in the load |
| First-move spot with two logs, reached from the water | **PASS**: held with the world stopped and the logs up, still held over 3 s later, clock 0.000; starts at the first input ("hold ended (Input)"), he walks carrying both |

Exceptions in the log: 0.

## To know, no fault of the list

- ESC in the load: about 1 s after the load the right hand is still empty, the axe is there at the reading 5 s later. Both with the setting on and off. The moment itself was not timed.
- With `ReplayKeepsOwnGame` off the axe comes back red with blood after both ESC cases, with it on it is clean (`step9-replays.jpg`, row 3 against row 4). Not looked into, not compared with v0.24.514.

## Still to play before the release (T-2117)

Session 2: items 4 to 6 (T-2564 also in the Release build). Owed, not blocking: session 3, and `T-2514.md` steps 2, 5 to 8 and 10.

## The PC after it

Game closed, slot 5 byte for byte as at the start, the copy's config put back, its lock free, window size 2560x1664, Steam running. The copy holds this commit's Dev build.
The main install was not touched: v0.24.514's release files. The test spots are in `C:\ForestCopies\gate514-spots`, two new: `e2e-g-fm2` (two logs, first move), `e2e-g-ld2` (two logs, Full load, first move, with a run).
Scripts in `tools/` run beside `lab.py`, `k.py`, `n1.py` to `n3.py` of `pc-2026-12-25-gate514-c/tools` or `...\s\167123434733\scratchpad\g\t`.
