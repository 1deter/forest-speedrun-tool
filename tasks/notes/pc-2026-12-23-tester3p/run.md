# PC tester-3, seventeenth start, 2026-12-23 from 00:21 UTC

Game copy `C:\ForestCopies\3` (slot 5), Dev build 589203dd, 60 fps cap, other testers' games on the PC. Continues `pc-2026-12-22-tester3o` (701cb94a5). Stopped at the session's context cap after T-1302 and T-1355.

## T-1302 at 589203dd: PASS
WATCH clicked in Practice > TIMES with the real mouse, a picture at about 0.1 to 9 s (`cw.py`). One try each.

| Case | Result |
|---|---|
| From the surface, spot and run without a start state | The window and the pause menu close, then "LOADING THE CAVE"; walls in after 0.8 s (13 pieces); the 13 s run plays in the cave to its end |
| In the first-move wait of a spot on the surface, no start state | Walls in after 1.3 s (34 pieces). ESC: back at the spot on the surface, waiting again, time scale 0 |
| In the first-move wait of a cave spot with a start state | Walls in after 0.5 s (73 pieces). ESC: back in the cave, waiting, time scale 0 |

ESC in the first case: not seen (the focus was lost; not repeated).

## T-1355 at 589203dd
Spot `x8 cp`: no start state, starts on the first input, spawn 27 m from its finish. Places read of `player`, `player_BASE` and `MainCamNew` (`rp.py`).

| Step | Result |
|---|---|
| 1, RESTART from ONLINE after a finish (local site) | PASS: camera within 0.1 m level of the player at the spawn in the first read, card gone, last times in the panel, time scale 0 |
| 2, the same from LOCAL, and by F7 | PASS, once each |
| 3, RESTART of `x7 lake` in the wait | PASS: the picture is there at once |
| 4, real W, place read every other frame | PASS: the camera goes on from the spawn evenly, largest step between two reads 0.35 m (player 0.42) |
| 5, auto-restart, input let go at the finish | PASS: card up while it waits (time scale 0), gone after a W tap |
| 5, real W held through the finish | PASS: the next run starts by itself, card gone |
| 6, F9, ESC | The replay plays; after ESC he stands at the finish with the card up. Not compared with an older build |
| 7, spot with a start state; on a rope | Picture and hands at the spot after F7. Not compared with an older build |
| 7, in the air | NOT done: `zb-air` has its spawn on the ground |
| 8, pause menu opened and closed in the wait | PASS |

**Seen once, not looked into:** auto-restart with the bridge's `axis Vertical` ending about 0.4 s after the finish, so near the restart. He then stood 0.06 m from the spawn with the card up, time scale 1 and no "WAITING FOR THE FIRST MOVE"; the next W tap started the clock (`u0`, `u1`). The recorder's state was not read. To repeat: real W let go right after an auto-restart.

After a restart with a start state the notice came first and time scale 0 a moment later (`zb-air`: still 1 a good second after the restore, 0 when read later).

## Not done, in the coordinator's order
1. PR 145 step 12 (`s12.py rec`, then `watch`); start the game fresh first. It sends no real input: all through the bridge.
2. T-1193 step 2 (the book), the lit lighter after a Full load, the watcher's own fire sounds (T-1196, cloth first).
3. T-1355 step 7 in the air, and the thing seen once above.

## State and how to go on
Game and local site closed, lock game-3 free, `game-copy.py off` done, config and `my-segments.txt` put back, my `0\SinglePlayer\Slot5` and the runs I had put in taken away, shared window size left at 1920x1080 as found. 589203dd is on the copy and in `x3\dll`; its source is in `x3\src589`.
1. As in `pc-2026-12-22-tester3o/run.md`, with worktree name `friendly-visvesvaraya-8c7979` and probe number 543 to 544 in `x3\tools\*.py`, and `x3\out\n.txt`.
2. `win.py` after `up.py`: window 1280x720 at the top left. `mt.py a b ..`: shots on one sheet, `x3\out\s.jpg`.
3. A run shows in TIMES only with this install's runner id. `inj.py` writes runs so; read the id with `call BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.RunnerIdNow` first, it changes between starts. Put runs in before the game starts.
4. ONLINE: `site5.py` (port 5093), `Url` in the config, a run posted as a `.foseg` text (`[segment]` and `[attempt]`), SendRuns off.
