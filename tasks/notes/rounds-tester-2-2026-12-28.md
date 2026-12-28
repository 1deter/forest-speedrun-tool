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

# Fifteenth session, the same day

Dev build of 6e2e1dcb0 (calls itself v0.24.523), game copy 2, slot 5.

- **`test_rounds_dry`: rounds 11 and 12 still failed here, 22 was right.** The test mended one copy of files.py, but a round loads the file again at each call, so Windows really held the files. Each copy is mended now: 20 tests, all right (24 s; test_every_line and the others side by side).
- **7, `--alone`, whole: 25 pass, 4 FAIL, 2 not read.**
  - **The bombs:** owned 5, then 4 at every throw, but not always by the key. Step 1: by the key, at the third try and at the first. Step 2: by the key, at the first and at the third. **Step 4: both by the game's own call after three keys, so `4a` does not count as passed.** Every run recorded two explosions.
  - `1b`: 55 ms, limit 50. It is the frame of the finish itself, the first finish after the game's start; the steps the log counts are 11 ms of it. The second finish, with the send, was 22 ms (`2d`).
  - `4b`: 111 ms. Not the finish: that frame came about 1,900 frames later, and the log's Perf line has it as a memory collection, with the tracker on. The finish's own frame was 44 ms at the most.
  - `2e`, `2f` not read: no summary was made, because game-copy.py switches performance sending off in a test copy (`SendPerformance`) and the round never switched it on. Step 2 does now. Besides: no frame of the three runs reached 150 ms, the pictures no longer freeze that long at 1920x1080, so `2f`'s "6 or more" may fail for that alone.
  - `3h`, `3bd`: two warnings, the same in both: a dead crow and a dead sparrow had 5 parts in the run, their copies have 17 and 14, so they are shown whole. In the list of ideas.
  - By eye, TIMES and ONLINE alike: both bombs, the bag and fight-3 as in the run. **fight-1 and fight-2 are not quite:** in fight-1 the thing swung at the right edge of the view stands further out in the replay (6 ms lie between the two pictures), in fight-2 the near mutant's body and arms stand a little elsewhere (shots/2026-12-28-r7-fight-2-run-and-replay.jpg). The same kind as I-1614, so now three pairs of twelve in two plays.
  - Right: all else, with `3a` to `3e` (the pin, the cleared times, the run before the close), `5a` (no frame of 7 ms or more in 40 s) and `5b` (31 lines, all the game's own as it quits).
- **The run file of the earlier play is not in the copy:** the round puts the overlay's folder back as it ends, so it went with it, and this play's file too.
- **46, steps 1 1b: right**, 25 pass, the 10 pictures looked at.
- **46, `--alone`: right**, freecam's and noclip's keys do nothing with Views off. T-1250 confirmed.
- Two copies of the test slot, `Slot5.e2e-backup`, made at 01:24:12 while another tester had the PC, lay beside slot 5 in both save folders (`0` and the Steam account's) and stopped two rounds of mine. Both were the same as their slot, file for file, and no test was running: moved away, the slots untouched. What left them is not known.
- **50, `--only 1 3` and `--alone`: right**, 16 pass, the pictures looked at: 243 fps in play, 299 with the book open. T-1004 and T-0910 confirmed. One finding of the held list, I-1616: the space is under each group's band, not over it as in the mock (the note of 27 December, "as in its mock", did not see it). T-0517 stays open for its hand line, the pointer in the bag and the book.
- **7, `--alone --only 1 2`, once more, with the summary on: 11 pass, 2 FAIL.** It decides:
  - `1b`: 45 ms, right this time (46, 55 and 45 in three plays: close under or over the limit of 50).
  - `2e` right: 22 hitches in the log's summary, 22 rows on the site.
  - `2d`: 132 ms, limit 60. The log's Perf line has it as one memory collection of 132 ms, the heap at 422 of 424.5 MB before it; the finish's own frame was 40 ms. The play before had 22 ms. Whether the send brought the collection nearer is not known.
  - `2f`: 0 frames of 150 ms, so its limit (`FREEZE`) is too high for 1920x1080: the longest pictures' frames were 131 to 136 ms and have their rows on the site. The limit is not changed: for whoever has the round next.
  - Step 1: both bombs by the key. **Step 2: both only by the game's own call, so `2a` does not count this time** (it does in the first play).
  - Open as before: T-1234 T-1424 T-1230 T-0953 T-1231 T-1292 T-1232 T-1710.
- This play's run is kept: rounds-tester-2-2026-12-28/e2e-r7-sent.run.fpk. No name, address or token was in it; its runner id is made zeros, nothing else changed.
- **47, `--only t i 1 2` and `--alone`: right**, 43 pass, the pictures looked at. Not read: `ib`, the item list is there already in a second start (T-1404 stays open for it). Confirmed: T-0743 T-1618 T-0805 T-0818 T-0877. I-1617: the foot of Values says DONE.
- **48, `--only t 1 3` and `--alone --only 1k`: right**, 23 pass, pictures looked at. Confirmed: T-0835 T-0841 T-0846. T-1401 stays open: `tb` can't be read in a second start, and in `tc` no key block is drawn at the title at all (I-1618). With names on at size 50 the names are there but too small to read well; at 100 they read.
- **17, `--only 1 1b 1c 2 3` and `--alone`: right**, 29 pass, pictures looked at. Confirmed: T-0878 T-1110. Its hand lines (1bj, 3j) not done: T-0728 T-0833 stay open. T-0827: step 3 found no REPLACE, so by the script's words it can be closed as gone; not done here.

Confirmed in this session, 13: T-1250 T-1004 T-0910 T-0743 T-1618 T-0805 T-0818 T-0877 T-0835 T-0841 T-0846 T-0878 T-1110. Filed: I-1615 to I-1618.

## Next (this session stopped at its size cap)
1. Session 2 from its line 6: `45 --alone --only 2k` with the list's bar and track by the mouse (T-1006), `52 --only 1 1p 5` (T-0471 T-1416), then `22 --alone` last (T-1443).
2. By hand: 50's `3d` (T-0517), 17's `1bj` and `3j` (T-0833 T-0728).
3. `41 --alone --only 1m` on a build with T-2635.
4. Round 7 only after its two limits are looked at: `FREEZE` 150 ms for `2f`, and what a memory collection may cost in `1b`, `2d`, `4b`.
