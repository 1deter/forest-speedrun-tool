# PC tester "tester-1", part 49, 2026-12-23

Goes on from `pc-2026-12-23-tester-1bf/run.md` (45002a9a6). Main install, Slot 1, 1920x1080 window, Dev build 589203dd, local site built from the same commit. Stopped because denis asked to wrap up (usage limit), not because the list was done.

## Results on 589203dd
| Item | Result |
|---|---|
| 1 auto-restart, real W let go around the restart | FAIL, 4 of 25 tries. Details below. `shots/rb3.jpg`, `rd0.jpg` (odd state), `rd1.jpg` (after a W tap) |
| 2 PR 159 (4) old spots | PASS. Start zone and manual start (F12) both time; `item 57 >= +1`: equip and put away do not split, the first added stick does (sticks added over the bridge). Row "Fires at 1 or more over the start" + USE ANY CHANGE, which saves `item 57 change`. Not timed side by side with v0.24.491. `shots/old_all.jpg`, `g_all.jpg` |
| 2 PR 159 (5) Backspace on the start zone | PASS. "START ZONE REMOVED, the clock starts on the first input", file has `start = event first-input`. `shots/j_all.jpg` |
| 2 PR 159 (5) opening on the zone | FAIL for the START zone, seen twice: the editor opens on START but the view does not turn to it (camera z -21.28 yaw 180, zone at z -8). `ZoneEditorModule` faces the zone only if `_target != -1`, and -1 is the start. `shots/l_all.jpg` |
| 3 PR 158 (6) DELETE ONLINE | PASS. Asks once, Esc keeps, Enter deletes, LOCAL and its run file stay. With 2 other runners' runs: refused at the foot, tables do not move. `shots/q_all.jpg`, `r_all.jpg`, `u_x.jpg` |
| 3 PR 158 (7) ONLINE with long names | PASS, nothing overlaps. `shots/u_x.jpg`, `v1.jpg` |
| 4 website sign-in without a linked account | NOT STARTED |

### Auto-restart
- `tools/ar2.py`: W held a set time from the wait; finish at about 1.1 s, auto-restart 0.4 s later. Odd at 1.519, 1.522, 1.526, 1.530 s. Up to 1.512 s it waits correctly, from 1.533 s the clock runs; between them both outcomes occur.
- Odd state: log "hold ended (Input)", time scale 1, clock 0, finish card up, no WAITING notice. One W tap starts the clock.
- Likely cause, from the code, not proved live: in the placement's frame `TickRestartHold` ends the hold on `AnyInputNow` while `WorldEvents.PollInput` is blocked by `_jumped`, so `first-input` does not fire; the gate is primed again for the next frame, and W is up by then.
- `LogOutput.log` is written up to about 2 s late: do not time a key by its lines (the 5 tries of `ar.py` did, so their release moments are not known).

### Small things seen
- "1 run by other runners are on it" (one run). After a delete that worked the screen says nothing. A runner with no name has a blank row in TOP TIMES. Long names in the list are drawn smaller than the other rows. ONLINE has no group headers, the mock has; not looked up whether that was decided.

## Still open
1. Website sign-in, local site only: Settings > General > Runs on the website > OPEN opens the browser signed in, and a private run opens; an install that never sent anything shows only Name. OPEN starts the PC's default browser. Session rows land in `runner_sessions` of the site's `forest.db`, requests in `lsite.log`.
2. After fixes: auto-restart again with `ar2.py`, and the start zone's EDIT IN THE WORLD.
3. PR 159 (6), the rows against the mock: skipped, it is being changed.

## How
- Tools, backup, release files, site data: `C:\Users\user\AppData\Local\Temp\claude\s\740789644025\scratchpad` (`t\tools`, `bak`, `rel`, `ldata`). Copy them, change the path in `back.py`. Build and site: worktree `tester1-158`.
- `other.py <run .gz> <runner> <spot id> <spot name>` posts a stored run to the local site as another runner (triggers of `zzo`).
- 1300 wide coordinates: DELETE ONLINE 1106,150; Clock's Zone > EDIT IN THE WORLD 1110,302; item row of checkpoint 1 869,269, USE ANY CHANGE 1114,358.
- The bag holds 20 sticks: remove some before an item test.

## End
Loads of Slot 1: 1, no crash. Game, local site and mock server closed, `game` lock free. Plugins (equal to SHA256SUMS), updater, config folder are the released v0.24.491 state, compared file by file; `LogOutput.log` copied back. Slot 1 equals the backup, my copy is out of `0\SinglePlayer`.
**Not put back:** the window size (2560x1664) and the game's registry settings, as the games of tester-2 and tester-3 were open. Whoever closes the last one does it. `runner.txt` not edited by hand.
