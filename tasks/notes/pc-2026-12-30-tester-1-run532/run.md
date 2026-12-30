# v0.24.532 tagged and played after release. "tester-1", 2026-12-30, 19:49 to 20:07 UTC

| Step | State |
|---|---|
| Tag v0.24.532 | **PASS**, at 1674ca3fa (main's head, its build, site and bot runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2165: PASS

| Step | State |
|---|---|
| b. Update from v0.24.531 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both, both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.532)' |
| b. Did Steam start the game | **PASS**: old one gone 19:59:39, Steam's `Running` 0 at 19:59:41, new game with `Running` 1 at 19:59:42; no `SteamAPI_Init() failed`, no window of the script seen |
| c. Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start with Steam closed, ANONYMOUS, 0.983 s first try; F9 to the end, real ESC back at the result panel (`smoke532-watch.jpg`) |
| c. The log | **PASS**: no error or exception; warnings: `SteamAPI_Init() failed` (Steam closed), the dead site address twice, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`, the same kinds as v0.24.531's |
| a. `e2e.py --main --smoke --release v0.24.532` on the tag's Dev build, exe start with Steam closed, slot list ANONYMOUS seen before the load (`smoke532-slots.jpg`) | **PASS** 2/2, first try; no exception or error in that log but the known `SteamAPI_Init() failed` |

No Windows Firewall question came up. The smoke plays none of v0.24.532's own changes.

## The PC afterwards

- v0.24.532's released files (byte-equal) and its updater are installed.
- denis's config (117 files) and saves (48) are byte-equal to the start; my spot, its run and my slot 1 of folder 0 (a copy of slot 5) are gone.
- Window size 2560x1664, read through WMI. Game closed, Steam runs through explorer.exe, `game-copy.py off` run.
- Nothing was sent to speedrun.com or the live site. My copies of the config and saves are deleted.
- What `e2e.py --release` wrote on the released tasks was taken out again; no evidence recorded in the task file.
