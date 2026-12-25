# v0.24.513: tag, smoke T-2115, items 11 and 13 of T-2114. "tester-1", 2026-12-25 07:18 to 07:42 UTC

Tagged at 31f640ad0 (its build, site and bot runs green), pushed at the first try; files up by 07:26, SHA256SUMS right, a pre-release; v0.24.441 stays the stable version. The smoke waited for game copy 2 until 07:30.

| T-2115 | State |
|---|---|
| `e2e.py --smoke`, the tag's Dev build, exe start with Steam closed, local site | **PASS** 2/2, first try |
| Update from v0.24.512, started through Steam (title only, no save loaded) | **PASS**: offered at the title, real Enter on UPDATE, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.513)" |
| Release files, exe start with Steam closed, slot list ANONYMOUS, spot with real R and W | **PASS**, 1.343 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the same place and result panel (`smoke513-watch.jpg`) |
| Exceptions in the logs | **PASS**: 0 in every start (v0.24.512 twice, the Dev build, v0.24.513 three times) and in the round of item 13 |

| T-2114 | State |
|---|---|
| 11, the spot finished twice, released files | **PASS**: 1.343 and 1.347, both listed, WATCH plays the first |
| 11, an older run | **PASS**: made just before with the released v0.24.512 on the same spot (1.348, its file has no `ends` line); v0.24.513 lists it and WATCH plays it to its end (`item11-older-run.jpg`) |
| 11, a restart of the game | **PASS**: all three listed, WATCH plays the 1.347 one (`item11-after-restart.jpg`) |
| 13, `Runs tab: own runs of` | **PASS**: one line at the first opening of the tab and one at the second, none in the 30 s and 10 s it then stayed open |

- Item 13 was played with the tag's Dev build, the run file alone, one category on a local site: `tools/91_own_lines.py` (copy it to `tests/rounds/`).
- Its line 1h says FAIL; that was the script's wrong expectation, not the release. After a finished run there is no line, also not at the next opening: the timer holds that category, so its numbers come from the timer and no file is read (`OwnFromTimer`). The row showed the new time, 0:03.705. The list in T-2114 says a line comes after a finished run too: that is so only for a category the timer does not hold (from the code, not played).
- `e2e.py --release` wrote a smoke line on T-2114, T-2545, T-2550 to T-2552 and T-2554 to T-2556. Left out of this commit, so that the task file does not clash with the release batch.
- The plugin held three problem reports, all of the known "SteamAPI_Init() failed" from exe starts; removed with the test's other files. Nothing was sent.
- With an update waiting, F2 opens on UPDATES, not PRACTICE: a script that clicks a spot must click the tab first.

## End
v0.24.513's release files; config, saves and `steam_appid.txt` byte-equal to the start; BorderlessWindowed true, registry 2560x1664; Steam running; this test's game and local site (port 5085) closed; its locks free. Game copy 2 was taken again by tester-2 at 07:41. `runner.txt` lists the live site's line only.

## Set up again
Scratchpad `...\s\942468010860\scratchpad`, laid out as in smoke510.md; `bak513` + `restore513.py [go]`. `play-round.py` leaves its Dev build in and the practice file out: copy `t/dll/rel513` back.
