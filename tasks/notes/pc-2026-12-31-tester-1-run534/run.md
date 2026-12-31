# v0.24.534 tagged and played after release. "tester-1", 2026-12-31, 00:57 to 01:12 UTC

| Step | State |
|---|---|
| Tag v0.24.534 | **PASS**, at 7494e30d9 (main's head, its build, site and bot runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2171: PASS

There is no `T-2171.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.533 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both, both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.534)' |
| Did Steam start the game | **PASS**: old one gone 01:06:37, Steam's `Running` 0 at 01:06:39, 1 at 01:06:40, new game seen 01:06:41, tracked by Steam (steamlook.ps1); no `SteamAPI_Init() failed`, no window of the script seen |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start with Steam closed, ANONYMOUS, 0.984 s first try; F9 to the end, real ESC back at the result panel (`smoke534-watch.jpg`) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` with Steam closed, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| `e2e.py --main --smoke --release v0.24.534` on the tag's Dev build, exe start with Steam closed, slot list ANONYMOUS seen before the load (`smoke534-slots.jpg`) | **PASS** 2/2, first try |

The Dev build was built with notes added on top of the tag; no other file differs. No crash, no Windows Firewall question.
The smoke plays none of v0.24.534's mushroom, cave and sound changes. Whole output: `output.txt`.

## The save folder's copy of itself: ONLY A COPY

`keep-saves.py nested` of 73556904f, every game closed: 48 files in `TheForest\TheForest`, 48 the same as outside it, 0 with no equal. Nothing newer inside.
It was not touched, nor was any backup of 30 December.

## The crash files

`crashes.md`, and `../T-0787-dumps.md` for the script's text.

## The PC afterwards

- v0.24.534's released files (byte-equal) and its updater are installed.
- denis's config (117 files) and saves (48, the nested copy not counted) are byte-equal to the start; my spot, its run, my logs and my slot 1 of folder 0 (a copy of slot 5) are gone.
- Window size 2560x1664, read through WMI. My game closed, Steam runs and is signed in, my locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Steam was closed and started once, while no game ran.
- Nothing was sent to speedrun.com or the live site. My copy of the config is deleted; `C:/ForestCopies/t123/saves` holds the kept saves.
- What `e2e.py --release` wrote on the released tasks was taken out again; no evidence recorded in the task file.
