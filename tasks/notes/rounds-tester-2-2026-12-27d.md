# Rounds of the test plan, tester-2, 2026-12-27, twelfth session

Dev build of 258913c74 (v0.24.524's candidate, calls itself v0.24.523), game copy 2, slot 5, no other game running, all `--alone`. From round 48 on `--no-deploy`: the same build, installed once. tester-1 took the PC for the release at 22:29:56; stopped there.

- **45, 3k 4k: right.** 3ke, 3kf: opened by a real click, the search and KEY REMAPS' filter take N and M (I-1281 dropped). **4k: the 100% list was not seen scrolling: all of it fits at 1024x768** with room under it, so one notch leaves it where it is. SETTINGS KEYS scrolls by whole rows.
- **46, 1k: right**, the mended step (freecam and noclip stay off with Views off). Its other steps are not `--alone` ones and were not played.
- **47: right**, T-1000 and T-0837 confirmed. 3p stopped at first, a script fault: a long profile name is cut on its row ("NEW PROFILERIG C..."). Mended, second play all right: NEW, DUPLICATE, DELETE, + Item's CANCEL.
- **48: right.** 1kc FAIL at first, a script fault: SURE? lapses after 3 s, the script clicked it after 4.5 s. Mended (47's DELETE too), second play right.
- **49, 2k: right.** The dragged timer comes back after a restart. At 1920x1080 it keeps its share of the room it can move in (0.713 at both shapes), not the same distance in px: 2kd's words "as far from it" say more than the design does.
- **50: right.** 260 fps in play, 301 with the book open; the held list as in its mock.
- **32: right**, WATCH's longest frame 209, 114, 214, 117, 113, 217, 116, 119 ms. T-2154 confirmed.
- **36, 5m: 5mb right, WATCH beside 20 buildings 212 ms** (scripts 191, not timed 68), one play. **5ma FAIL, one play: the recorder costs 0.21 ms a frame** (4.11 without a run, 4.32 with), wanted about 0.1; T-2140.md names 0.23 as known. The second play was refused, the PC was tester-1's by then.

49 ended with `PROBLEM git status changed during the suite`: my own commit while it played, nothing of the game's.

The saved window size reads 2560x1664, windowed (registry), as in the last notes. No round said it could not be kept. Steam was shut down at 22:30:31, after tester-1 took the PC; left closed, tester-1's game was running.

## What is left
1. `36 --alone --only 5m`, the second play.
2. `22 --alone`, last, the registry copy first (not made yet).
3. The 100% list scrolling: a smaller window than 1024x768, or a list that is longer.
4. I-1610, and by hand, as in the last notes.
