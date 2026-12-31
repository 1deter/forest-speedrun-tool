# v0.24.536 tagged and played after release. "tester-1", 2026-12-31, 06:58 to 07:20 UTC

| Step | State |
|---|---|
| Tag v0.24.536 | **PASS**, at d9f55a658 (main's head; its build, site and bot runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2176: PASS

No `T-2176.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.535 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.536)' |
| Did Steam start the game | **PASS**: old one gone 07:10:48, Steam's `Running` 0 at 07:10:49, new game with `Running` 1 at 07:10:51; no `SteamAPI_Init() failed` in that log, no window of the script seen |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS, 0.217 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe start, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| `e2e.py --main --smoke --release v0.24.536` on the tag's Dev build, exe start, slot list ANONYMOUS seen before the load (`slots.jpg`) | **PASS** 2/2, first try |

The run was only 0.2 s long because I put the end zone close to the start; the replay is as short.
The smoke plays none of v0.24.536's own changes (stakes, the watcher's boss, co-op notices, the hints).
No crash, no Windows Firewall question. Whole output: `output.txt`.

## T-2838 (fe092b4d4): NOT PLAYED

The Dev build was built and started up to the slot list, then closed with nothing loaded: the session was past its 250k context cap.
Nothing is known yet of steps 1 to 4 or the two reads.

`t2838-scripts/` holds what I had written for it, **never run**: pieces for `play-hands.py do`, in this order: `p0` (helpers), `p1` and `p1b` (step 1, both tries),
`p2` (step 2), `p3` (step 3's run and read 1), `p3w` (the paused jumps), `p4` (step 4), and `sheet.py` for the pictures.
Read 2 (a thrown Molotov, a cannibal's fire bomb) has no piece. The start: `python scripts/play-hands.py --main --slot 1 --by tester-1 --wait 600` in the background on a checkout of that
commit, with the test settings in and a slot 1 in folder 0 (a copy of slot 5), a look at the slot list, `play-hands.py ok`.

## The PC afterwards

- v0.24.536's released files (byte-equal) are installed, and the updater is the one inside them.
- denis's config (117 files) and saves (48, the nested copy not counted) are byte-equal to the start; my spot, its run, my logs and my slot 1 of folder 0 are gone. The nested `TheForest\TheForest` was not touched.
- **Window size:** it read 1920x1080 before my first start, so something before this session lost it. I wrote 2560x1664 into the file `window-size.py keep` had made; `back` put that in place, read through WMI.
- Game closed, Steam runs (never restarted), locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. My copy of the config is deleted; `C:/ForestCopies/t128/saves` holds the kept saves.
- `restore_*.py` in older tool folders under `C:/ForestCopies` also cover the save folder: run with no backup beside them they would delete every save. Use `keep-saves.py` alone.
- What `e2e.py --release` wrote on the released tasks was taken out again.
