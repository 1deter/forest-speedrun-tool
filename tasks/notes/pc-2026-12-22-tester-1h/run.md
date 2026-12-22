# PC tester "tester-1", part 24, 2026-12-22

Goes on from `pc-2026-12-22-tester-1g/run.md`. Main install, Slot 1, 1920x1080 window. Real clicks and keys unless a row says bridge.

## Release v0.24.488 (tag on 71b43c07), T-1104
| Step | Result |
|---|---|
| e2e smoke, tag's Dev build | PASS 2/2 (its task evidence: `t1104-smoke-evidence.patch`, not applied) |
| e2e runmode, run file alone | PASS 1/1, not on the site |
| shipped files (hashes equal the release's) | PASS: starts, 30 modules, Slot 1 loads, no error line, Updates "V0.24.488 UP TO DATE" |
| RESTART button; restart key F7 in a replay | PASS both: replay off, start restored, armed once |
| Go to in a replay | bridge `go` only: the same. No such button on the Practice tab; the typed one not repeated |
| FREE view, paused: live W, Shift+S, Tab, Ctrl, D, M1, M2; playing with Tab held | PASS, only the recorded keys light; after ESC the live ones do |
| WATCH from noclip 12 m up | PASS: after ESC on the ground where noclip began, 100 health, walks |
| Quick load in a hard landing (0.1, 0.6, 1.0 s after; the third had just ended) | PASS: axe and lighter in hand after 0.1 s, `jumpLand` false, walks. A teleport switches fall damage off: `allowFallDamage` set true in the air |
| live site, home and one spot | PASS, no console error. Bot answer NOT CHECKED (needs Discord) |

## PR 126 at 8c570863 (T-1110)
| Step | Result |
|---|---|
| Fullbright off / 0 / 20 / 60 / 100 / off: day, night, cave, lab | PASS: never darker than off (5th percentile and median rise with every step), 100 readable, off is back at once (`b_all.jpg`, `bl_all.jpg`) |
| on through a sunset (sun 40 to 180, set over the bridge) | PASS, night steady for 16 s (`bs_all.jpg`) |
| on through 3 quick loads and a save load | PASS, no build-up (median 78 to 80) |
| hover notes on WORLD | PASS (`h_all.jpg`) |
| F2 over the inventory, and over the book | PASS: pointer free, tabs and rows click, wheel scrolls, nothing under it picked; after ESC the game's own cursor is back, moves, and turned a book page (`i1_all.jpg`). Both opened over the bridge (`press`) |
| ENTER right after F2; P | PASS: plays; pins once, unpins once |
| ENTER in the find line and in Go to; F6 | PASS: ends the typing only; one spot |
| ENTER on ONLINE with spots in the list | NOT CHECKED (dead site address) |
| e2e in full with the practice file | 6 of 7; only runmode fails, as on every practice deploy before PR 108 |
| run file alone | PASS: starts; over the inventory the pointer is free and tabs click (`i4b.jpg`); e2e runmode 1/1. NOT CHECKED there: the book, the wheel (nothing to scroll), the game's cursor after closing (one ESC only went back to the category list, the overlay stayed open) |

## Handover (stopped at the 250k context cap)
Unfinished, in this order:
1. **PR 126**, what the table above leaves open: ENTER on ONLINE with spots listed (needs `stub.py`), and the run file row's NOT CHECKED part.
2. **PR 108 at b1bfa1b6** (holds PR 103; main v0.24.488 in it), checked out and built (Dev) in `tester1-106`, nothing run in game:
   1. e2e in full on the practice deploy (7 of 7 expected, runmode included), then `timed` 5 times in a row.
   2. Timer (T-1023, T-1073): Panel, Compact, Clock looks during a run; a Backdrop slider each look keeps (Panel and Clock share one); no dark box behind a delta; Edit HUD > Timer page.
   3. T-1049: at 1024x768 Practice TIMES with a long split name; EDIT's Start row; the first-start box's bottom line, then change resolution while it is up; Runs then Updates, every row line there.
   4. T-1050: Settings > KEY REMAPS +, scroll, Enter takes the tinted row; no ENTER cap on RESTART RUN during an open attempt.
   5. T-1052: PLAY's warning box edges against RULES; PAINT on a spot with no dots; a pressed key in Red and in Blue.
   6. T-1053: `[General] FreshSlate` = 0, launch: NEW LOOK on the title screen for about 10 s; the title line whole with a two-key window bind.
   7. T-1044: a quick pass over every tab, no errors in the log.
   8. Last, the run file alone: `e2e.py launch runmode` with a published "start = newgame" category; RESTART RUN and PLAY from 4 and 5.
3. **PR 122 at 24c1940c**, real keys: in a replay the game's keys (inventory, book, use, jump) do nothing, Up / Down change the speed, ESC ends it, the pause menu during a replay works; no "Replay ..." line under the title in Edit HUD; after ESC a second WATCH starts.
4. **PR 123 at 845d2a1f**, real keys: fresh launch, load a save, "/", EDIT HUD, ESC twice, F2: tabs and BACK are there. 100% tab: drawing 2 "Cave barricade", 3 "Plane taking off".
5. **PR 119 at 6b356e51** (main merged in, animals added; not 19888d21 or 7d0d739f), `alone` lock, freed right after:
   - `[Runs] RecordActors=true` (set while closed): a 2 minute fight with 3 cannibals and a deer or rabbit near: recorder ms a frame (limits 0.05 mean, 0.3 worst), allocations, `.run` KB a minute with and without. How to hook and read it: part 23's handover, point 2.
   - the reader's look pass (5 times a second) with a camp near: limit 0.3 ms. Frame time of a WATCH with 6 or more enemy copies, the run recorded on this head.
   - T-1090: break a CIE_LowerRoom panel near (-1297, -181, 1225), quick load, whole again; the row at (39.5, 82, 668.9) still comes back; a surface quick load adds no scan hitch.
6. **PR 121 at 1d9f7499**: the three steps of its body, and the fourth: during a run pick another runner's run on Runs: "Compare and Watch: after this run." once, top right; COMPARE and WATCH grey and dead on a click (`stub.py` is the stand-in site).
7. Main: T-1038 with a real ESC (FOV number field, pause menu and title); T-1042's tint cubes at the title and at night; no RESTART cap on an official run's finish (T-1045).
8. PR 112: a plain `game launch` while the copy runs.
9. T-0978 and T-1016 (part 23's handover, point 8), the 'Trees' pool KeyNotFoundException around a Full load, T-1036.

- **Tools** (`tools/`): `back.py` holds this session's backup path, change it. New: `wt.py` (`watch()` picks the 9.3 s run of the spot "test" only when none is picked, at 1920x1080), `grab.py` (clicks and desktop shots for a build with no bridge), `reset.sh` (game closed, config back, test values in), `e2e.sh <worktree> <out> <args>`, `b1.py` (light levels), `iv.py` / `ivb.py` (overlay over the inventory / the book), `s5.py` / `s6.py` (hard landing).
- `press Inventory` opens the inventory; the I key did nothing here (rebound). The lab: Slot 4's files copied into Slot 1 (copied back since), Slot 4 itself untouched.
- Clicking blindly in Settings > KEYS rebinds keys and moves sliders: `reset.sh` after it.
- **End, clean:** game closed, config equal to the copy from the start, plugins = the two v0.24.488 release files, Slot 1 equal to the backup, no `runner.txt` before; my first launch wrote one for the dead test address, removed again, `game`, `release` and `alone` free. Nothing went to the live site or speedrun.com.
