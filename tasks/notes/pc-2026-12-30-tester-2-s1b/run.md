# Session 1 of the 1.0 plan, by hand, second part: round 25 steps 3 to 5, round 26. "tester-2", 2026-12-30, from 13:18 UTC

Dev build of afffe411e (plugin code = 47d68c1c3, v0.24.530), test copy 2, slot 5, 1920x1080, Steam closed, no other game. Saves folder 0 and
`SteamAPI_Init() failed` read before the load. Real clicks and keys unless "bridge" is said.

| Round, step | Result | What was seen |
|---|---|---|
| 25, 3 Go while a replay loads | PASS (`go-load.jpg`) | WATCH by a click of a Full load start, Go (bridge) three times: "Still busy."; the typed `goto`: "NOT MOVED a load or a restore is running"; the replay plays, ESC: same place, same bag |
| 25, 3 with a keycard | PASS | cave run whose start holds a keycard (1 there, 0 of his own), Go while LOADING THE CAVE stands: no replay, surface, own axe, 0 keycards; three more tries just after the walls came: the same |
| 25, 3 the script's own lines | PASS, all | Go with and without a start, a broken start file, a restart that restores |
| 25, 4 near cannibals | PASS (`fail-cannibals.jpg`) | `Failed` twice: own view, body, time 1, walks 3.1 m; the cannibals stand where they were and run on. Sound not listened to |
| 25, 5 berry bush | PASS (`bush-keys.jpg`) | in the replay E, SPACE, TAB, F do nothing; after ESC each works. This game's keys: TAB inventory, F book |
| 25, 5 no harm | PASS (`hit-after-esc.jpg`) | god mode off, cannibals: 100 all through the replay, hit after ESC; noclip the same |
| 26, 1 the bar | PASS (`bar.jpg`, `bar-end.jpg`) | five marks at their times, timer, no notice, no status block; GATHER STICKS 20/34 away while the bar shows, back after ESC |
| 26, 2 inputs | PASS (`inputs.jpg`) | Show off: W drawn, white while held, 2 hides it, nothing after ESC. A run without inputs: grey, says why. It was a run of 22 December with its inputs taken out; no real one from before v0.24 is on this copy |

Seen, no fault: the window has no GO button and no Map page any more, so "Still busy." has no place to stand; a player's way is the typed `goto`.

Closed: T-0819 T-0820 T-0973 T-1100 T-1102 T-1130 T-1357 T-1360 T-1420. Nothing failed, no new fault. The session's context cap was reached here, after 26 step 2.

## Left of session 1

- 26: step 3 (T-1180 T-1188): V, the bar's words, the real wheel over the border, R and F7, SPACE at the end, Views > REPLAY's Camera. In this copy
  F7 is `run.startNewGame` and R `replay.restart`; bind the spot's restart to each for T-1180's line.
- 26: step 6 (T-2030 T-2250): a new run with the ghost tint changed, T-2030.md 1 to 4, T-2250.md 1 to 3.
- T-1284 and T-1251: the ONLINE top time against round 17's local website (`hands.py 17`), not tried.

## How to go on

As in `../pc-2026-12-30-tester-2-s1/run.md`. Its `cap.py`, `win.py` and the rest are ready in `C:/ForestCopies/t2-533` (`HROOT=<worktree> python hands.py 24`, then `do.sh`).
Send `lib1.txt`, `lib2.txt` (without its first `click` line), `lib3.txt`, then `R25.make(r)` or `R26.long_run(r)`. This game's keys are TAB inventory, F book, E use: a tap of I or B does nothing.
A step of more than 55 s answers late: wait for `box/N.out`. `tools/` holds the steps played: `cave`, `b`, `c3` (keycard), `e3` (cannibals), `us4` (bush), `hp` (harm), `old` (no inputs).
