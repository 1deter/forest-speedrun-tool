# PC tester "tester-1", part 74, 2026-12-23: 67531306a, the design answers (first half)

Main install, Dev build of 67531306a (calls itself v0.24.496), started from its exe. Follows `pc-2026-12-23-tester-1ce`. Stopped at the context cap. The task file holds none of this yet.

## T-0922.md
| Step | Result |
|---|---|
| 1 practice times (1920x1080) | **PASS.** Decimals 2, 3, 1, 0: list, SPLITS, ATTEMPTS, ONLINE and TOP TIMES all follow; two attempts 0.004 s apart differ at 3; no column cut or touching, also at `10:05.123` / `+9:52.623`; a delta that rounds to zero is grey without a sign (`0.00`, `0.0`, `0`). ONLINE list and TOP TIMES both `0:06.77`. Set through the bridge's `setting`, not by clicks in Edit HUD. Pictures `1a`, `1b`, `1c` |
| 2 key rows | **PASS for the part done.** Zone editor, replay in player view and FREE CAM, freecam, Edit HUD at 1920x1080, 2560x1440, 2560x1664: one row each, ends inside the screen. At 2560x1664 only the zone editor's row had to shrink. PAUSE / PLAY keeps the letter size; the keys after it move about 13-18 px, as PLAY is a shorter word. Freecam speed 12 to 24 (1080p) and 24 to 96 (1440p): same size; at 2560x1664 the speed was at its top (96) already, so no change was seen there. Search list under `/`: one row. Pictures `2-key-rows-*` |
| 2, NOT TESTED | 1440x1080, 1024x768, the finish screen [I] (default and narrowest width) |
| 4 white hints (1920x1080) | **PASS for the part done**, white at rest and cap + word gold under the mouse: Practice RESTART, WATCH, PIN, BACK; the delete box; Updates CHECK FOR UPDATES and its switch box. Settings > KEYS: changed keys (R, P) white with their reset mark [M]. The command line's words are plain labels: white, grey when they do nothing, no hover (its code has none). Pictures `4-*` |
| 4, for the designer | On the replay bar the word turns gold but **its cap (1, 2, 3, V) stays white**, unlike the footers (`4-replay-bar-hover.jpg`). The decision says cap and word alike |
| 4, NOT TESTED | the empty Practice page [K]; Runs ENTER PLAY, PLAY ANYWAY, RULES, CHECK NOW (need the run file alone: `deploy.ps1 -NoPractice`); the send box; the features box |
| 3 + T-1605, 5, 6, 7 | NOT TESTED |

I-0638 (input overlay drops at 2560x1664 when switching to FREE CAM): **not seen**. The W key stood at the same pixels in both views (paused at 3.672 s, bar up, one place of the overlay: denis' own).

Looks, no fault of this build: the game's dial stands over the right end of the timeline; at 2560x1664 the FREE CAM row's last word (FAST) ends right beside the dial. At 0 decimals 12.500 reads `0:12` and 12.504 `0:13`; at 1 decimal 6.250 reads `6.2` and 13.050 `13.1` (halves do not all round the same way).

## T-1603: nothing done
Steps 3, 6, 7, 8, 9, 10 and step 2 in third person and FREE CAM. Tester-2 passed the lines hiding behind the bar; the coordinator also asks, if quick, for the rest of step 5: cursor free, the end of the run, Auto-hide bar off, the hide-all key, F2.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\330516723209\scratchpad`: `t`, `t44`, `keep` (`ce` = the recording and logs of part 73), `pics`, `restore.py`. Copy them, replace that id and `elastic-rhodes-3ca0cc`.
- **`stlaunch.sh` here is new:** the old one pressed Play on the first TheForest.exe it found, which could be tester-2's; `mypid.py` picks the main install's.
- `cyc.sh <site url> [Section.Key=value ..]` closes, sets the test config, starts, loads slot 1. Config changes only while the game is closed.
- ONLINE needs a site: build `site/ForestSite` (Release), `lsite.py <checkout> 5093`, `seedsite.py 5093` (made-up runners online, and the local spot `zz many` with 8 attempts), then `cyc.sh http://127.0.0.1:5093`.
- LOCAL hides denis' spots of the group Website; use `zz flat` / `zz many`.
- `modes.py W H res|zone|cam|hud|find|rep <k> [x y]`: all key rows at one size; x y = EDIT IN THE WORLD (zone) or EDIT HUD (hud): 2184 707 / 2363 75 at 1440, 2259 817 / 2334 87 at 1664. `rep` needs the probe: `t44\tools\ldr.py 722` after each start of the game.
- Pictures of a replay show the runner's name at the top: crop it.
- A replay's keys: right click first, then `pt()` to move the pointer.

## End
My game closed, lock free, local site stopped. Config, plugins (v0.24.496), patchers and runner.txt equal my start copy; the 94 registry values as my shell reads them unchanged, window 2560x1664; nothing imported. v0.24.496 not started again after that. Sends off, speedrun.com key empty in the test config, no token printed.
**Left on purpose:** `TheForest\0\SinglePlayer\Slot1`, the borrowed test save: the next session needs it. Tester-2 is done, so that session takes it out at its end (a copy is in `t44\keep\slot1-1ca`).
