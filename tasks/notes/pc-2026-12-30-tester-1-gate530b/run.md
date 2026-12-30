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
