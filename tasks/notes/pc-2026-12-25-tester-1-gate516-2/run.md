# The gate of v0.24.516, session 1 again: what was left (T-2120). "tester-1", 25 December 2026, from 21:06 UTC

Commit 6f0fbfaf0 (calls itself v0.24.515), Dev build, both files, main install, slot 5 (folder 0), 1920x1080, uploads off, RecordActors on, god mode on, **enemies on**.
Steps 1 to 4: `../pc-2026-12-25-tester-1-gate516/run.md`.

## A plain RESTART with a Full load of a surface start with cannibals: PASS, 4 of 4

`e2e-g-cld` (Full load, first move), from another place whose game had 21 live ones (`tools/pr.py`, `pr2.py`; places compared with the `enemies =` line of the savestate).

- 11 captured, 11 live after the load, each within 1.1 m of its captured place (the 1 m is those captured in the air, put on the ground), none extra. The same 3 s later, the world waiting. Counted in 4 loads; places compared in 3.
- By handle, one load: 2 and 7 s after the first move all 11 are still live. 7 others have come, all more than 750 m away (3 to 9 in the four loads).
- The log each time: `enemies - the game's setup held (asked 0.7 to 0.8 s after in game); the captured ones placed 0.9 to 1.0 s after in game | families: setup run, 5 rebuilt | positions: 11 of 11 placed`, held 1.0 s. No `SetupHold` line, no exception.
- v0.24.515 (Dev build of its tag, same script, 2 loads): the same, 11 placed, all 11 kept, 9 and 7 others more than 720 m away after the first move. So the others are not new.
- Picture: `restart-cannibals.jpg` (left waiting, right 3 s after the first move).

## T-2515 steps 5 and 6: PASS

Enemies on, axe in the hand (`tools/g9f.py`).

| | hold | after |
|---|---|---|
| 5: WATCH `e2e-g-ld2`, ESC once the camera is on | 1.1 s | own game back 0.99 s after the replay, axe in the hand, bag the same, 21 of 21 own cannibals placed |
| 5: plain RESTART with a Full load | 1.0 s, 4 of 4 | above |
| 6: `ReplayKeepsOwnGame` off, ESC at 1.5 s in the load | 1.0 s | `not started - cancelled`, the axe back in the hand, bag the same; the setting put back on |

## T-2515 step 8: PASS, twice from land and twice from the water

`e2e-g-i1` (`start = item 78 change`, two logs in the start; `tools/h10a.py`, `d8.py`): each RESTART logs `Run 'e2e-g-i1': armed after start-state restore (start: item 78 change).`
State Armed, both logs carried, still so 5.5 s later. One log dropped with the game's Drop: Running, clock on (`step8-drop.jpg`).
`h10.py` prints an error for the split count: `Run.Recorder` has no `Splits`. The clock stood at 0.00 while armed.

## T-2515 step 9: PASS

By real mouse and keys, on a new first-input spot `e2e-g-i4`: Practice > EDIT > Clock > ITEM > PICK AN ITEM, typed LOG, clicked it; the file says `start    = item 78 change`.
RESTART by its button: armed, 0.00, still so 5.5 s later. One log dropped with a real G: the clock runs (`step9-by-hand.jpg`).
