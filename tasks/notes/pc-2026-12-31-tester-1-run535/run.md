# v0.24.535 tagged and played after release. "tester-1", 2026-12-31, 03:24 to 03:43 UTC

| Step | State |
|---|---|
| Tag v0.24.535 | **PASS**, at ee0d79516 (main's head, its build, site and bot runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2174: PASS

There is no `T-2174.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.534 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`smoke535-update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.535)' |
| Did Steam start the game | **PASS**: old one gone 03:37:07, Steam's `Running` 0 at 03:37:09, new game with `Running` 1 at 03:37:10, tracked by Steam (steamlook.ps1); no `SteamAPI_Init() failed`, no window of the script seen |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start with Steam closed, ANONYMOUS, 0.983 s first try; F9 to the end, real ESC back at the result panel (`smoke535-watch.jpg`) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` with Steam closed, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`). First load: `the title's FocusLostAudio copy stays` (T-2212), as meant |
| `e2e.py --main --smoke --release v0.24.535` on the tag's Dev build, exe start with Steam closed, slot list ANONYMOUS seen before the load (`smoke535-slots.jpg`) | **PASS** 2/2, first try |

No crash, no Windows Firewall question.
The smoke plays none of v0.24.535's co-op, water, wind and pause changes. Whole output: `output.txt`.

Two slips of mine, neither the game's:
- The first start did nothing: a fresh worktree has no `tools/BridgeMcp/bin/cli` until `e2e.ensure_cli()` has run, and the kept `go.py` waits two minutes without saying so.
- Before the Dev build's load one click fell into the intro and the next one opened MULTIPLAYER; BACK, nothing was hosted or joined.

## The PC afterwards

- v0.24.535's released files (byte-equal) and its updater are installed.
- denis's config (117 files) and saves (48, the nested copy not counted) are byte-equal to the start; my spot, its run, my logs and my slot 1 of folder 0 (a copy of slot 5) are gone. The nested `TheForest\TheForest` was not touched.
- Window size 2560x1664, read through WMI. My game closed, Steam runs and is signed in, my locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Steam was closed and started once, while no game ran. Tester-2's game was closed by its tester (the `alone` lock asked for it); the lock was held from 03:29 to 03:42.
- Nothing was sent to speedrun.com or the live site. My copy of the config is deleted; `C:/ForestCopies/t126/saves` holds the kept saves.
- What `e2e.py --release` wrote on the released tasks was taken out again; no evidence recorded in the task file.
