# v0.24.541 tagged and played after release. "tester-1", 2026-12-31, 15:05 to 15:17 UTC

No `T-2186.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Tag v0.24.541 | **PASS**, at 4596125fd (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.541` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| Update from v0.24.540 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.541)' |
| Did Steam start the game | **PASS**: old one gone 15:13:42, Steam's `Running` 0 at 15:13:44, new game with `Running` 1 at 15:13:45; no `SteamAPI_Init() failed` in that log |
| X and Y sensitivity before and after | **PASS**: see below |
| Options > CONTROLS, released files, started by Steam | **PASS** (`controls.jpg`, full size at 1080): SEPARATE X AND Y and SENSITIVITY UNIT read as the game's own names, by eye the same white and size; at full size their letters are a little sharper. Unit GAME, so no MOUSE DPI row. Nothing on the page was pressed but BACK |
| Released files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 0.985 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

What `e2e.py --release` wrote on the released tasks was taken out again.

## The sensitivity

| | X | Y |
|---|---|---|
| Real registry, before the first start | 0.0783984363 | 0.0845706165 |
| v0.24.540 started by Steam, its CONTROLS page (`controls-540.jpg`) | 7.8 | 8.5 |
| v0.24.541 after the update, started by Steam (`controls.jpg`) | 7.8 | 8.5 |
| Real registry, after the update, and again at the end | the same bytes | the same bytes |

Read in the app's Terminal panel, outside the app's own copy of the registry (`output.txt`). The copy, 0.0721 / 0.0658, is unchanged too.

Not looked at here: the MOUSE DPI row's name in its new white (it needs CM or IN, and the unit was not to be changed).

## The PC afterwards

- v0.24.541's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run, logs and slot 1 of folder 0 are gone. The new settings (`SeparateMouseXY`, `SensitivityUnit`, `MouseDpi`) are missing in the config as before.
- Window size 2560x1664, read from the real registry after the last close.
- Game closed by its own exit, Steam runs and was not restarted, both locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Whole output: `output.txt`; pictures and logs: `C:/ForestCopies/t146`, my copy of the config there is deleted.
