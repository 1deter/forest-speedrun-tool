# PC tester-2, 2026-12-24 13:50 UTC on: copy 2, 0e6a4fc17 (Dev build, calls itself v0.24.505)

Folder 0 (slot list says ANONYMOUS), slot 5, sends off, keys empty, `RecordActors = true`. Files `C:\ForestCopies\t70` (tools from t69).

## Item 11, step 0: FAIL, T-2331 comes out

`tools/an1.py`, `an2.py`, read by `anr.py`: a fixed free camera at 690,110,-693, twelve live land animals asked for around the watcher's body (some calls gave none), one sample a second.

| Behind the body (samples behind) | Hidden (WATCH e2e-hitC, 60 s) | Control (WATCH e2e-burnB, not touched, 60 s) |
|---|---|---|
| boars, animator off | 44 of 48, 48 of 52 | 0 of 53, 0 of 61, 0 of 21 |
| squirrels | 57 of 57 | 2 of 49, 0 of 44 |
| raccoons | 54 of 54 | 18 of 61, 17 of 42 (only while out of the camera's view) |
| deer | 57 of 57 | 25 of 56 (the same) |

In one replay, 10 s hidden and then 10 s with only the hiding stopped: squirrels and a boar that stood still moved again.
Cause, from the game's code: `animalAI.Update` switches the animator off when the animal's renderer is not visible, it is over 10 m away and more than 90 degrees off the player's facing; crocodiles are exempt.
In front of the body all kept moving; birds too. None seen to vanish because of it. Geese not tested (`newGooseAi` reads the same flag).
