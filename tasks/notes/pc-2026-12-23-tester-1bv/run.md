# PC tester "tester-1", part 64, 2026-12-23: 731b9495 (Dev), speedrun.com follow-ups, the command line in a run

Main install, a copy of Slot 1, 1920x1080, started from `TheForest.exe`. Goes on from part 63 (`pc-2026-12-23-tester-1bu`, on claude/project-thread-bdtcew). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here. Every key and click in the game was real input, but where "bridge" is named.

## T-1033, T-1037, T-1034 (`tasks/notes/T-1033-pc.md`)
Only against `scripts/fake-src.py` with the made-up key; the log had `SrcSend: Dev override - speedrun.com requests go to http://127.0.0.1:8767` in each start I read, and every run in the results was one of the stand-in's. The box beside the mock: `box1.jpg`, `box2.jpg`; the Runs tab `runs-tab.jpg`, `rejected.jpg`.

| Step | Result |
|---|---|
| 1, 2 | PASS: caret on the link, DEL in the middle; asking, Esc back to the box, DELETING, DELETED, Esc leaves; stand-in empty |
| 3 | PASS: `REPLACES THE SENT RUN, verification starts again`; one run after, new link, new id |
| 4 | PASS: NOT DELETED with the words, ENTER deletes |
| 5 | PASS: NOT SENT, `the old run is deleted; ...`, the link stays, ENTER sends |
| 6 | PASS: NOT SENT, `the sent run is unchanged; ...`; still there |
| 7 | PASS: NOT DELETED, `a moderator verified this run`; only OPEN ON SPEEDRUN.COM; still there |
| 8 | PASS: no answer, then DELETED |
| 9 | PASS: F2 while sending closes the box, then the notice RUN NOT SENT with the reason |
| 10 | PASS: `Key not accepted`, SETTINGS leads to KEY NOT ACCEPTED, the config's key is empty |
| 11 | PASS at 1920x1080 and 1024x768, nothing cut; after a delete SEND TO SPEEDRUN.COM with the link still in |
| 12 | PASS: RUN VERIFIED, name and 11:10.100, title screen, not at the next start |
| 13 | PASS: yellow edge, F2 RUNS, the tab with the reason and SEND AGAIN, its box as the mock; unopened it came back, opened it did not |
| 14 | PASS: no key, `...: too dark`, marked as told at once (a second start was not made) |
| 15 | PASS: `NO RUN TO SHOW.` and `Test: new game (e2e) 1:48.323 was rejected: too dark`. Made with an emptied local site, not by turning uploads on late |
| 16 | PASS: both answers came in a run, nothing shown; both notices on the title screen after leaving it |
| After | Log: no key from the plugin. The made-up key is in a held report's log only through my own bridge line `set ..._key.Value standin1234` (the Dev bridge logs its commands). The report's config was not searched for more than that word: not in it. No report was made by hand |

Seen beside: the box opened from the Runs tab has no Difficulty row (run on Normal, category `difficulty = any`); the mock and `srcbox` have one. Leaving Edit HUD with Esc lands on the Runs tab, so a rejected run picked there counts as opened.

## Command line, run file alone
| Step | Result |
|---|---|
| T-1441 16 | PASS. The list is open, set, run, bind, unbind, alias, unalias, help (the note says "only open, set and run": older than T-1442). 18 practice and game words: `No command "..."`, nothing found, nothing done; `save` and `edit` only find alias / set and `open Edit HUD`. `run` from the title starts the run as PLAY does. In a run `/`: WINDOW NOT OPENED, pause first; over the pause menu it opens; `run`: RUN NOT STARTED, a run is on, end it first |
| T-1442 5, run file part | PASS: COMMAND NOT RUN, pause first; over the pause menu it runs (`open settings`). A dropdown's filter line NOT TESTED |
| T-1442 12 | PASS for the run file: keys on `noclip`, `give rope 1`, `cavelight on` and a name for `noclip`: `COMMAND NOT RUN, No command "noclip"`. In the practice file afterwards the log counts them (`1 named, 3 on keys`, I had freed one); pressing them there NOT TESTED |
| Fair in a run | PASS (`in-a-run.jpg`): those keys in play and over the pause menu, and that name, changed neither god mode, game speed nor the rope count. `bind h god` and `alias qq heal` are refused. That run was left, not finished; an earlier one with a bound key finished `clean`, verdict green on the local site. `set` offers 36 settings, the same kinds as Settings; none was changed in a run |
| T-1443 14 | PASS: no `Game console:` line in the run file, none of its words found |

Small: `run e2e` and Enter is `No category "e2e"` though the list shows the one match (Tab, then Enter works); a category's id is not taken.

## Not started
1. T-1570 (Esc in the search).
2. T-1565 (read-only `locations/my-spots.txt`). His install has no such file: make one (format: `SegmentLibrary.ParseLegacySpot`).
3. T-1443 steps 10, 11, 12, 15. From part 63: T-1441 step 15 with a moved key, a game command during a load, the rest of step 9.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\633274050718\scratchpad\t\tools` (part 63's, copy them the same way; replace that id and `frosty-euclid-8dabde`), `..\..\bak` = the v0.24.493 starting copy.
- Order: `fake-src.py`, `reset.sh`, `setup.sh`, `zzspots.py`, `cfgadd.py Network DevSrcApiUrl=...`, `cfgadd.py Site SpeedrunKey=standin1234`, Slot1 copy, `rm.sh prac|run` (about 27 s; `PRE='...'` runs while the game is closed).
- New, also here: `sb.py` (box, paste, Delete key, stand-in), `ed.py` / `untold.py` (the told mark in `speedrun-sent.txt`), `mocks.py` (all mock states on one sheet), `lsite.py` (local site; its category has `src` and `feature bridge = allowed`, so a bridge run is valid) with `gw.py` in front.
- **The local site itself asks the real speedrun.com when an account is linked** (`POST /api/runner/src`). `gw.py` answers that with 503 and the site runs behind a dead proxy: keep both.
- A run ends at once with `set static:TheForest.Utils.LocalPlayer ActiveAreaInfo._currentCave Cave01` (category end `event cave-enter`).

## End
Game closed, lock free, my three servers stopped. v0.24.493 (its released files) on the main install; config, plugins, patchers, log, saves and runner.txt equal my starting copy (a test start had added the local site's line to runner.txt; put back). Registry: all 94 values as before, 2560x1664 windowed; nothing imported. Uploads went to the local site only. Tokens: never printed.
