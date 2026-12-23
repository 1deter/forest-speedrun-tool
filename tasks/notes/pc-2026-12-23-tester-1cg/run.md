# PC tester "tester-1", part 75, 2026-12-23: 67531306a, the runner's lines and the fresh install

Main install, Dev build of 67531306a (calls itself v0.24.496), started from its exe, 1920x1080 unless a row says otherwise. Follows `pc-2026-12-23-tester-1cf`. Stopped at the context cap. The task file holds none of this yet.

## T-1603.md (the 42 s recording of part 73, WATCH started through the probe)
| Step | Result |
|---|---|
| 2 third person, FREE CAM | **PASS**: 4 moments each, same lines, order, place, icons and key as live and as in first person (`T1603-third-person-free-cam.jpg`) |
| 3 | **PASS but for 0**: at 1x and 0.25x the lines come and go at their moments; my pictures were about 1.1 s apart, so the slide itself was only caught in single frames. Paused: same after 1.1 s. After jumps both ways, also into a slide (2.76, 16.21 s), the picture straight after the jump is right (`T1603-play-and-jumps.jpg`). **FAIL at exactly 0.000**: no lines (and no W key of the input overlay), at 0.01 s they are there (`T1603-at-zero.jpg`). It stays so while paused there; playing, it is one frame |
| 5, the open parts | **PASS** (`T1603-bar-and-lines.jpg`): cursor free = bar, no lines, still so after 4 s; the end of the run = bar, no lines; F2 closed = bar first, then the lines; Auto-hide bar off = never lines; hide-all key (its method called, not the key pressed) = lines; on again = lines back |
| 6 | **PASS**: own lines gone during the replay, back after ESC, after the end, and after a WATCH that reloaded a spot's start with a full load; "CAN'T CARRY ANY MORE" comes up live after it; no `ForestOverlay_Card` left (found while a replay is on, 0 after). The reload used denis' spot `andromeda bridge` with my recording: its picture is dark, no fault |
| 7 | **PASS**: a run of 11:57 today, from before the lines: opens, no lines, no warning |
| 8 | **PASS**: no `the game has no '<kind>' here`, no `not recorded, it stands on`. `Replay cards: card 7 with 17 piece(s), by ActionIconCamera; card 9 with 9 piece(s), by ActionIconCamera; card 34 with 9 piece(s), by ActionIconCamera; card 90 with 41 piece(s), by Camera_HUD; 106 item picture(s), 549 state(s) in 740 change(s).` (90 = the lines) |
| 9 | **In part.** Frame 2.46 ms standing still without a run, 2.55 ms recording with 3 lines up: all of the recording costs under 0.1 ms. The share of `item cards` alone and the last build were NOT measured. File: 25.4 KB, 21.6 KB with the lines' rows taken out (15 % less) |
| 10 | **PASS**: `ReplayPrompts` off (set over the bridge) = no lines, no prompts |

## T-0922.md
| Step | Result |
|---|---|
| 3 fresh config [J] | **PASS**: only the title line top left, with Timing off and on, spot picked, run going; the timer panel stands top right by default (`3-fresh-install.jpg`). "Splits panel off" was seen with Timing off, and in Edit HUD. Values tick opens VALUES; `Speed 0.00`, no unit (never seen moving). The config held TestBridge and a dead site address; the ForestOverlay folder was there, so the title said NEW LOOK |
| 3, NOT TESTED | the old config back shows its old values; a HUD profile without the ShowRunTimer line |
| T-1605 [Q] | **PASS** (`T1605-run-timer-row.jpg`): grey, no arrow, reason under it, clicks do nothing, Values counts 1 with only Speed ticked. Timer unticked: row live, its tick shows the clock, Values says 2 |
| 4, features box | **PASS**: A and ENTER white at rest, cap and word gold under the mouse (`4-features-box-hover.jpg`) |
| 4, NOT TESTED | the empty Practice page [K]; Runs ENTER PLAY, PLAY ANYWAY, RULES, CHECK NOW; the send box and the first-start box's ENTER under the mouse |
| 5 [N] | **PASS**: Timer page beside Settings > KEYS: same heading bands, hairline sliders (`5-edit-hud-timer.jpg`). Settings has no HUD page here (KEYS, KEY REMAPS, DEATHS, GAME, PAINT, GENERAL), so it was not compared with one |
| 6 [O] | **PASS**: at 1920x1080 and 2560x1440 centred; at 2560x1664 right of SINGLE PLAYER, no letter covered; save loaded with it open: centred; dragged, then loaded: stays (`6-*`). It appears at F2, not by itself |
| 7 [P] | picture for denis: `7-outline-1080p-2x.png` (each pixel doubled) |

## For the designer
- **"Shown in the Timer" under the grey Run timer row is in another font** (plain, like Arial) than the rest of the panel; so are the HUD values (`Speed 0.00`, the clock) next to the title line.
- The 2 px outline on the small HUD values nearly closes the gaps between their letters.
- The first-start box drags only by its top 22 px, not by its heading "Online".
- Opened at the title and carried into a save, the box has no dark backdrop; opened by F2 in play it has one.
- With two values in the column the Values page went off its place at the left; most likely it moved to the right, but my pictures were cut there. NOT CONFIRMED.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\007227396162\scratchpad`: `t`, `t44`, `keep`, `restore.py`, `bak`. Copy them, replace that id and `strange-shannon-ef331c`. `reg-start.txt` is from `realreg.ps1`, which works here with `-ExecutionPolicy Bypass -File`.
- **Slot 1 is out again**: copy `t44\keep\slot1-1ca` to `TheForest\0\SinglePlayer\Slot1` first, take it out at the end.
- Fresh config: `[Diagnostics] TestBridge = true` and `[Site] Url = http://127.0.0.1:9` alone, `hud` moved away; `asked on` + `problems off` answer the first box without its button.
- The game writes its window size when it closes: `RES(2560,1664)` before every last close.
- Left: T-0922 step 3 (old config, profile), step 4's open parts (Runs needs `deploy.ps1 -NoPractice`), the finish screen's keys [I] at 1920x1080, 1440x1080 and 1024x768, 2's key rows at those two sizes.

## End
My game closed, `game` lock free. Config, plugins (v0.24.496), patchers and runner.txt equal my start copy; all 94 registry values unchanged, window 2560x1664, which every earlier backup of today shows too; nothing imported. Slot 1 taken out (it equalled its copy). v0.24.496 not started again after that. Sends off, speedrun.com key empty, no token printed. Tester-2's copy started at 18:11:24, as I was finishing; `Slot5.e2e-backup` in both save folders is new and not mine, left alone.
