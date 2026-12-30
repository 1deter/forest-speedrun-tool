# v0.24.528 tagged and played after release. "tester-1", 2026-12-30, 04:00 to 04:14 UTC

| Step | State |
|---|---|
| Tag v0.24.528 | **PASS**, at 889bc2f61 (main's head, its build and bot runs green) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2155: PASS

| Step | State |
|---|---|
| a. `e2e.py --main --smoke --release v0.24.528`, the tag's Dev build, exe start with Steam closed, `alone`, slot list ANONYMOUS seen before the load | **PASS** 2/2, first try |
| b. Update from v0.24.527, started through Steam (title only) | **PASS**: offered at the first look, real Enter, both files staged |
| b. RESTART TO INSTALL, real Enter: the install | **PASS**: both files byte-equal to the release's, updater renewed, "up to date (v0.24.528)" |
| b. RESTART TO INSTALL: the game back through Steam | **PASS**, played once, see below |
| c. Release files, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 0.870 s |
| c. WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke528-watch.jpg`) |
| Errors and exceptions in the five kept logs | **PASS**: 0 |

Warnings in the spot's log, all of the set-up or known: `SteamAPI_Init() failed` (Steam closed), the dead site address twice, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet` once at the start.

Test settings were in for every start, the update's too (v0.24.527's smoke used denis's own there); only the three `[Network]` values were denis's for the update, so that it was offered.

## The restart: Steam started the game

It was v0.24.527's script. Steam had been started through explorer.exe, its real `pid` was not 0, the real `Running` 1 before the restart (`steamlook.ps1`, WMI).

| Time | What |
|---|---|
| 04:08:58 | the old game gone |
| 04:09:00 | Steam: "Remove 242760 from running list", the real `Running` 0 |
| 04:09:01 | Steam: "adding PID 18404 as a tracked process", the new game |

- The new log has no `the restart started the game itself` line, and the title shows build id 20229486: Steam was in the game. No save was loaded there.
- The game's own launcher window (Play!) came up as at every start; I pressed it.
- v0.24.527's smoke failed here twice with `WaitingPrevProcess` and `AppError_16`. This time Steam dropped the old game after 2 s. One try, so it does not show that the old script is right.

## The PC afterwards

- v0.24.528's released files and updater are installed. denis's config is byte-equal to the start (117 files), `runner.txt` lists the live site's line only.
- Saves equal to the start. My slot 1 of folder 0 is gone. Two `Slot5.e2e-backup` folders seen at the start were gone at the end; I did not touch them (a suite makes and removes such copies, tester-2 was playing then).
- **The saved window size** (real registry, WMI): 2560x1664 before my first start, **1920x1080 after the tests**. Set back in the game's own Options, in a game started from Steam; 2560x1664, not full screen, after it was closed. Which of my starts changed it was not looked for.
- Game closed, Steam runs through explorer.exe, locks free, no hold was taken. My copy of the config is deleted. Nothing was sent to speedrun.com or the live site by the tests.
- What `e2e.py --release` wrote on the released tasks was taken out again; no evidence recorded in the task file. The timed spot was a spot file put in by hand, taken out after.
