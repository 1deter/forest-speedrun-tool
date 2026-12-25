# Test plan rounds, tester-2, 2026-12-25, second session (v0.24.511, code 25611a973, game copy 2)

Reports: tests/e2e/reports/round01-*, round02-*, round05-*, round06-* in this checkout (not in git). Every picture named below was looked at.

## Played without `--alone`
- **Round 1, 1r: all right** (10 read, 4 pictures).
- **Round 6, 3 and 4: all right** (18 read, 11 pictures). The first start stopped before the game answered: the bridge server's own `launch` threw a NullReferenceException about 2 s after the start; not seen again.
- **Round 2, twice.** First play: step 6 stopped, the crafting mat didn't take the bomb. Second play whole, two lines not right (below).
- **Round 5**: 19 right, 4lb 4lf 4lj not, step 4 stopped.

## Script faults
- Round 2, 6a: what the last craft made still lay on the mat, so the next recipe was refused. Fixed (the mat is closed before each craft); played, right.
- Round 2, 7a: the craft's time was taken before the things were laid out, 1.5 s early (42.6 against 44.13). Fixed, not played again.
- Round 2, 7d and 7e: no key lit at the jump and at the swing. The press lasts a frame or two and the picture is taken later; not judged.
- Round 5, step 4: the two cannibals came, then were gone before one hit him.

## Not as expected in the tool
- **Round 2, 3l (twice): a save loaded in an open run.** The log says `Run mode: off (a game was loaded outside the run's spot ...)` and code and timer leave the screen, but the attempt itself stays open (`_attemptOpen` True) until the title screen, where it ends as "back to the title screen (a reset)".
- **Round 5, 4l: three Full loads with lighter and axe stop the world 1.70, 1.77 and 1.63 s after the load, limit 1.6** (T-2520, known). Axe alone 1.29, empty hands 1.32.
- **Round 5, 4l: no flame on the lighter after Full loads 1 and 2**, one after the third and with the option off (known, fixed in the next batch).
- The picked run's TOTAL row shows `-` under BEST though its only split's best is known (1rd).
- RUN NOT STARTED and ATTEMPT N STARTED lie over the run's code (seen again).
- The timer's live delta keeps one decimal at every Decimals setting (at 0: `+0.4` beside whole numbers).

## Round 6 `--alone`: all right (6 read, 3 pictures)
Its `PROBLEM git status changed` was this session's own commit during the play.

## Round 1 `--alone`: 48 right, 3 not, 1 not read
- **3kh, 3kq: script fault.** `Back to Best: the category changed.` was never on screen: `Pick a spawn first.` stands in its place and goes first, so the line is rightly kept. A spawn must be picked on ZZ Bravo before COMPARE. The second half of T-2503 is not seen.
- **4sa: script fault.** `PauseMenuOpen` was False before the first click already: F2 was opened from play, not over the pause menu. The menu took all ten clicks.
- 4sc: no axe in the hand in either picture, so no swing is not proved.
- 4d: no death within 6 s of health 0 with the command line open.
- 1ke, 1kn, 1kw, 1k-32: the caret is in both pictures of a size or in neither (the two are a whole blink apart).

## Confirmed in this session
T-2521 T-0999 (round 6); T-0949 T-0600 T-0601 T-0647 T-1045 T-0602 (round 2); T-1359 T-1356 (round 5);
T-2194 T-1394 T-0605 T-0694 T-0696 T-0594 T-0867 T-0740 (round 1; for T-0594, T-0867, T-0740 one part was seen by the session before).

## Looked at, left open
T-0709 (another text size and palette), T-1340 (TIMED on a new spot, the zone editor, an item split firing), T-0749 (the show / hide key's steps, a spot armed), T-1013 (the caret), T-1016, T-2503, T-0779, T-1079 T-1690 T-1603 (step 7 again), T-1271 T-1418 (4l, step 4).

## Next (stopped at the session's size limit)
`play-round.py 2 --alone`, `5 --alone`, `5 --only 4`, then `3` and `4`; round 2 whole once more for step 7.

## State
Game closed, locks free, copy 2 free (`game-copy.py off`), its config as at the start, this session's runs taken out, both saves folders and the main install (v0.24.511) equal to the start by checksum, Steam running.
Saved window size 2560x1664. **Read it through WMI (StdRegProv, HKEY_USERS), not with `reg query`:** inside the app that reads a private copy, which says 1920x1080.
