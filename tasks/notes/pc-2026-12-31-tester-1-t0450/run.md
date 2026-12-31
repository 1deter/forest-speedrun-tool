# T-0450 in the game, on b99c10d72: the game test for v0.24.539. "tester-1", 2026-12-31, 10:55 to 11:14 UTC

Dev build of b99c10d72 (it still calls itself v0.24.538), main install, exe start, slot 5 of folder 0, the slot list ANONYMOUS seen before each load, reports, uploads and sends off, `RecordActors` on.
`output.txt` = what the pieces printed (long lines cut), `tools/` = the pieces (after p0 and q1 of gate537 and n0 of t2840). The club is a burnt cannibal's; stick and rock by `FakeDrop`.
Each check reads every club, stick and rock at the scene's root within 9 to 14 m: one of each kind wanted, within 0.1 m of its captured place.

| Step | State |
|---|---|
| 1, Full load, then RESTART three times | **PASS** (`steps-1-to-3.jpg`). `re-made 3 copy(ies) the load cleared (Club x1, Stick x1, Rock x1)`; then `removed 0 item(s) made since the capture` three times, the same three objects each time, 0.00 m off |
| 2, taken with the game's Take, RESTART | **PASS**. Stick and club twice, club and rock twice, each into the bag (one more there) and gone from the ground; all three at their places after each RESTART and could be taken again |
| 3, one more stick, one more cannibal's club, RESTART | **PASS**. The state's three alone; the next RESTART too. The log says `removed 4 item(s)`, not 2: `Feather x2, Stick x1, Club x1` (birds lose feathers when I land on them) |
| 5, no Full load since the capture | **PASS**. A new state in the running world: club, stick and rock gone from the ground, two RESTARTs, all there (this stick did not reach the bag) |
| 5, a state with the club taken, and the first | **PASS**. No club, club, no club |
| 5, before and after a club fell | **PASS**, club really taken before (`step5.jpg`). Without a Full load and after one: no club, club, club; the last one could be taken again |
| 4, after a new game start | **PASS** (`step4.jpg`). Nothing lay there; RESTART was a Quick load (162 ms): `re-made 3 copy(ies) gone since the capture`; two more: there, nothing re-made. All three taken, RESTART: there |
| Start and loads | **PASS**. Two clean starts with a slot loaded, 3 Full loads (13 to 14 s, 3 s of it my wait), 16 Quick loads and 20 RESTARTs (161 to 208 ms). No exception, no error of the plugin's in either log |

The log's warnings: `isBatchMode`, `FirstPersonCharacter not found yet`, and Unity's two known lines (`GameObjects can not be made active when they are being destroyed` at a Full load, `SteamAPI_Init() failed` from an exe start).

## What limits this

- Steps 6 (the timer) and 7 (WATCH) were not asked for and not played.
- In the first tries of step 2 the bag was full of sticks and rocks, or E took the wrong thing; in the first round of the last part of step 5 the club was not taken. They were played again with a surer `take` (s2d, s5e, s5f); the first tries are in the output, their loads came out right too.
- Step 4: my first restart of the game went to the title screen, where my piece would have loaded slot 1 instead of 5. I answered `no` at the slot list, nothing was loaded, and the hands closed the game. For the second start the kept state files were copied back and the same spot written again, as the hands clear their spots at the end. So the state is from the earlier game start, the spot entry is new.
- v0.24.538 was not played beside it; the fault before the mend is `../pc-2026-12-31-tester-1-t2840/run.md`.

## The PC afterwards

v0.24.538's two DLLs installed (sums equal to the release's), patcher and denis's config (117 files) as at my start, saves 0 of 48 changed, window size 2560x1664. Game closed by its own exit, Steam runs and was not restarted, locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. The hold of jovial-shaw-50e7e6 not touched. No crash. Nothing sent to speedrun.com or the live site.
Pictures, logs and pieces: `C:/ForestCopies/t136`; my copy of the config there is deleted.
