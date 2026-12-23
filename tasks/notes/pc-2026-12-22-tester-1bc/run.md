# PC tester "tester-1", part 45, 2026-12-22

Goes on from `pc-2026-12-22-tester-1bb/run.md`. Main install, Slot 1, 1920x1080 window, real mouse and keys.
Stopped at the 250k context cap.

## PR 161 (T-1341) at fd7f793c, the title: PASS, so the PR is complete
FIELD OF VIEW 1.000 -> 0.499 -> 0.749, SOUND EFFECTS 1.000 -> 0.352 -> 0.706, X SENSITIVITY 0.072 -> 0.400 -> 0.649 (before, press, drag).
No grey track, yellow fill or game number on DISPLAY, GAMEPLAY, CONTROLS after a page switch and BACK + OPTIONS. Settings put back.

## Release v0.24.491 (T-1297)
| Step | Result |
|---|---|
| e2e --smoke, tag's Dev build | PASS 2/2, second run, with Slot 1 where the game reads it (see Steam below) |
| e2e runmode, run file alone, local site | Journey PASS 1/1, attempt deleted (200). The suite says FAIL for one hygiene line: the plugin stored a fresh token of the local site, as my test config had it empty |
| Release files (hashes equal SHA256SUMS) | PASS: start, 30 modules, Slot 1 loads by mouse, Updates "V0.24.491 UP TO DATE" |
| Timed spot, enemies near, bomb thrown, finished (3.758) | PASS: 1 thrown thing, 1 explosion, 12 sounds, 8 actors recorded |
| WATCH, FIRST and THIRD PERSON | PASS: runner, thrown bomb, enemies. **Explosion NOT SEEN**: it goes off 0.1 s before this run's end, behind the slope; the log has its copy made and the bar says BOMB WENT OFF. Sounds: log only (22 played), not heard |
| Pause | PASS: two pictures 1.5 s apart alike, clock 1.041 in both |
| Space at the end plays again; ESC | PASS: 100 health, bomb in hand, same place, finish card back |
| Older run | PASS: 11.926 s plain `.run` recorded 2026-12-22 10:15, before the release; which build made it was not checked |
| install.ps1 on the live site holds "Export-Updater" | PASS, lines 62 and 174, read only |
| Live site: home, run page, boards, Follow at a cave spot | NOT DONE |

Log of the release files: no `[Error` line. Warnings: SteamAPI_Init failed (Steam was not running), the dead test site, and once
`Unity: [Exception] NullReferenceException | at CustomActiveValueGreebleSuitcase.UpdateGreebleData ()`, cause not looked into.

## Seen on the way
- **Steam is not running:** the game reads saves from `LocalLow\SKS\TheForest\0\SinglePlayer`; a missing slot silently starts a new game in the plane. After the runmode journey the game stood in the plane while e2e said "slot 1 loaded in 31 s": the suite does not notice this.
- **e2e prints the token:** its hygiene line shows changed config lines whole, `Token` too, on screen and in `tests/e2e/reports/` (gitignored). Seen with the throwaway local site's token only. With a real one it would show that. Worth a fix.

## PR 158: NOT started
02f0221d is inside 45c5a6e9. `tester1-158` is checked out there; its local site is built (Release), the plugin is not.
The PR text holds no numbered steps now: T-1286's and T-1287's `qa` lines (on `claude/project-thread-8dcnbo`) and the text give them.
`lsite.py <worktree> <port>` starts a throwaway site (data in the scratchpad's `ldata`, used once already: empty it first).

## Next, in this order
1. T-1297: a longer run where the explosion is in view (spot `zz-s.txt` here, start state `keep/zzs.fosave`: wait 5 s before running back), then the live site.
2. PR 158, the 7 steps and the run over 20 s followed by an edited spot of the same maker.

## How
- Tools and backup as in part 44 (`...\s\997083634837\scratchpad\t\tools`, `..\..\bak`, release files in `..\..\rel`).
- `rel.py <tag> c:x,y k:scancode w:s f g:name` drives a release without a bridge. At 1920x1080: SINGLE PLAYER 299,486; CONTINUE 230,549; Slot 1 230,670; F2 `3C`; first attempt 1275,412; WATCH 1567,1019; RESTART 1767,1019; V `2F`, Space `39`.
- `t1.py`, `t2.py t2 back`: the title's sliders.

## End
Game closed, local site stopped, `game` lock free. **The main install is on the released v0.24.491** (plugins and the updater it wrote). Config, `LogOutput.log`, save slots and the game's settings are as at the start (only Unity's session ids and counters differ). My Slot 1 copy is out of `0\SinglePlayer`; Slot4 and Slot5 there are other testers'. `runner.txt` not touched. Two other games were open, so the window size (2560x1664) is for whoever closes the last one.
