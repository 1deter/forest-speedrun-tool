# v0.24.558 tagged and played after release (T-2215). "tester-1", 2027-01-02, 11:17 to 11:38 UTC

| Step | State |
|---|---|
| Tag v0.24.558 | **PASS**, at 10d31c073 (on main, its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |
| `e2e.py --main --smoke --release v0.24.558` on the tag's Dev build, exe start | **PASS** 2/2, first try, ANONYMOUS seen before the load |
| Update from v0.24.557 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.558)' |
| Did Steam start the game | **PASS**: old one gone 11:33:45, Steam's `Running` 0 at 11:33:48, one new game at 11:33:49, `Running` 1 at 11:33:50; build id 20229486, no `SteamAPI_Init() failed` in that log |
| Released files: a timed spot with real R (RESTART) and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS (`slots.jpg`), 0.982 s first try; the spot had no start state, so RESTART was a teleport; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`) |
| The logs | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe starts, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |

Not played here: v0.24.558's own changes (the cheaper search for buildings, the feathers of the watcher's birds); this is the smoke only.

What `e2e.py --release` wrote on the released tasks was taken out again; T-2215's record holds the evidence.

## The PC afterwards

- v0.24.558's released files (byte-equal) are installed, with the updater patcher they wrote themselves.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, run and logs are gone.
- Window size: it read 1920x1080 after the last close, `window-size.py back` put 2560x1664 back. Borderless comes from denis's own config, which is back.
- Game closed by its own exit, Steam runs. Locks free, `game-copy.py off` run.
- Nothing was sent to speedrun.com or the live site. Pictures and logs: `C:/ForestCopies/t163`.
