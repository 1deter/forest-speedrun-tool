# The rest of the game test for v0.24.538, on 2e142bf0e. "tester-1", 2026-12-31, 09:41 to 09:55 UTC

Dev build of 2e142bf0e (it still calls itself v0.24.537), main install, slot 5 of folder 0, the slot list ANONYMOUS at each of three starts, reports, uploads and sends off, `RecordActors` on.
Goes on from `../pc-2026-12-31-tester-1-gate538/run.md` (steps 1 to 3). `output.txt` = what the pieces printed, `tools/` = the pieces (after p0 and q1 of gate537; L is gate537's).

| Step | State |
|---|---|
| T-2839 step 4, the run's own bodies | **PASS**. A run (spot without a start state) that burns a cannibal and kills a tortoise. Its replay has each body once, at the run's place. Watched with the real bodies where they fell, then with both moved 2.6 m aside so that a double would show: none, from the runner's eyes and the free camera (`step4-cannibal.jpg`: run, replay, own body aside, replay; `step4-tortoise.jpg` the same). One copy of each kind in the scene; log `4 copy(ies) for 4 recorded actor(s)`, `nor 2 bodies and pieces of the dead`. Own bodies at their places after it |
| Four Quick loads, one Full load | **PASS**. 184 to 190 ms, all 0.00 m off; Full load 10.2 s (3 s of it my wait), 0.00 m off |
| The log, from the save's load on | **PASS**: no exception, no error of the plugin's. Unity's two known lines (`GameObjects can not be made active when they are being destroyed` at the Full load, `SteamAPI_Init() failed` from an exe start) |
| T-2839 step 5, ten bodies | **PASS** (`step5.jpg`). Frames counted over 4 to 5 s, no pictures in between: 2 bodies 340 live, 347 in the replay; 10 bodies 287 live, 294 in the replay; again (9 left) 289 and 296. The bodies cost the game itself; the replay is no slower than the world outside it. The free camera saw none of them |
| T-2207, `49 --only 3` | **PASS**, 14 of 14. Tool on its mock place at 1080p; the grey line's middle 42.4 px under the version's (the mock's 42) (`updates.jpg`, left) |
| T-2207, `56 --only 1f` | **PASS**, 16 of 16. At 2560x1664 CHECK FOR UPDATES stands under the version, the grey line and Tool below it (`updates.jpg`, right) |

## Seen besides, not settled

- In that replay the recorded cannibal hangs about a metre over the grass at 8.5 and 8.7 s, just before or as it was lit; at 8.9 s it is at the ground. The run has no picture of that moment, so whether it leapt there in the run too is not known. My read of its height gave only the copy's root, 0,0,0.
- The own dead tortoise was gone from the world a few minutes after its death, between two perf looks. Why was not looked into; after both step 4 replays it lay at its place.

## Limits

- Both rounds end with exit 1 only for the known PROBLEM line about 1920x1080 (the app's own copy of the registry); the real size was 2560x1664 before and after.
- The frame counts are averages; the reader of single long frames answered 0.0 each time and is not used here.

## The PC afterwards

v0.24.537's two DLLs are installed (sums equal to the release's), patchers and denis's config (117 files) as at my start, saves 0 of 48 changed, window size 2560x1664. Game closed by its own exit, Steam runs and was not restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. No crash. Nothing sent to speedrun.com or the live site.
Pictures, log and pieces: `C:/ForestCopies/t133`; my copy of the config there is deleted.
