# The gate of v0.24.530, last items. "tester-1", 2026-12-30, from 10:44 UTC

Dev build of f88a84e95 (it calls itself v0.24.529) and, for item 3, of 16862f2c4; main install, no other game open, Steam closed, test settings in first,
slot 1 of saves folder 0 (a copy of its slot 5), ANONYMOUS seen before each load. The game's log does not name the saves folder with Steam closed and
`SaveSlotUtils.GetLocalSlotPath` throws there, so the slot list is what was read. Tools: tools/.

## 1. Timed spot and Quick loads: PASS

- Real W, R, W: 1.183 and 1.184 s. WATCH by its key, real ESC back.
- Quick loads in place 164, 173, 176 ms, `'not found' 0, problems 0`, back at (428, 78.48, -4) exactly each time.

## 2. T-2257, the recorder with the book open (`RunRecorder.SampleActors`, ms; limits 0.1 mean, 0.5 worst)

| window | mean | worst |
|---|---|---|
| open, cursor moving, 9 of about 4 s | 0.051 to 0.061 | 0.408 0.429 0.444 **0.792** 0.405 0.410 0.484 0.409 0.417 |
| page turn, 6 | 0.058 to 0.065 | 0.363 to 0.438 |
| first opening after a load: the first since the game's start | 0.057 | 3.156 |
| the same after a later RESTART | 0.051 | 0.526 |

One of the nine is over 0.5; why is not known. Two of the nine had 232 and 439 calls, the others 1564 to 3112: not looked into.
v0.24.529 had 0.54 to 0.93 worst in its own gate; no numbers of it from today (my try failed on my script).

## 3. T-2801 step 7, RESTART's cost: PASS

Both builds freshly started, trees A and B felled, 8 RESTARTs, medians in ms:

| | after the load | done in | worst frame to 1 s after | stumps under A at the end |
|---|---|---|---|---|
| f88a84e95 | 7.0 | 158.5 (155 to 161) | 130 (129 to 133) | 1 |
| 16862f2c4 | 7.0 | 162.0 (159 to 165) | 134 (131 to 137) | 10 |

The step that takes the second stumps away, in its later frame (`NatureKeeper.DropSecondStumps`, 5 RESTARTs, 25 stumps each): worst 0.15 to 0.19 ms, one window read 0.002.

Not to be compared: a first set on f88a84e95 after the book windows in the same game read 199 done in, 167.5 worst; v0.24.529 rose from 162 to 176.5
in one game too, after a book try that failed with the profiler possibly left on. How much is the profiler's and how much the longer session's was not found out.

## 4. T-2651, the showcase

- `--from trees`, `skip` 6 s into the first run: the part ended 1 s later, the next began by itself. `stop` in the run after it: game closed and ended 12 s later.
- `--from taking`, `stop` in the replay: ended 11 s later. Both printed "to go on from here: --from fight", the part AFTER the one cut short. Mended
  (`scripts/replay-showcase.py`, with its test): now the cut part. The mend was not played, only tested.
- `--only bar filling breaking animals water sleep ghost`, first play, looked at in pictures every 1.5 s:
  - animals: right; the animal, the geese and the lake in run and replay. No bird can be made out in the "Birds" view, in the run neither.
  - water: right; fish, shark, the look under water and the air bar.
  - breaking: right; fire, trap and leaf shelter go in both, the pieces fly, the slow part shows them. Two cannibals stand by.
  - sleep: black, then the morning, in both. A cannibal hits the runner in both.
  - filling: the racks are in the picture now, but cannibals attack and hide much of it.
  - bar: did not come off. The runner sprints into a wall with a door (`Ex_WallChunkBuilt` at (630.4, 93.5, -693.0)), 20 m ahead on the way.
  - ghost: the runner ran against the same wall; no ghost made out in the pictures.
- Two faults of the script, mended in `tests/rounds/showcase.py`: `clear` takes that wall away too; `NoEnemies` was taken back for some seconds after each
  part (log: True -> False), now it stays on through the show. That the cannibals came in those seconds is the likely reason, not proved.

### Seen in a replay, not explained

`racks-run-over-replay.jpg` (top the run, below the replay): at 12.64 s of the replay a cannibal's arm is drawn out into a long white sheet. The run's pictures at
12.28 and 13.78 s don't show it, but there is none from 12.64 s itself, so it may have been in the run too. The run's file is gone with the clean-up. To look at again:
WATCH a run with cannibals close by, frame by frame.

### Played again with both mends (`--only bar filling ghost`): all three came off

No wall on the way, no cannibal in any picture. bar: 1:56, its keys, splits and inputs shown. filling: the shelf, the drying rack and the stick rack in run and replay
alike; which things hang on them can't be told from pictures this small. ghost: runs to its end, but **no ghost and no line on the ground can be made out** in the pictures
at 2.91, 4.41, 5.91 and 7.41 s. Not looked into (the ghost's setting, or the script).

## Left

- ghost: why nothing is seen of it. filling: a close look at the things on the racks. The drawn-out cannibal arm above.
- `--only sky` (rain) and `views` alone; the `--from` hint's mend by a real stop.
- T-2651's list also has round 30 step 2 (things taken by the game's own prompt).

## The PC put back

Settings, plugins and updater equal to the files found (117, 4 and 1 files, none left over), v0.24.529's released files in; my Slot1 removed, the 48 save files as before;
window size 2560x1664; Steam running. The rounds' line "saved window size was 1920x1080" came each time all the same, while `window-size.py show` said 2560x1664.
