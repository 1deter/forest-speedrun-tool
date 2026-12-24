# PC tester "tester-1", part 50, 2026-12-23

Goes on from `pc-2026-12-23-tester-1bg/run.md` (ccb5904e1). Main install, Slot 1, 1920x1080 window, game started through Steam. Dev build febe9378 (PR 169), the v0.24.492 candidate; local site from the same worktree (no site change since 589203dd).

## Results on febe9378
| Item | Result |
|---|---|
| 1 auto-restart, real W let go 1.400 to 1.600 s after the press | PASS, 26 tries (19 between 1.508 and 1.541 s): 13 wait (scale 0, clock 0, position unchanged), 13 timed. None with the hold ended and the clock at 0. `shots/w_all.jpg` |
| 1 restart key (R in denis's config), W let go 0 to 60 ms after it | PASS, 10 tries: 4 wait, a W tap then starts the clock; 6 timed. `shots/f7_all.jpg` |
| 1 W held through the auto-restart | PASS: one "hold ended", the clock starts once and runs on |
| 1 start by leaving a zone (2 m), a restart and an auto-restart | PASS: 0 while standing and walking inside, starts once at z -6.05 (zone centre -4) |
| 1 start on an event, a restart and an auto-restart | PASS: walking does not start it, the event does, once; a second event does not reset it, one in the frame before the restart does not start it. The event (`rope-grab`) was fired with `GameEvents.RecordWorld` over the bridge, not by a rope. `shots/ev_all.jpg` |
| 2 website sign-in, no linked account (T-1343) | PASS. Nothing sent on this site: Name alone (`shots/sa_all.jpg`). After a run: "Runs on the website OPEN" (`shots/sc2.jpg`). OPEN opens LibreWolf on "SIGNED IN ... as deter" (`shots/br0.jpg`), one row in `runner_sessions`, no speedrun.com account. A private attempt opens there (`shots/br1.jpg`), 404 without a sign-in. The attempt was made over the site's API as this runner, not by an official run |
| 3 `scripts/e2e.py` | 6 of 7 pass. `restores` FAILS, in the suite and alone: "no bush within 6 m of (428.00, 78.00, -4.00)", the known T-0555; it stops before it restores anything |

NOT DONE: T-1389 steps 5 (checkpoint restart) and 6 (Esc out of WATCH with a key down); in step 3 the spawn under 2 m away as a case of its own; a real rope or other event from the game.

## The game's own settings in the registry: what we read is a copy
`reg export` / `reg import` from a tool shell work on the Claude app's private copy of HKCU. A game started through Steam uses the real one. So the "registry put back" of this note's `putback.py`, and probably of earlier parts, touched only the copy. `tools/realreg.ps1` reads the real values through WMI.
- Real, after the last start: 2560x1664, windowed.
- Real and copy differ in: draw distance (5 / 3), CA (1 / 0), Fg (1 / 0), texture quality (1 / 2), sprint toggle (0 / 1), one keyboard map. I opened no options screen and wrote nothing but the window size to the real one. Which set denis wants is not known; left as it is. Do not import a copy over it.

## Pitfalls
- A fresh or older local site: `runner.txt` has a token of another site for the same address, the upload ends in 409 "registered already", paused. New site data, then restart the game: it registers.
- `runner.txt` has its tokens between `|`: read it only with that column removed. I printed them once in my session's output (told the coordinator); they are in no file here.
- `tools/e2est.py`: the suite through Steam, with `E2E_SITE` and `E2E_TOKFILE` for the local site.

## End
Slot 1 loaded 3 times by hand plus the suite's loads, no crash. Released v0.24.491 plugins (equal to SHA256SUMS), updater, config folder and log equal the copy from my start, file by file; all save slots unchanged, `0\SinglePlayer` empty. A normal start showed the title at 2560x1664 with v0.24.491. `runner.txt`: the lines for 127.0.0.1:9 and 127.0.0.1:8791 removed; one for 127.0.0.1:5106 is still there (not in my instructions). Game, local site and browser closed, all locks free.
Tools and copies: `C:\Users\user\AppData\Local\Temp\claude\s\755903384843\scratchpad`.
