# v0.24.527 tagged and played after release. "tester-1", 2026-12-28 from 04:12 UTC

| Step | State |
|---|---|
| Tag v0.24.527 | **PASS**, at b600f7a4a (its build and bot runs green) |
| The release | **PASS**: run 52222559465 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2147: PASS, but RESTART TO INSTALL came back without Steam, 2 of 2

| Step | State |
|---|---|
| `e2e.py --main --smoke --release v0.24.527`, the tag's Dev build, exe start with Steam closed, `alone`, test settings, slot list ANONYMOUS seen before the load | **PASS** 2/2, first try |
| Update from v0.24.526, denis's own settings, started through Steam (title only) | **PASS** twice: offered at the first look, real Enter, both files staged |
| RESTART TO INSTALL, real Enter: the install | **PASS** twice: both files byte-equal to the release's, updater renewed, "up to date (v0.24.527)" |
| RESTART TO INSTALL: the game back through Steam | **FAIL** twice, see below |
| Release files, test settings, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 0.865 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke527-watch.jpg`) |
| Errors and exceptions in the five kept logs | **PASS**: 0 (only the `SteamAPI_Init() failed` warning; two of them are the restarts below) |

## The restart

| | Try 1 | Try 2 |
|---|---|---|
| Steam asked for the game | 04:24:21 | 04:29:22 |
| Steam: `WaitingPrevProcess`, then `AppError_16` | 04:24:26 | 04:29:27 |
| The script's fallback had the exe up | 04:25:58 | 04:30:58 |
| `Update: the restart started the game itself, not through Steam; Steam in the game:` | NO | NO |

- The runner waits about 95 s with no game and nothing on screen, then has the title with STARTED WITHOUT STEAM, "your saves don't show, close the game, restart Steam and start it there" (`smoke527-no-steam.jpg`). That line is right. After Steam was closed and opened, the next start was normal.
- Steam still counted the old game: it went on starting its overlay for the ended process (04:24:32 to 04:24:57), and stopped tracking it only when Steam was closed (try 1, try 2).
- The restart is done by v0.24.526's code. Nothing of the updater or the restart script differs between v0.24.526 and v0.24.527, so it is not new in this release.
- **The PASS of `pc-2026-12-28-tester-1-run526` was no restart through Steam either:** its log says "the restart started the game itself, not through Steam; Steam in the game: yes", and Steam's log has no launch request for it. There the script did not ask Steam first; here it did.
- Not known: why the script asked Steam at once here. A guess: it saw `Running` as 0. My own reads of `Running` said 1 all the time, but `reg query` in this session may show the Claude app's private registry copy, so they prove nothing.
  Not known either: whether it happens to a runner whose Steam was not started from a script. T-1750 (the restart) and T-0926 (Steam stuck after a close) are the tasks near it. No new task was filed.
- Steam's log lines: `C:\ForestCopies\t100\out\steam-console.txt`, the game logs beside it.

What `e2e.py --release` wrote on the released tasks was taken out again. The timed spot was a spot file put in the spots folder by hand, taken out after. The scripts are run526's `tools/` with the paths changed.

## The PC afterwards

v0.24.527's released files and updater; denis's config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; saved window size 2560x1664, not full screen (read through WMI after the last game closed);
game closed, Steam restarted and running, my locks free. My copy of the config is deleted. Nothing was sent to speedrun.com or the live site by the tests.
