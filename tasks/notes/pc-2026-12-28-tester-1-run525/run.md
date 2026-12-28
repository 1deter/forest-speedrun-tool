# v0.24.525 tagged and played, the live site compared, COMPARE with real videos again. "tester-1", 2026-12-28 from 01:12 UTC

| Step | State |
|---|---|
| 1. Tag v0.24.525 | TODO1 |
| 2. The live site's public categories against the copy from before | **PASS**, equal |
| 3. T-1353, COMPARE with two real videos | **PASS** in a tab that was hidden and is shown again; the app's own hidden pane is still wrong |
| 4. Smoke T-2143 | TODO4 |

## 1. The tag

At be07f376c (its build, site and bot runs green). TODO1b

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
