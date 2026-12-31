# v0.24.543 tagged and played after release. "tester-1", 2026-12-31, 21:52 to 22:04 UTC

No `T-2231.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Tag v0.24.543 | **PASS**, at e077d7f98 (main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.543` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| Update from v0.24.542 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.543)' |
| Did Steam start the game | **PASS**: old one gone 22:01:00, Steam's `Running` 0 at 22:01:03, one new game at 22:01:04; build id 20229486, no `SteamAPI_Init() failed` in that log; no console window |
| Released files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 0.983 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The logs | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

The slot was slot 5 of the anonymous folder itself, named in `.forest-root` (main folder, `slot=5`), so no save had to be copied to slot 1.
What `e2e.py --release` wrote on the released tasks was taken out again.
The release's own changes (suitcases, bushes, cave starts in replays) were not looked at here.

## The PC afterwards

- v0.24.543's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run and logs are gone.
- Window size 2560x1664, read again after the last close.
- Game closed by its own exit, Steam runs. Locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Pictures and logs: `C:/ForestCopies/t148`, my copy of the config there is deleted.
