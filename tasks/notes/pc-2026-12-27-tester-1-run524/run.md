# v0.24.524 tagged and played, the live site compared, COMPARE with real videos. "tester-1", 2026-12-27 from 23:21 UTC

| Step | State |
|---|---|
| 1. Tag v0.24.524 | **PASS** |
| 2. The live site's public categories against the copy from before | **PASS**, equal |
| 3. Smoke T-2141 | **PASS** |
| 4. T-1353, COMPARE with two real videos | **FAIL** when the pause is made while the page is hidden; right in a page that is shown |

## 1. The tag: PASS

At 3501a462b (its build, site and bot runs green). Run 52187561496 green, both DLLs and SHA256SUMS.txt there, sums right, a pre-release; v0.24.441 stays the stable version.

## 2. The live site, signed out, viewing only: PASS

- `/api/categories.txt`: the same text, the same ETag (aa5dda6f457614370cb4077877123cf0). `/api/categories`: byte-equal. So rules, start, players and order are as before; no new public category.
- The RUNS page and both category pages as in the old pictures; of the board, rows 1 to 29 could be compared (the old picture ends there), all equal.
- RULES opened: "Test: new game (e2e)" has Time starts, Time ends, Difficulty Normal; the testing category has Time ends, Difficulty Any. **No line about moves on either.** The old copy has no picture of the opened RULES, so there the text list is the proof.
- Differences: only how dates are written (Dec 2, before 2 Dec): the browser's language, not the site.

## 3. T-2141: PASS

| Step | State |
|---|---|
| `e2e.py --main --smoke --release v0.24.524`, the tag's Dev build, exe start with Steam closed, `alone`, test settings, slot list ANONYMOUS seen before the load | **PASS** 2/2, first try |
| Update from v0.24.523, denis's own settings, started through Steam (title only) | **PASS**: offered at the first look, real Enter, both files staged |
| RESTART TO INSTALL, real Enter | **PASS**: a new game started, both files byte-equal to the release's, updater renewed, "up to date (v0.24.524)" |
| Release files, test settings, exe start with Steam closed, ANONYMOUS, a timed spot with real R and W | **PASS**, 0.299 s (a very short spot: its end zone is close) |
| WATCH (F9) to the end, real ESC | **PASS**, back at the result panel (`smoke524-watch.jpg`) |
| Errors and exceptions in the four logs | **PASS**: 0 |

What `e2e.py --release` wrote on the released tasks was taken out again. The main install needs `.forest-root` with `slot=5`: without it the smoke takes slot 1, which folder 0 does not have.

## 4. T-1353 on the live site, videos `poWDZB7FphM` (A) and `RUeF_tmoKoQ` (B): FAIL in a hidden page

The live `compare.js` has the fix (`rest`). Two browsers, signed out:

**LibreWolf headless**, throwaway profile, the picture's own time read in the player (`tools/real.py`, `tools/hid.py`):

| Pause | Picture against the number |
|---|---|
| page shown, 4 pauses (SPACE and the button) | same frame, 8 of 8 |
| played 9 s in a hidden tab, shown again, then paused, 2 times | same frame, 4 of 4 |
| **paused while the tab is hidden, then shown, 4 times** | **7 to 8 frames newer, 7 of 8**; still so 2 s later |

- A step on and back puts it right. By eye too: `compare-hidden-librewolf.jpg`, two pauses, left after showing the tab, right after a step on and back; A has the same number in both (337, 572), the picture is another.
- The player's own time is right in all of them, so the seek is taken, only the picture stays.

**The app's built-in browser (Chromium), its pane hidden all the time**; the page itself still says "visible". B's picture has a timer; time of the frame number minus timer is 18.00 s after every step (4 of 4, within a frame):

| B's number after a pause | 5816 | 6115 | 6306 | 6546 | 6727 | 7029 | 9065 | 9303 | 9604 | 9857 |
|---|---|---|---|---|---|---|---|---|---|---|
| picture older by, frames | 22 | 0 | 9 | 23 | 24 | 25 | 25 | 23 | 24 | 20 |

- 9 of 10 wrong, the same 5 s later where looked at (9065: 2 s and about 15 s). One step puts it right (9066, 5818).
- Before the fix this was 8 to 12 frames, 3 of 3. So the fix does not reach the case it was made for.
- Guess, not proved: the seek to the middle of the frame the video is already at draws no new picture in a page that is not drawn; a step, to another frame, does.
- **Not tried:** Chromium with the page in view (the app's window could not be shown, nobody at the PC; Edge is installed, not used), and what SET notes in that state.
- In LibreWolf a jump to 100 s got no data within 10 s, as on 23 Dec; those plays are at 0 to 45 s.

## The PC afterwards

v0.24.524's released files and updater; denis's config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; saved window size 2560x1664, not full screen (read through WMI after the last game closed), BorderlessWindowed true; game closed, Steam runs, all locks free, built-in browser closed. My copy of the config is deleted. Nothing was sent to speedrun.com or the live site.
