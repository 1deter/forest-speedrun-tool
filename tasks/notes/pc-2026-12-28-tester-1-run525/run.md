# v0.24.525 tagged and played, the live site compared, COMPARE with real videos again. "tester-1", 2026-12-28 from 01:12 UTC

| Step | State |
|---|---|
| 1. Tag v0.24.525 | **PASS** |
| 2. The live site's public categories against the copy from before | **PASS**, equal |
| 3. T-1353, COMPARE with two real videos | **PASS** in a tab that was hidden and is shown again; the app's own hidden pane is still wrong |
| 4. Smoke T-2143 | **PASS** |

## 1. The tag

At be07f376c (its build, site and bot runs green). Run 52200732684 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

## 2. The live site, signed out, viewing only: PASS

`/api/categories.txt`: the same text, the same ETag (aa5dda6f457614370cb4077877123cf0). `/api/categories`: the same. The copy is the one in `pc-2026-12-27-tester-1-run523/live-site/`
(run524 has the comparison only, no files). So rules, start, players, record and dates are as before, no new public category. No differences. The pages themselves were not looked at again.

## 3. T-1353 on the live site, videos `poWDZB7FphM` (A) and `RUeF_tmoKoQ` (B)

The live `compare.js` is the one of be07f376c.

**LibreWolf headless**, throwaway profile, signed out, the picture's own time read in the player (`tools/hid.py`, and run524's `real.py`):

| Pause | Picture against the number |
|---|---|
| **paused while the tab is hidden, then shown, 4 times** (was wrong 7 of 8) | **same frame 8 of 8, half a second after showing it**; the same after 2 s |
| the same once more after 9 s hidden | 2 of 2 |
| page shown, 4 pauses | 8 of 8 |
| played 9 s hidden, shown, then paused, 2 times | 4 of 4 |

By eye too: `compare-hidden-librewolf.jpg`, first and last pause, left half a second after showing the tab, right after a step on and back. A keeps its picture; B's timer moves with its number (1223: 2.39, 1224: 2.41).
While the tab is still hidden the page's number can lag by 15 to 54 frames; it is right once shown.

**The app's built-in browser (Chromium), its pane hidden all the time, the page itself says "visible":** the fix has nothing to react to there, and it is still wrong.
B: time of the number minus the timer in the picture, 17.98 s after every step. A: the picture before and after a step on and back to the same number.

| Pause, number A / B | A | B |
|---|---|---|
| 2219 / 2216 | another picture | right |
| 2457 / 2454 | another picture | right |
| 2754 / 2754 | another picture | 24 frames older |
| 3122 / 3122 | another picture | 21 frames older |

Every one is right after one step. Not tried: Chromium with its tab hidden and shown the normal way.

## 4. T-2143: PASS

| Step | State |
|---|---|
| `e2e.py --main --smoke --release v0.24.525`, the tag's Dev build, exe start with Steam closed, `alone`, test settings, slot list ANONYMOUS seen before the load | **PASS** 2/2, first try |
| Update from v0.24.524, denis's own settings, started through Steam (title only) | **PASS**: offered at the first look, real Enter, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.525)" |
| Release files, test settings, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 1.174 s |
| WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke525-watch.jpg`) |
| Errors and exceptions in the three logs | **PASS**: 0 (only the known `SteamAPI_Init() failed` warning of a start with Steam closed) |

- The restarted game waited at its launcher window until Play! was pressed, as every start here does.
- What `e2e.py --release` wrote on the released tasks was taken out again. A fresh worktree needs `.forest-root` with `slot=5`, and `bin/cli` of the bridge built (`e2e.ensure_cli()`) before the helper scripts can start the game.

## The PC afterwards

v0.24.525's released files and updater; denis's config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; saved window size 2560x1664, not full screen, V-SYNC off (read through WMI
after the last game closed), BorderlessWindowed as in denis's own config; game closed, Steam runs, my locks free, built-in browser closed. My copy of the config is deleted. Nothing was sent to speedrun.com or the live site.
Helper scripts and logs: `C:\ForestCopies\t94`.
