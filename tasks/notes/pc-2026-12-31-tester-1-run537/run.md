# v0.24.537 tagged and played after release. "tester-1", 2026-12-31, 09:01 to 09:12 UTC

| Step | State |
|---|---|
| Tag v0.24.537 | **PASS**, at f8d40c3b6 (main's head; its build and site runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2178: PASS

No `T-2178.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.536 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.537)' |
| Did Steam start the game | **PASS**: old one gone 09:08:45, Steam's `Running` 0 at 09:08:47, new game with `Running` 1 at 09:08:48; no `SteamAPI_Init() failed` in that log, no window of the script seen |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS, 0.217 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe start, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| `e2e.py --main --smoke --release v0.24.537` on the tag's Dev build, exe start, slot list ANONYMOUS seen before the load (`slots.jpg`) | **PASS** 2/2, first try |

The run was only 0.2 s long because the end zone is close to the start; the replay is as short.
The smoke plays none of v0.24.537's own changes. No crash, no Windows Firewall question. Whole output: `output.txt`.
What `e2e.py --release` wrote on the released tasks was taken out again.
