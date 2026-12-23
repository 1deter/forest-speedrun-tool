# PC tester "tester-1", part 62, 2026-12-23: v0.24.493 released, updated to, smoke, three replay fixes

Main install, Slot 1, 1920x1080. Goes on from part 61 (`pc-2026-12-23-tester-1bs`). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here.

Tag v0.24.493 on 689564982 (CI green before the tag). Release: pre-release, both files and SHA256SUMS.txt; the downloaded files match it.

| Item | Result |
|---|---|
| T-1572, updating v0.24.492 by hand | PASS but for the restart button: the Updates window opened by itself at the title with the notes, UPDATE, DOWNLOADED, both files staged; the next start installed both and the updater ("Update check: up to date (v0.24.493)"), 30 modules, installed files equal the release. RESTART TO INSTALL closed the game but nothing came back: it starts through Steam, which was stuck (below) |
| T-1572, `e2e.py --smoke`, Dev build of the tag | PASS 2/2 (launch, restart) |
| T-1572, live site | home, a category's times, practice list, a spot page load; an unknown address says NOT FOUND (404). A run page was not opened: the pages I saw link only to speedrun.com |
| T-1572, the rest | NOT DONE: runmode with the run file alone; step 3 (a run beside a building, WATCH and ESC on the release files), 4 (an older run), 5 (death and restart) |
| T-1225, the map | PASS, `map.jpg`: one run watched with empty hands, own map, own compass, axe and lighter: the runner's map each time, nothing of the watcher's. With the own map the line names `169 = 196` |
| T-1227, a gate from before the run | PASS, `gate.jpg` row 1 and 2: one leaf, shut and opened with Take; shutting, shut, opening, open as in the run. After ESC the real leaf is at 270 as before |
| T-1227, a gate built in the run | **FAIL in part**, `gate.jpg` row 3 and 4: one gate seen, none before it was built, its use shows. Its own opening after the build does not: at 15.0 s it is open in the run and shut in the replay, until its first use at 16.1 s. The file's first `wp` line of it is at 16.077 s |
| T-1352 | PASS for clean ones, `cannibal.jpg`: a clean `EnemySkin_Male2` (material 0.4 / 0.6 / 1 / 0), Male3, Male4, Female: `_Damage1-4` 0 live and in the copy at 5 moments, pictures alike |
| T-1366, T-1367, T-1368 | NOT STARTED |

Not covered: a gate with two leaves, a used and hit gate, watching the built gate after a load without it; a cannibal with blood on it (three `EnemyHealth.Hit(8)` left `_Damage1-4` at 0), a burning one, an older recording; meat, fish, bow, slingshot and tape in both hands, the map in a cave, the own map after ESC.

## Steam is stuck
Steam still counts the last tester's game (PID 25372, started 09:48:55, long gone) as running and refuses every start: `AppError_16`. I did not restart Steam. Every start here was `TheForest.exe` itself. Until Steam is restarted the game does not start from it, for denis neither. Started like that the game has no Steam sign-in and reads `0\SinglePlayer`; I put a copy of Slot1 there and took it out again.

## Seen beside
- The release files answered 404 for a while after the upload where they had been asked for before it (the wait loop does that): a download by address in the first minutes can get "Not Found" as a 9 byte file. `gh release download` was right at once.
- `e2e.py --smoke --release` writes a line into the notes of every task of the release and changes tasks.jsonl; I put those back, so the smoke is recorded here only.
- `InitAdditionTrigger` NullReferenceException, once per gate built by the probe (points set by hand): not seen as the plugin's.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\340040220400\scratchpad\t\tools` (part 61's; `stlaunch.sh` now starts the exe) and `..\..\t44\tools` (tester-2's, moved to the main install with `port.py`; probe `..\rprobe`, number 718, built against `t\dll\dev`). `t\dll\rel` = the release files, `..\..\bak` = the v0.24.492 starting copy.
- Start: lock, `testcfg.py`, tokens and speedrun.com key empty, `BorderlessWindowed=false`, Slot1 into `0\SinglePlayer`, `stlaunch.sh`, then `up.py` in t44 (slot 1, probe, items), `zzspots.py` before the start.
- New, also here: `mapt.py [run]`, `gb.py`, `gr.py` (run) with `gw1.py` / `gw2.py` (watch), `can.py` with `canw.py`. `R.py` copies a run to a path without spaces before `~Rep Watch`.

## End
Game closed, lock free. v0.24.493 (release files, its updater) on the main install; config, spots, runs, log and saves equal my starting copy. Real registry unchanged, 2560x1664 windowed; nothing imported. Uploads were off and the site address dead the whole time. Tokens: never printed.
