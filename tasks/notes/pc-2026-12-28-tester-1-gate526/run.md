# The gate of v0.24.526, commit 6a1a7627c (T-2144.md, session 1), first part. "tester-1", 2026-12-28, 02:04 to 02:22 UTC

Dev build of 6a1a7627c (calls itself v0.24.525), main install, `alone`, slot 5 of saves folder 0, Steam closed, test settings in first, 1920x1080.

**The gate is NOT finished. What was played passed, but T-2640 step 4 by eye, T-2636, the start and loads list and the old run were not played** (session at its context cap).

| Item | State |
|---|---|
| T-2640 1, a new run with an armsy and two cannibals | **PASS**, two runs |
| T-2640 2, the rates, decides | **PASS**, 1.00 in both, `rates.txt` |
| T-2640 4, WATCH by eye at 1x and 0.1x | not done by eye; numbers below, no fault of the rates seen |
| T-2640 5, cost and size | within the old limits; no like-for-like run on v0.24.525 |
| T-2640 3 (I-1614), beside the gate | armsy: not seen again in 17 s; cannibals: **open** |
| T-2636 | **not played** |
| Start and loads, WATCH of an old run | **not played**, but for one start and one load |
| Round 98, Edit HUD hints | not played |

## Rates
`Animator.speed` read through the fight: armsy 1.05, cannibals 1.127 and 1.109 (run 1).
Run 1 (41.5 s): armsy 1.00 in 13 pairs, cannibal 1.00 in 24, all 42 pairs 1.00 (the fault would give 0.89).
Run 2 (54.5 s, `fight-f2.run.gz`, runner line taken out): armsy 1.00 in 19, cannibals 1.00 in 31 and 53, all 103 pairs 1.00 (0.90).
"Only for a drift": 2 of 42 and 1 of 103.

## WATCH against the run
- Three pictures of run 1 beside its replay (`fight-run-and-replay.jpg`): alike. They show one distant cannibal by a cabin, not a strike. The nearest copy stood 0.00 to 0.08 m from the live one.
- Run 2: the armsy's left hand read live (1150 readings, 11.43 to 30.38 s), then every seventh time in the paused replay (`cmp.py`, `cmp2.py`). From 11.43 to 28.3 s never over 0.3 m off.
  From 28.3 s on 2.9 to 5.2 m off: the live hand stays at height 99.94 to the centimetre while the armsy walks, the copy's body is under it. Probably the game does not move an unseen enemy's arms; not proved.
- **Not settled:** a cannibal's right hand, same way: median 0.10 m, a tenth over 0.65, worst 1.83 at 20.87 s, 1.25 at 20.96 and 24.55, 1.23 at 24.11. Only two of the four cannibal copies gave a hand bone, so another cannibal may have been compared. The run is kept for it.
- The hands followed through 7 s pieces at 1x and 0.5 s at 0.1x, a reading each 17 ms / 1.7 ms (`anim5.py`, run 1). Single steps back of the armsy's hand:
  0.56 m at 23.31, 0.68 at 26.84, 0.52 at 30.37: there the run has the upper layer coming in at once (`xk` layer 1, weight 0.99), so probably the game's own. At 0.1x 0.12 m at 17.05 and 0.07 at 17.22: at the body's turn keys (`xy`), playback code this build does not change. v0.24.525 was not played beside it.
- No dead bird warning in this log, and no exception. Warnings: the dead test address, Steam not running, isBatchMode, FirstPersonCharacter not found yet.

## Cost and size
- `SampleActors`, 6 followed: 0.035 ms mean, 0.28 worst, 2523 calls. The limits were 0.05 / 0.3; v0.24.504 had 0.035 to 0.044 with more cannibals (pc-2026-12-24-tester-1de), an older one 0.007 to 0.016.
- Run 1: 433,976 bytes, 31,322 packed, 41.5 s, 4 actors. Run 2: 731,196, 59,438 packed, 54.5 s. Last fight kept: fight-r1.run (pc-2026-12-22-tester-1v) 803,167 for 33.7 s with far more enemies, so only a rough comparison.

## Start
One save load 10.5 s. The first launch stopped at the game's own configuration window (our tool: NullReferenceException, seen before); the second pressed Play, title 14 s.

**My mistake:** the save was loaded before I had looked at the slot list; its picture showed the title screen only. The folder read right after was 0, slot 5, and denis's saves are byte-equal.

## Next
`tools/` (paths say C:/ForestCopies/t96, which has the scripts still, not the config copy): `prep.py` settings, `rr.py`, `perf.py <tag>` for start, loads, W and R, WATCH, ESC, `restore.py go`. Copy config, plugins, patchers and saves to `start/` first.

## The PC afterwards
v0.24.525's files, config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; my copy of the config deleted; game closed, Steam runs, locks free. Nothing sent.
