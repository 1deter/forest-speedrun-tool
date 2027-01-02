# v0.24.554 tagged and played after release (T-2247). "tester-1", 2027-01-01 23:55 to 2027-01-02 00:07 UTC

| Step | State |
|---|---|
| Tag v0.24.554 | **PASS**, at e71600251 (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.554` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| ENDGAME's event list of a checkpoint, 1920x1080, Dev build (T-2884) | **PASS**: "KEYCARD DOOR (VAULT OR GOLD)" whole; all 20 names seen whole, the list's own record of cut rows is empty for them (`endgame-list.jpg`) |
| Update from v0.24.553 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.554)' |
| Did Steam start the game | **PASS**: old one gone 00:03:41, Steam's `Running` 0 at 00:03:43, one new game at 00:03:43, `Running` 1 at 00:03:44; build id 20229486, no `SteamAPI_Init() failed` in that log |
| Released files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 0.983 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`) |
| The logs | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

Save slot 5 of the anonymous folder, named in `.forest-root` (main folder, `slot=5`).
What `e2e.py --release` wrote on the released tasks was taken out again; T-2247's and T-2884's records hold the evidence.
The release's other changes (dragging the list's bar, the arrow above 1920x1080) were not looked at here.

For the scripts: `play-hands.py` ended with exit 1 on its window-size line ("was 1920x1080 before this round, not the author's 2560x1664"),
though `window-size.py show` said 2560x1664 just before. The step itself passed. Not looked into.

## The PC afterwards

- v0.24.554's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run and logs are gone.
- Window size 2560x1664, read again after the last close.
- Game closed by its own exit, Steam runs. Locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Pictures and logs: `C:/ForestCopies/t159`, my copy of the config there is deleted.
