# v0.24.542 tagged and played after release, with session 0. "tester-1", 2026-12-31, 18:40 to 18:56 UTC

No `T-2188.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Tag v0.24.542 | **PASS**, at 196c47314 (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version. For about 20 s after the upload `ForestOverlay.dll` could not be fetched, then it could |
| `e2e.py --main --smoke --release v0.24.542` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| Update from v0.24.541 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.542)' |
| Did Steam start the game | **PASS**: old one gone 18:49:10, Steam's `Running` 0 at 18:49:12, new game at 18:49:13; build id 20229486, no `SteamAPI_Init() failed` in that log |
| Released files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 0.983 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

What `e2e.py --release` wrote on the released tasks was taken out again.
The release's own changes (far waterfalls, cave darkness, the RUN NOT STARTED words) were not looked at here.

## Session 0: Steam and the restart

All on the released v0.24.542 files, real mouse and Enter. `watch2.py` looked ten times a second for the game, Steam, script processes and every new visible window (`output.txt`).

| Task | Seen | State |
|---|---|---|
| T-0606 | Switch to PRACTICE with Steam closed: the script opened Steam, Steam started one game 3.6 s after the old one was gone, build id 20229486, practice file loaded; no second game in the 90 s after it. Switch to RUN with Steam open: one game, 3.5 s | **PASS** |
| T-0990 | Both switches and the install: `cmd` ran for 5 to 6 s with no window, the only new windows were Steam's and the game's; BepInEx loaded each time. The box as its mock's words, plain ENTER and ESC caps (`switch-box.jpg`, `switch-back-box.jpg`); the rules above and below the Tool row can be seen with the box closed at 1080p (`update.jpg`) and dimmed under it | **PASS**, left open: `tasks.py` takes no in-game evidence `--by tester-1` |
| T-1750 | Steam free: started by Steam 3.5 s after the old game was gone, the account's build id. Its other half, Steam still counting the closed game, passed in game on 24 December; it did not come up today | **PASS** with that day's |

Not seen: a game folder with letters outside ASCII, a download of the practice file at the switch, the script's own error windows. No script file was left in the temp folder.

## The PC afterwards

- v0.24.542's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run, logs and slot 1 of folder 0 are gone.
- Window size 2560x1664, read again after the last close.
- Game closed by its own exit. Steam was closed once by its own exit for T-0606 and opened again by the switch; it runs, signed in. Locks free, `game-copy.py off` run, `runner.txt` lists the live site alone.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question seen. Pictures and logs: `C:/ForestCopies/t147`, my copy of the config there is deleted.
