# v0.24.530 tagged and played after release. "tester-1", 2026-12-30, 11:34 to 11:45 UTC

| Step | State |
|---|---|
| Tag v0.24.530 | **PASS**, at 1a96043bd (main's head, its build, site and bot runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there about 6 min after the push, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2161: PASS

| Step | State |
|---|---|
| a. `e2e.py --main --smoke --release v0.24.530`, the tag's Dev build, exe start with Steam closed, `alone`, slot list ANONYMOUS seen before the load | **PASS** 2/2, first try |
| b. Update from v0.24.529, started through Steam (title only) | **PASS**: offered at the first look, real Enter, both files staged |
| b. RESTART TO INSTALL, real Enter: the install | **PASS**: both files byte-equal to the release's, updater renewed, "up to date (v0.24.530)" |
| b. RESTART TO INSTALL: the game back through Steam | **PASS**, played once, see below |
| c. Release files, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 0.871 s |
| c. WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke530-watch.jpg`) |
| Errors and exceptions in the four kept logs | **PASS**: 0 |

Warnings in the spot's log: the same set as in v0.24.529's smoke, compared by script, none new (`SteamAPI_Init() failed` with Steam closed, the dead site address twice, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`).

The suite ran through a wrapper that starts the game from the exe (`pc-2026-12-22-tester-1g/tools/e2eexe.py`); `e2e.py` itself starts it through Steam.

## The restart: Steam started the game

v0.24.529's script. Steam had been started through explorer.exe; its real `pid` was not 0 and the real `Running` 1 before the restart (`steamlook.ps1`, WMI).

| Time | What |
|---|---|
| 11:41:58 | the old game gone |
| 11:42:00 | Steam: "Remove 242760 from running list"; the real `Running` read 0 |
| 11:42:01 | Steam: "adding PID 9792 as a tracked process", the new game, the only one |

- The new log has no `the restart started the game itself` line and no `SteamAPI_Init() failed`; the title shows build id 20229486. No save was loaded there.
- `watch.ps1` (a look every 0.5 s) listed no window of the script. The game's own launcher window (Play!) came up as at every start; I pressed it.
- Only the good case was met: Steam dropped the old game after 2 s. The script's window was not seen.

## Not looked at

The smoke plays none of v0.24.530's own changes (lakes, half-cut trees, online runs' splits, the later send, the book); those were the gate's.

## The PC afterwards

- v0.24.530's released files and updater are installed. denis's config is byte-equal to the start (117 files), `runner.txt` lists the live site's line only.
- Saves equal to the start; my slot 1 of folder 0 is gone.
- Saved window size: 2560x1664 at the start, 1920x1080 after the tests, put back by `window-size.py back`; read again through WMI: 2560x1664, not full screen.
- Game closed, Steam runs through explorer.exe, locks free, `game-copy.py off` run. My copies of the config and saves are deleted. Nothing was sent to speedrun.com or the live site by the tests.
- What `e2e.py --release` wrote on the released tasks was taken out again; no evidence recorded in the task file. The timed spot was a spot file put in by hand, taken out after.
