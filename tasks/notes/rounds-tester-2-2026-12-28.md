# Rounds of the test plan, tester-2, 2026-12-28, fourteenth session

Dev build of 0a36a9b65 (v0.24.524's code, calls itself v0.24.523), game copy 2, slot 5, the PC alone. Session 1's leftovers of next-tester-sessions.md, then round 7.

- **16, steps 1 2: right**, 10 pass, 5 pictures looked at. **15 `1m`: right. 16 `2m`: right**; both had never run and needed no change.
- **7, `--alone`, 17 minutes: played once, not right as a whole.** 7 pass, 3 FAIL, 5 not read. Nothing in it is surely the overlay's fault:
  - `1a`, `4a` "no enemy came": they came, some seconds after the script counted (the log has 5 near him at 8 s, and their blows through the run). The numbers of both finishes stand in the log all the same: worst frame of step 1 from the finish on 46 ms, memory lines whole.
  - `2a` he stood elsewhere: between step 1 and 2 he could be hurt for 6 s with the enemies still there, and was captured. So nothing was sent, and `3ba` had no run on the site.
  - `3e`, `3f`: `select` alone reads no attempts, so the pin went to another spot's run and no "Loaded" line came. `3d` passed on the wrong spot's number for the same reason: it proves nothing.
  - `5b`: 31 lines are missing at the end of the log's copy, the limit was 20. All 31 are what the game says as it quits, the copy is the log from its first byte.
  - `3a`: the first bomb was not thrown (5 before, 5 after), in step 1 as well; the second was. The enemies were hitting him. Not mended: the script's timing or the game's, not known.
  - Right: 2b (a run of 12 s packed in the pause menu), 3b, 3c, 3h, 3i, 5a (no frame of 7 ms or more in 40 s).
  - `3g`: bag, both bombs, fight-2 and fight-3 alike in run and replay. **fight-1 is not:** the armsy's near arm stands elsewhere at the moment of its blow (I-1614, shots/2026-12-28-r7-fight-1-run-and-replay.jpg).
- **`07_long_run.py` mended, not played since:** who came is counted through the fight; after a long run he is put 400 m away; the spot is armed by RESTART before its attempts are read or pinned; 40 lines at the quit. The dry run of round 7 is right. New in it: WATCH in step 3 now starts from a spot held at its start.
- `test_rounds_dry` fails on this PC for rounds 11, 12 and 22, without the change to round 7 too (round 11: a held file, permission denied).
- One small finding, I-1613: the hint of the grey TIMES covers part of the row Name.

Confirmed, 11: T-0762 T-0896 T-0828 T-0925 T-0936 T-1410 T-0884 T-0898 T-0821, and by the log T-1237 T-1238.

Left open: T-1234 T-1424 T-1230 T-0953 T-1231 T-1232 T-1292 T-1710.

## The window size

It read 1920x1080 windowed at the start (as at 23:26 the session before). Set to 2560x1664 windowed in the game's own Options (RESOLUTION) in copy 2 before round 7; it read 2560x1664 after round 7. What lost it is not known.

## Next
1. `python scripts/play-round.py 7 --alone` once more, whole (17 minutes): the eight open ones.
2. `41 --alone --only 1m` on a build with T-2635, then session 2 of next-tester-sessions.md.
