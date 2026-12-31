# v0.24.540 tagged and played after release. "tester-1", 2026-12-31, 13:40 to 13:52 UTC

No `T-2184.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Tag v0.24.540 | **PASS**, at adec3c2aa (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.540` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| Update from v0.24.539 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.540)' |
| Did Steam start the game | **PASS**: old one gone 13:48:06, Steam's `Running` 0 at 13:48:08, new game with `Running` 1 at 13:48:10; no `SteamAPI_Init() failed` in that log |
| Options > CONTROLS, released files, started by Steam | **PASS**, twice (right after the update, and in a second start after a close): X 7.8, Y 8.5, two rows, SEPARATE X AND Y ticked (`controls.jpg`). Nothing on the page was pressed but BACK |
| Released files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 1.002 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

What `e2e.py --release` wrote on the released tasks was taken out again.

## To know: denis's own sensitivity is 7.8 / 8.5, not 7.2 / 6.6

- A game that Steam starts uses the real registry; a script or a game started by its exe from the Claude app uses the app's own copy. The copy holds X 0.0721, Y 0.0658, and earlier notes (gate540) call those denis's own.
- The Steam-started game shows 7.8 / 8.5. That is what the game itself reported on 20 December (`tasks/notes/T-0996.md`: 0.0784 / 0.0846), so the update left them alone.
- I did not read the real values just before the update: my reading then was of the copy. The comparison is with 20 December, to the one decimal the page shows.
- The copy's values are byte-equal before and after too.

The hitch after a finish (T-2208) was not measured here; gate540 did that.

## The PC afterwards

- v0.24.540's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run, logs and slot 1 of folder 0 are gone. `SeparateMouseXY` is missing in the config as before; the tool turns the tick on by itself because X and Y differ.
- Window size 2560x1664, read through WMI after the last close.
- Game closed by its own exit, Steam runs and was not restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Whole output: `output.txt`; pictures and logs: `C:/ForestCopies/t143`, my copy of the config there is deleted.
