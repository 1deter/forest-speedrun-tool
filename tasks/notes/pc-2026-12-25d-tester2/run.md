# Test plan rounds, continued: PC, tester-2, 2026-12-25 (fourth session)

Commit 3e1ee9d63 (v0.24.511), Dev build, game copy 2, slot 5. Goes on from `pc-2026-12-25c-tester2/run.md`.

## Played

### 15: played whole, step 5 again after a fix

By eye right: 1b, 1d, 1g, 1i, 1l, 2b, 2e, 3b, 4d, and all of step 5 but 5d. T-0822 and T-0829 confirmed.
- 1c, 5c, 5i, 5o, 5u: the ESC in its box is 10.6 px at 1024x768, the limit is 11. The tool, already seen in round 53.
- 5c, 5d, 5p (and 16's 1c, 1d): **at 1024x768 TIMES shows no split names.** The SPLIT column has no width left, its
  heading lies across BEST and the rows start with the times. A fault of the tool; at 1920x1080 the names are there.
- 5a NOT READ at first: script fault. The step meant to change the first spot's group and changed its id. Mended.
- Not on the page any more: an import (T-0307 stays open, as told).

### 16: steps 1 to 4 played

By eye right: 1b, 1f, 1h, 2b, 3b, 3h, 4b, 4e. T-0843, T-0844, T-0840, T-1345 and T-0915 confirmed.
- 1c, 1g: the same two faults as in 15.
- 1i NOT READ: script fault. The spot with two checkpoints is too short to scroll at 1024x768; a spot with twelve now.
- 1i again: still no scroll, my first fix looked at the left side of EDIT; the checkpoints are on the right one, which
  scrolls by itself. Mended again.

### 18: steps 1 to 9 played

By eye right: 2b, 3a, 3d, 4b, 4c, 4d, 4f, 4h, 7b, 7d, 7f, 8a, 9b, 9d. T-0823 confirmed.
- 1d: no GO in the picture. Script: the word stands at the foot only while the field has the keyboard, and the script sets
  the text without it. Left for the by-hand line 1f.
- 7c, 7e, 9c: ESC at 10.6 px, as in 15.
- 8a, by eye, small: in the PREVIEW the figure stands on the first digit of the label ("0:18.2").
- 5a NOT READ: script fault, the animals there are tortoises and the step did not know the word. Mended.
- 6a: 0 boxes hidden in the cave, no box in the picture either. See below for the second try.
- 5a, 6a again: 5a still not read, the list was cut at 60 names, most of them trees. 6a: the group with the 12 boxes is there
  on the cave's floor (`round18/log-part-6a.txt`), and still 0 are hidden 14 m up. The step now counts on the floor too.
- 16's 1i, third time: right, EDIT scrolled to row 4 and the next spot started at 0.

### 53: all five pages in one go

19 FAIL, each one the same line: ESC at 10.6 px at 768 lines high. Everything else reads right; by eye the pictures too,
but for two small faults of the tool:
- KEYS scrolled to its end (1h, 1-34): "Undo split" stands first in the left column with no band TIMER over it. Seen before.
- GENERAL at 1024x768, scrolled 1 (2f): the band PERFORMANCE is the last line, with none of its rows under it.
No task closed. With the ESC at 11 px (or the limit lowered) T-0808, T-1402, T-0807, T-0960, T-0963 and T-0964 would close.
- 18's 5 and 6, third time: on the cave's floor "Hide black boxes" hides all 12 (6a right). 14 m up the game itself says he
  is outside the caves and takes their props away, the boxes with them, so there is nothing to hide or to see (6b): script
  fault. The step needs a place inside the walls, or freecam, from which a box is seen. T-1072 stays open for the picture.
  5a: with only this step played there was no animal at all; they come some time after the load. The step waits now, not
  played again yet.

Then the lock "alone" went to tester-1 for the smoke test of v0.24.513, my game stayed closed until it was free.

### 25: whole, with last session's mends

By eye all right: 1b, 1d, 1h, 3c, 4d, 4g, 4j, 4cb, 5d. 5h and 5i pass now: hits count again after a paused replay, so that was the script.
Faults of the tool, each now seen in two sessions, the log parts in `round25/`:
- 1i and 3e: suit and rebreather on, two logs up, WATCH of the start **with** a suit and two logs, then out (3e: out by a
  restart with a broken start): suit and rebreather are off, the logs are there. Right with the start that has none (1c, 3b).
  T-1135, T-1141, T-1351, T-1550, T-1357, T-1420.
- 2c: room for 7 more rocks, WATCH, a Go out of it to a spot with no start state: the most and the count are 10, not 12. T-1354.
Waiting only for the by-hand lines: T-1360 (4k), T-1102 and T-1100 (5e).

### 26 `--only 1`, 24 `--only 2c`: script faults, mended

- 26's 1a NOT READ: the mat took no crafted axe. Most likely because the slot has one already (not looked up in the game's
  code). It crafts a bomb now.
- 24: 2ca, 2cb, 2cc right. 2cd NOT READ: from ENTER to the look at the replay took over two seconds, the cave was in by
  then. ENTER and the load go in one batch now.
- Both again after the mends: every line right, and the pictures 1e, 1g, 2cb, 2ce too. The marks stand along the bar at 4.0,
  7.4, 8.5, 17.3 and 18.3 s, so the missing marks of last session were the script's. Waiting only for the by-hand lines:
  T-0973, T-1130, T-0819 (1i), T-1302 (2cg, 2ch).
- 18's 5a a fourth time, alone with 90 s of waiting: no animal came. In the whole round tortoises stood 36 m off. Play it
  inside the whole round (`18`), where the mended word list should find them. T-1066 stays open.

## Next

- Not begun: `16 --alone`, `18 --alone`, `2 --alone`. Then the by-hand lines: 15 4e, 16 2g, 18 1f, 3f, 8b, 24 2cg, 2ch,
  25 4k, 5e, 26 1i.
- `18` whole for 5a. 18's step 6 needs another place in the script (see above). `15 --only 1 5`, `16 --only 1`, `18 --only 7 9`
  and `53` after the ESC cap and the TIMES names at 1024x768 are mended; `25 --only 1 2 3` after the two bag faults.

## State of the PC

Game closed, the copy and all locks free, Steam running, slot 5 unchanged (the rounds' own check), saved resolution in the
registry back to 2560x1664 (the rounds had left 1920x1080). In the test config RecordActors is on and the site token and
the speedrun.com key are empty. No local site left running.
