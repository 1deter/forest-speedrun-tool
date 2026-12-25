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
