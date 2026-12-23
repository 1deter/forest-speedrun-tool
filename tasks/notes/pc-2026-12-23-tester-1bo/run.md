# PC tester "tester-1", part 57, 2026-12-23: e394938e (Dev), carried logs and the bug hunt outside replays

Main install, Slot 1, through Steam, 1920x1080. Goes on from part 56 (`pc-2026-12-23-tester-1bn`). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here.

| Task | Result |
|---|---|
| T-1550, carried logs after a replay | PASS |
| T-1392, official runs | 5 of 6 PASS; "Hold back" half done; one NEW BUG, below |
| T-1380, 100% list and run saves | 2 of 4 PASS, 2 not started |
| T-1381, "273723e1" (run and attempt both arrive) | arrived; the folders' .tmp not looked at |
| T-1384, T-1383, T-1381 (rest), T-1382, T-1422, T-1385, T-1387, T-1393, the others | NOT STARTED |

## NEW BUG: the Start key while a death's reload is loading leaves the player unable to walk
Run file alone, On death RESTART, Slot 1 loaded with no attempt open. Death, F7 about 3 s later (the reload was at its player step). Tried once; F7 a second time did not mend it.
- `Time.fixedDeltaTime` was 9 in the game that came up, not 1/60. W held for 2 s: 438.29 79 16.57 before and after (`cannot-walk.jpg`, left).
- The attempt is flagged, so a real run would be red: `Run mode: attempt 1 flagged - the game's movement values were changed: physics rate 0.1 Hz (the game's 60 Hz).`
- F7 again: loaded in 16.8 s, still 9, attempt 2 flagged the same. Only a restart of the game was seen to clear it.
- Log order: `Quick-load: loading slot 1 from in game (no menu)`, `Run mode: the reload on death gives way to the run start`, `Run start: 'ZZ save' ... loading through the game's own load in game (Resume)`, `in game after 20.0 s`.
- Likely cause, from docs/game-notes.md, not proved: `LevelLoader.Load` sets 9 for the load and puts back the value it found; the second load begins inside the first, finds 9 and keeps it. Any load started inside another could do the same (T-1384's steps are near this: read `fixedDeltaTime` after each).

## T-1550 (`logs-back.jpg`)
- 2 logs carried, WATCH a start with none, ESC: 2 on the shoulder, `Replay camera: hands put back - ... logs 0 -> 2`; G twice: 0 logs, the held weapon comes out.
- The same with Go during the replay: `logs 0 -> 2`, both models on.
- None carried, WATCH a start with 2, ESC: `logs 2 -> 0`, no log model left on the shoulder.
- One log was picked up with E, the other given by `AddItem`; in the later rounds both by the game's own `Lift`.

## T-1392
| Commit | Result |
|---|---|
| 8b1c838b, unknown end event | PASS. F7: RUN NOT STARTED, "update the tool first"; nothing loads |
| a8e59a6c, two categories named alike | PASS. Second one played: the report names `zz-save-2`. The page's name was not looked at |
| ab829c05, new version on death | PASS. After `(changed: ZZ new game v2)` the next `new game start (death)` says v2. The list is fetched at a load, so the first death after the change still said v1 |
| 9f580cf2, F7 during a death's reload | The line is there and the attempt stays open, once; the second F7 round of the list was not done that way. The new bug above shows here |
| c96de997, crash and hold | Crash PASS: `never ended (the game closed during it) - its log is queued as it is`, then sent. Hold back on: sent with `?hold=1`. Hold back OFF NOT TESTED: the bridge's `setting site.holdBack off` at the title answered `on -> on` (not looked into), and it is locked once a run was played. Do it with the mouse in Settings |
| d102829d, offline | PASS for the feature: site answering 503, categories listed, `the kept copy is the official save`, attempt started. A full disk or a cut file was not made |

## T-1380
- 3df7e71e PASS: run save, RESTART: `attempt 1 ended - death`, `restart on death`, attempt 2 at 0.00, no death screen. New game: the same. DEFAULT: the game's own capture.
- 62b80b18 PASS for the run save: `hundred` line right after `cave-enter`, once. The new-game half was not run.
- ad4e5cdc, 3fc968ce: not started.

## Seen, not judged
- After that death the aborted run was kept as `unfinished after 00:10.519`, though he died about 2 to 3 s in: the reload's time seems to be counted.
- `ArgumentOutOfRangeException ... List<GameObject>.get_Item` once at some run-save loads, right after control. Not looked into; not known whether the plain game has it.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\749032407954\scratchpad\t\tools` (copy the folder; replace that id and `nostalgic-noyce-053384`; build `scripts/build-mcp.py`). `..\dll\new` = this build; `..\..\bak` = the v0.24.492 starting copy.
- Practice file: `reset.sh`, `setup.sh`, `spots.sh`, `go.sh ../dll/new`.
- Official runs: `lsite.py <worktree> 5085` (local site, build `site/ForestSite` Release first), `gw.py` (here; port 5084, serves test categories and run saves, passes the rest on; `drop` in `../gw/mode.txt` = offline), `mkrun.py <version>` (here), config `Site.Url=http://127.0.0.1:5084`, `Site.Token` and `Site.TokenSite` empty, then `PRE='python cfg.py set ...' rm.sh run` (21 s to the title).
- During an attempt the bridge's `setting` is locked: set On death and the category in the config before the start. Finish: `cave-enter` by setting `ActiveAreaInfo._currentCave` NotInCaves, wait, Cave02.
- A paused game holds the bridge's `wait`: after ESC with no replay on, press ESC again.

## End
Game closed, lock free, local site and gateway stopped. Config, plugins (v0.24.492), patchers, log and saves equal my starting copy. Real registry: 2560x1664, only Unity's session times differ; nothing imported. Uploads went only to 127.0.0.1; speedrun.com key empty.
