# PC tester "tester-1", part 78, 2026-12-23: 0bcee216e, finish screen, Runs tab with a board, old config

Main install, Dev build of 0bcee216e (calls itself v0.24.497), started from its exe, uploads off. Follows `pc-2026-12-23-tester-1ci`.

## T-1613.md step 3 (T-1615, finish screen): PASS
Real mouse in Edit HUD; edges read from the panel's own rectangle, for the default also from the pictures (within 1 px).

| Check | Result |
|---|---|
| Default (`ResultsX = -1`) at 1920x1080, 1440x1080, 1280x960, 1024x768, 1366x768, 1680x1050 | **PASS**: same room left and right at all six (`T1615-default-sizes.jpg`); at its narrowest at 1440x1080 and 1024x768 too |
| denis' saved place (960, layout made at 2560x1440) | **PASS**: in the middle at all six |
| Dragged to the right edge at 1920x1080 | **PASS**: 0 px from the right edge at the other five (`T1615-right-edge-sizes.jpg`) |
| Dragged to the left edge, then to the middle, at 1920x1080 | **PASS**: 0 px from the left edge / 0.0 px off the middle at the other five |
| Dragged at 1440x1080 by 163, 97 | **PASS**: moved by exactly that and stayed |
| Resized there: right edge wider, left edge, right edge as narrow as it goes, rows by the bottom edge | **PASS**: the other side stayed where it was on each release |
| Game restarted | **PASS**: same place and size, to 0.1 px (`T1615-after-restart.jpg`) |

## T-1613.md step 1 (T-1613, colours): PASS but for SEND
The run on the board: a New game run played here, ended by a cave entry set over the bridge, accepted (green) by a local site. For COMPARE that run was given to a made-up runner in the local site's database.

| Word | Result |
|---|---|
| THE RUN ON THE WEBSITE, WATCH | **PASS**: 255 at rest, (195,167,0) under the mouse (`T1613-link-watch-row.jpg`) |
| Board row under the mouse | **PASS**, by eye the same gold on name and time; only the picked row was there to hover, a row that is not picked was not seen |
| COMPARE | **PASS**: white, gold under the mouse; during a run COMPARE and WATCH are grey, under the mouse too (`T1613-compare.jpg`) |
| SEND | **NOT TESTED**: it did not show, with the speedrun.com key empty. What makes it show was not looked up |

## T-1613.md step 2 (T-1614), a board with a run: PASS
`T1614-board-with-a-run.jpg`, in order: site gone = red CHECK FAILED on one line, the run stays; over a minute later "checked 1 min ago"; a second failure keeps it; site back = line gone, "a moment ago".

## T-0922.md step 3 (T-0928)
| Check | Result |
|---|---|
| The old config and profile back | **PASS**: no value changed, in the Dev build of both files and in the run file alone (compared by key; only my test values differ) |
| A HUD profile without the ShowRunTimer line | **FAIL**: config `ShowRunTimer = true`, the active `Default.txt` without that line; after the start the config says `false`. Every other value stayed. `HudWidgets.Profiles.cs`: a missing setting takes its default, which is off now. The checker had named it as minor. Not looked into: whether any real profile file lacks the line |

RESTART TO INSTALL: skipped, as asked.

## How to go on
- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\037536696846\scratchpad`: `t`, `t44`, `restore.py`, `keep`. Old pictures lie in `t\shots`: give new ones a new name.
- New in `t\tools`: `fz.py` to `fz4.py` = finish screen (`fz3.py` runs when imported); `lsite.py` + `putc.py` = local site and its category; `run1.py <n>` = a finished run in it; `cfb.py` / `cfb2.py` = the failed check and the run given to "Bravo"; `vd.py a b` = settings that differ, secrets hidden.
- For an accepted run: `Site.Token` and `Site.TokenSite` empty in the test config (else 401), then `_attemptsOn` true over the bridge (the start turns it off while SendRuns is off). It rewrites `%APPDATA%\ForestOverlay\runner.txt`: put it back.
- Left: SEND.

## End
v0.24.497's release files, denis' config, patchers, runner.txt and saves equal my start copy; all 94 registry values unchanged. Started once from its exe: title at 2560x1664, both files loaded; closed, my log and the problem report of that start (Steam not reached, from the exe start; not sent) removed. Slot 1 taken out, local site stopped, lock free. Uploads went to the local site only. In the first try the test config still held denis' site token, so it was sent to that local site on this PC (refused); never printed. Nothing went to speedrun.com.
