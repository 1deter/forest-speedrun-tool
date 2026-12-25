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
