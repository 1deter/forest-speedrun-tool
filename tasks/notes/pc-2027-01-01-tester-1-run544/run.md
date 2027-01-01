# v0.24.544 tagged and played after release (T-2233). "tester-1", 2027-01-01, 00:50 to 01:02 UTC

| Step | State |
|---|---|
| Tag v0.24.544 | **PASS**, at b99eb5c62 (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.544` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| Update from v0.24.543 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.544)' |
| Did Steam start the game | **PASS**: old one gone 00:58:08, Steam's `Running` 0 at 00:58:10, one new game at 00:58:12; build id 20229486, no `SteamAPI_Init() failed` in that log |
| Released files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 0.983 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The logs | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

Save slot 5 of the anonymous folder, named in `.forest-root` (main folder, `slot=5`).
What `e2e.py --release` wrote on the released tasks was taken out again; T-2233's own record is not touched.
The release's own changes (suitcases, burning weapon and throw mark in replays, 100% headings, SURE?) were not looked at here.
Seen in passing: the first line of this version's list starts with a small letter ("suitcases near you ..."), as in CHANGELOG.md.

## The PC afterwards

- v0.24.544's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run and logs are gone.
- Window size 2560x1664, read again after the last close.
- Game closed by its own exit, Steam runs. Locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Pictures and logs: `C:/ForestCopies/t149`, my copy of the config there is deleted.
