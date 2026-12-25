# Test plan rounds 1 to 5, 8, 9, 10, 14: PC, tester-2, 2026-12-25

Commit 1e1c94333 (v0.24.511), Dev build, game copy 2, slot 5, saves folder 0. Script fixes on
`claude/project-thread-7ytkcg`. Later builds of the same session differ from it only in `tests/` and the task file.

## Played

| Round | Result |
|---|---|
| 2 | all steps right but 3lc |
| 2 `--alone` | 1m and 4 right |
| 1 `--alone` 1k 3k 4s 4d | right |
| 5 `4 4l` | 4h not read, the lighter's flame missing in 2 of 3 loads |
| 5 `--alone` | right |
| 3 | 1, 2a, 2b, 4, 5 right; the rest in the last section |
| 4 | right but 7r |
| 8 | right |
| 9 | right; step 3 only when played alone |
| 10 | 1a, 1b, 1d, 2a, 3, 4a right; 2b, 2c, 2d FAIL; 1c, 1e, 4b not read |
| 14 | right |

## Looks like the tool

- **5, 4l (T-1418):** after Full load 2 and 3 of 3 the lighter is in the hand without a flame (load 1 and the option-off
  load have one). The hands' readings pass; only the picture shows it.
- **2, 3lc (T-0779), twice:** a save loaded inside an open official run turns run mode off and takes code and timer away at
  once, but the attempt stays open until the title screen and is then logged as "back to the title screen (a reset)".
- **3, 4a (T-0543):** RUN NOT STARTED for a save that is not the official one shows two checksums ("24d10b415b9e, the
  category names abababababab"), and its two lines run under the timer card.
- **Notices over the code box:** ATTEMPT n STARTED and RUN ABORTED cover the run's code for some seconds.
- **10, 2b and 2d (T-1388, T-1277), played once, cause open:** no family setup line after the first Full load of step 2 nor
  after the cave door; the later Full loads in the same log each have one. 2c: no path update after the removal in the new
  world. Enemies were off in step 2, and also in step 3, where the lines came.
- **10:** the memory the log gives at each load rises about 125 MB a load, 291 MB at load 1 to 1,941 MB at load 14 (garbage
  included, so not proof of a leak).

## Script faults

Fixed and seen to work: 2 step 6 (crop beside the finish card), 2 step 4 (no spawn picked for F7), 5 step 4l (lighter
press lost), 1 step 4s (axe put away after the load), 4 step 3 (death too soon after the load), 4 step 4p (the spot had
no start state).

Left:

- 3 step 2, after the launch: no tree near him, tried twice. Trees there are the "Mid" models, the nearest 40 m off; the
  step looks for "High", which only a tree close by has. It must go beside one of the "Mid" trees first.
- 3 step 3, after the first hit (a cannibal, right): with the run file alone the game has no console object to clear the
  enemies with. `find` gives an object without the component, `type` gives none (tried, put back).
- 4 step 7r: the rope at 610.6, 70, 416.2 is not taken, also when played alone.
- 9 step 3 after step 2: the climbing axe is not equipped ("returned False"); alone it works.
- 9 pictures 1d and 2b: the sapling is too near to be judged whole, the panels too dark to tell broken from whole.
- 10 step 1c, 1e: no babies near him, so nothing is shown. 10 step 4b needs a save in the endgame.
- 5 step 4h: no hit landed in the 5 waits at 40 health in this try.
- 2 picture 7f: the replay picture does not show the quick slot.

## Owed by hand

1 4dc; 3 2c; 4 6b; 8 2c; 9 2c, 2d, 3e.
