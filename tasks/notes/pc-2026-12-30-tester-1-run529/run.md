# v0.24.529 tagged and played after release. "tester-1", 2026-12-30, 08:35 to 08:47 UTC

| Step | State |
|---|---|
| Tag v0.24.529 | **PASS**, at 16862f2c4 (main's head, its build, site and bot runs green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2157: PASS

| Step | State |
|---|---|
| a. `e2e.py --main --smoke --release v0.24.529`, the tag's Dev build, exe start with Steam closed, `alone`, slot list ANONYMOUS seen before the load | **PASS** 2/2, first try |
| b. Update from v0.24.528, started through Steam (title only) | **PASS**: offered at the first look, real Enter, both files staged |
| b. RESTART TO INSTALL, real Enter: the install | **PASS**: both files byte-equal to the release's, updater renewed, "up to date (v0.24.529)" |
| b. RESTART TO INSTALL: the game back through Steam | **PASS**, played once, see below |
| c. Release files, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 0.871 s |
| c. WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke529-watch.jpg`: the bar over the full width, the dial above it) |
| Errors and exceptions in the four kept logs | **PASS**: 0 |

Warnings in the spot's log: the same as in v0.24.528's smoke, none new (`SteamAPI_Init() failed` with Steam closed, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`).

## The restart: Steam started the game

The first restart by v0.24.528's new script. Steam had been started through explorer.exe; its real `pid` was not 0 and the real `Running` 1 before the restart (`steamlook.ps1`, WMI).

| Time | What |
|---|---|
| 08:43:46 | the old game gone |
| 08:43:48 | Steam: "Remove 242760 from running list"; the real `Running` read 0 at 08:43:49 |
| 08:43:50 | Steam: "adding PID 1088 as a tracked process", the new game, the only one |

- The new log has no `the restart started the game itself` line and no `SteamAPI_Init() failed`; the title shows build id 20229486. No save was loaded there.
- `watch.ps1` (a look every 0.5 s) listed no window of the script. The game's own launcher window (Play!) came up as at every start; I pressed it.
- Only the good case was met: Steam dropped the old game after 2 s. What the script does when Steam does not, and its window, were not seen.

## Seen on the way: "not found" for a minute after the release was up

At 08:42 the release listed both DLLs as uploaded, but their addresses still answered 404 while SHA256SUMS.txt answered 200; the same address with `?fresh=1` answered 302. About a minute later they were there. My waiting loop had asked for exactly these two addresses every 15 s since before they existed, so an old answer kept by GitHub is likely; not proved. I pressed UPDATE only after that. A loop that waits for a release should ask for SHA256SUMS.txt alone.

## The PC afterwards

- v0.24.529's released files and updater are installed. denis's config is byte-equal to the start (117 files), `runner.txt` lists the live site's line only.
- Saves equal to the start; my slot 1 of folder 0 is gone.
- Saved window size: 2560x1664 at the start, 1920x1080 after the tests, put back by `window-size.py back`; read again through WMI: 2560x1664, not full screen.
- Game closed, Steam runs through explorer.exe, locks free, `game-copy.py off` run. My copy of the config is deleted. Nothing was sent to speedrun.com or the live site by the tests.
- What `e2e.py --release` wrote on the released tasks was taken out again; no evidence recorded in the task file. The timed spot was a spot file put in by hand, taken out after.
