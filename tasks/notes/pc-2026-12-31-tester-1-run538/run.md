# v0.24.538 tagged and played after release, then session X. "tester-1", 2026-12-31, 10:22 to 10:51 UTC

| Step | State |
|---|---|
| Tag v0.24.538 | **PASS**, at f61adcd11 (main's head; its build green; the tag did not exist before) |
| The release | **PASS**: both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version |

## T-2180: PASS

No `T-2180.md` in the tree; the steps are those of the task's own record.

| Step | State |
|---|---|
| Update from v0.24.537 (its released files, started through Steam), RESTART TO INSTALL | **PASS**: offered at the first look, real Enter for both (`update.jpg`), both DLLs byte-equal to the release's, updater renewed, 'up to date (v0.24.538)' |
| Did Steam start the game | **PASS**: old one gone 10:33:33, Steam's `Running` 0 at 10:33:35, new game with `Running` 1 at 10:33:37; no `SteamAPI_Init() failed` in that log, no window of the script seen |
| Release files: a timed spot with real R and W, WATCH, ESC | **PASS**: exe start, ANONYMOUS, 0.217 s first try; F9 to the end, real ESC back at the result panel (`spot-watch-esc.jpg`: the finish, WATCH, after ESC) |
| The log | **PASS**: no error or exception of the plugin; the warnings are the known ones (`SteamAPI_Init() failed` at the exe start, the dead site address, HarmonyX `isBatchMode`, `FirstPersonCharacter not found yet`) |
| `e2e.py --main --smoke --release v0.24.538` on the tag's Dev build, exe start, slot list ANONYMOUS seen before the load (`slots.jpg`) | **PASS** 2/2, first try |

The run was only 0.2 s long because the end zone is close to the start. The smoke plays none of v0.24.538's own changes.
Before the first start my launch did nothing for two minutes: this fresh worktree had no `tools/BridgeMcp/bin/cli` yet (`e2e.ensure_cli()` builds it). No fault of the tool.
What `e2e.py --release` wrote on the released tasks was taken out again.

## Session X, main install, Dev build of f61adcd11, uploads off, slot list ANONYMOUS at each start

| Command | State |
|---|---|
| `46 --only 1 1d` | **PASS**: 25 pass, 7 to look at, all right (`46-off.jpg`). With Timing off Edit HUD lists Values and Inputs alone, and KEYS has no key of the finish screen; the ticks of Timer and Finish screen are as before once it is on again. `1da` shows nothing for or against: the timer had no 100% lines |
| `48 --only 1 2 3` | **Played: 24 pass, 18 to look at, 6 FAIL**. In the pictures I see no fault of the tool for the six (`48-timer.jpg`), see below |
| `6 --only 2` | 7 to look at, **all right** (`6-five.jpg`): PERSONAL BEST and its deltas, the slower run red with one gold, SAVED / LOST, no heading with every column off, the current split's live delta green, ABORTED red |

The six FAIL lines of round 48, not played again:
- `1c`, `2l`: 'too small a key hint: END' at 1366x768. END is the last split's name in the sample timer and finish screen, not a key.
- `2a`, `2c`, `2e`, `2g`: Edit HUD's Timer page, 'over each other: A / Attempts, CTRL / ESC ...'. Those are the letters of the input overlay, which stands bottom left in denis's profile, under the tall Timer page. In the pictures the page covers them. The round's reader also counts text that is covered.

### The tasks

- **T-1253: closed.** Edit HUD, the ticks and the finish screen's keys: seen today. Views without RUN LINES and REPLAY: not played today; read on 25 December with Timing and Online both off (`../pc-2026-12-25d-tester2/round15/result.txt`, 3a). Pages of an element that is off: round 47 of 28 December (`../rounds-tester-2-2026-12-28.md`).
- **T-0757: stays open.** Seen: the values placed on their own at the bottom centre, without a run, so without numbers (`3f`). The plan says round 6 shows the numbers and the live delta's colour, but its step 2 shows them only in the timer's row, never in a value placed on its own. Missing on this build: a run with Live delta, Next split and Last time placed, their small headings over large numbers, the delta green and red, Next split gone where the comparison has no time. All that was last seen on 13 December (`../pr-checks-run42.md`).
- **For T-0773**: Edit HUD's pages for Inputs, Timer, Finish screen and Values were looked at here at 1920x1080, the first three also at 1366x768: straight, nothing cut or crowded.

## The PC afterwards

- v0.24.538's released files (byte-equal) are installed. The updater patcher beside them was last written by a start of my Dev build; the tool renews it at its next start.
- denis's config (117 files) and saves (0 of 48 changed) are as at the start; my spot, runs, logs and my slot 1 of folder 0 are gone. The nested `TheForest\TheForest` was not touched.
- Window size 2560x1664, read through WMI. (Each round ends with a PROBLEM line about 1920x1080: it reads the app's own copy.) Game closed by its own exit, Steam runs and was not restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. The hold of jovial-shaw-50e7e6 was not touched.
- Nothing was sent to speedrun.com or the live site. No crash, no Windows Firewall question. Whole output: `output.txt`; pictures and logs: `C:/ForestCopies/t135`, my copy of the config there is deleted.
