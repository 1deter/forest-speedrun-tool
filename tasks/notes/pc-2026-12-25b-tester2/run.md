# Test plan rounds, continued: PC, tester-2, 2026-12-25 (second session)

Commit 0a9e9ca50 (v0.24.511), Dev build, game copy 2, slot 5, saves folder 0 (Steam closed). Goes on from
`pc-2026-12-25a-tester2/run.md` (branch `claude/project-thread-7ytkcg`).

## Played

### 10, `--only 2`: right (2a 1 line, 2b 0, 2c 1 update, 2d 1 line)

The log lines are in `paths-lines.txt`. Enemies were **not** off in it: the script set the game's NoEnemies on at
03:43:25, 3 s before it went to the title screen, and it read off again at 03:44:35, after the slot was loaded and before the
first line of the file. Nothing in the script set it back in between, so the title load most likely did. It stayed off to the
end, so the whole step, both removals and the Full load, ran with enemies on. T-1388 and T-1277 confirmed.
Script: a step that wants no enemies has to set it again after a title load.

### 11: right but 1a

2 to 6 right, by reading and by eye: the pinned run keeps its yellow dot and its recording, PAINT NOT SAVED says why, the
run cut short by closing the window is a grey "unfinished" line.
- 1a not read: 60 frames a second in place of 144; the game put its own cap back at the title screen (script fault). The
  script now sets 144 again every 3 s; played again below.
- 3e stays by hand.

### 12: right but 2c, 6a, 7a

1, 2a, 2b, 2d, 3a to 3c, 4, 5 right. 4c: RUN NOT SAVED gives its reason. 3d: both pictures show the same HUD, no timer in
either, so only the readings say that his own HUD came back.
- 2c FAIL: script fault. Both spots were there; the names of the two runs differed because a saved run is packed a while
  after the finish (`.run` turns into `.run.fpk`). The script compares the names without the ending now.
- 6a not read: script fault. The launch's first capture took so long that the second checkpoint of the first run came while
  it was still at work ("checkpoint 2 state not captured - another savestate action is still running"). The first run is
  walked a second time now.
- 7a needs a save in the endgame, as 10 step 4b. 3e by hand.

### 11 `--only 1`, a second time: not read

60 frames a second again: the title screen sets its cap every frame. The step loads the save first now, where the cap holds.

### 13: right but 2d

1, 1h, 2a, 2b right. 2c: NEW LOOK reads "HUD, timer and keys back to defaults", the title screen's last line is whole.
- 2d not read, so the rest of step 2 was not played: script fault. The notice went away between the two calls that count
  the notices and read the first one. A notice that is gone is left out now.
- 1e by hand.

### 12 `--only 2 6`, again: right

### 9 `--alone`: right (no frame of 20 ms or more in four restarts)

### 13 `--alone`: right (Shift + F7 with Paint off goes to the spot, with it on paints)

### 14 `--alone`: right but 4c

2e: after WATCH and ESC he stands inside at the door, rock on both sides of him, the way out in front. 4a, 4b: one long
frame in each of five entries.
- 4c not read: the window was open with the 100% tab at the title screen and closed once the save was in. Script fault, or
  the tool closes the window on a load by design: not looked into. T-0839 stays open.

T-1383 stays open although the script says it closes: the round shows neither the loop spot with a checkpoint nor SAVE HERE
that fails. T-1386 waits for 1e by hand, T-1422 for a save in the endgame and 3e by hand.

### 11 `--only 1`, a third time: right (0.003 s off after 90 s at 146 frames a second)

3e: round 3 sent an official attempt after it, and no `.tmp` was left. T-1381 confirmed.

### 13 `--only 2`, again: right

NEW LOOK stays 9 s, nothing at the next start. T-0756 and T-0928 confirmed. T-1053 stays open: the round uses neither a
two-key window bind nor a second notice.

### 3 `--only 2 3`: right

T-0244, T-0268, T-0644 and T-2328 wait for 2c, 3j and 3k by hand; T-2329 for an older run.

### 4 `--only 7r`: right

The rope is taken now, 4.25 m climbed after the first move. In the picture one hand holds the rope; the other arm goes out
at the top.

### 5 `--only 4`: right

Also 4h this time: one hit put back in the five waits at 40 health.

### 9 `--only 1 2 3`: 1 and 2 right, 3a not read

By eye: sapling and bush stand again, but fill the picture; the two pictures of the panels can't be told apart by broken or
whole, so only the count (36, 33, 36, 33, 36) says it.
- 3a not read: script fault, as in the last session. After step 2 the climbing axe is not taken in hand ("Equip ... returned
  False", four times), so no climb begins. Alone the step works.

### 10 `--only 1r`: right

9 babies and 17 cannibals after each of five RESTARTs. T-1177 confirmed.

### 2 `--only 2 3 6 7`, in one go: right but picture 7f

By eye right: title line, code box, bottom left, finish screen, build line, keys in the replay, pause menu, crafted axe,
the same bottom-left lines in run and replay.
- 7f: at 30.5 s of the replay no rock is in the hand and nothing shows the quick slot, as in the last session. In the run
  the hand held the rock when it was read (3b). Not settled: the picture's time or the replay.
- 7a passes at 40.577 against 40.2 wanted, inside the script's margin.

## Left for the next tester

- Script faults: 9 step 3 after step 2 (axe not in the hand), 14 step 4c (100% tab closed after the load), 2 picture 7f,
  9 pictures 1d, 1j, 2b (too near, or alike), 12 picture 3d (nothing to tell apart).
- Need a save in the endgame: 12 step 7, 10 step 4b.
- By hand: 1 4dc; 3 2c, 3j, 3k; 4 6b; 8 2c; 9 2c, 2d, 3e; 12 3e; 13 1e.
- Not shown by any round: T-1383's loop spot and SAVE HERE that fails; T-1053's two-key bind and second notice.
