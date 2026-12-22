# PC tester "tester-1", part 39, 2026-12-22

Goes on from `pc-2026-12-22-tester-1v/run.md` (12fde64bd, this branch holds it). Main install, Slot 1, 1920x1080 window. Stopped at the 250k context cap and the usage limit.

Build: **a88d7165**, Dev, worktree `tester1-111`, no local change.

## Item 1, the viewer's own lights (T-1187): PASS
- Own lighter lit, dark cave (spot zzn): brightness at 3.2 s (run dark) 9.4 / 11.3 / 11.3 in FIRST PERSON / THIRD PERSON / FREE; with the lighter away 9.3 / 11.1 in the first two (second pass). At 10 s (run lit) 48 against 47. After ESC the lighter is lit (`shots/i1_all.jpg`). The very first pass was brighter in the dark (14.5): it came right after the teleport from the surface.
- Timed bomb in the hand: no red once the runner's own bomb is away (1.4 s on), all three views. This held bomb glowed steadily, it did not blink; a lit bomb was not tried.
- WATCH on another run from the attempts list (Practice > TIMES) during a replay: the runner's lighter lights (`shots/rx_all.jpg`). The Recordings list under Developer was not tried.
- Seen, not holding: the red glow of a bomb the RUNNER holds has another strength on each WATCH (0 to 1.37 s of `lighter.run`; `tools/ob8.py`: 40, 40, -4, -4, -6, -5).

## PR 142
| Step | Result |
|---|---|
| 1, Views > REPLAY and its preview | PASS, by clicks, all three (`shots/vs_all.jpg`) |
| 2, a cave in THIRD PERSON | Runner standing still: figure in the middle, angles unchanged over 9 to 36 s. NOT checked: a runner who walks and turns in a cave |
| 3, checkpoint key | Bound to K: nothing in a replay; outside it shows NOT RESTARTED. NOT checked: with a checkpoint state on file |
| 3, the menu's RESTART | PASS: the replay ends, the spot restarts |
| 11 flashlight | PASS in FIRST PERSON: battery 100, 12 and 0 look as in the run (`shots/gf_cmp.jpg`, gf = live, wf = WATCH). The flicker was not compared frame by frame |
| 12 fire, 13 logs | NOT checked. In my run the molotov and the flare never lit: Q brought the lighter out. `bg1.py w` (burning axe, torch, logs) is written, never run |
| 7, 10, 14, 15, step 8's clicks and swim | NOT started |

No plugin error line in the session, no `Held lights:` warning.

## Not started
Quick load errors on v0.24.490, the book's page turn. Items 3 and 4 went to tester-3.

## Handover, in this order
1. `bg1.py w` then `bg2.py w`; light the molotov and the flare another way than Q (read how the game lights them first). The scripts name the item's class, `BurnableCloth` is on AxePlaneHeld/cloth.
2. Steps 10, 14, 15, 8 (clicks, swim), a walking cave run, then 7 on a local site.
3. The quick load errors and the page turn.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\019134621650\scratchpad\t` (new ones also in `tools/`), starting copy beside it in `bak`: change the session number in `back.py` and `e2e.sh`.
- Before WATCH `restart` the spot: a key press starts a run and WATCH refuses while it goes.
- Saved runs turn into `.run.fpk` in a pause or load (T-1231): copy a `.run` before that.
- tester-2's window sits at the same place on the screen: `front()` first.

## End
Game closed, config and plugins equal to the starting copy (the v0.24.490 files), save slots equal to the backup, `game` free, `alone` never taken. Sends were off and the site address dead. The speedrun.com key was emptied; the site token was emptied too but read "set" again after launch. `runner.txt` not touched.
