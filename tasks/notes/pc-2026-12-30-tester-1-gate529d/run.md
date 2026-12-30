# The last four items of v0.24.529's gate. "tester-1", 2026-12-30, from 07:42 UTC

Dev build of 531bb2809 (calls itself v0.24.528), main install, Steam closed, test settings in first, ANONYMOUS seen by real clicks before the first load, slot 1 of saves folder 0 (a copy of its slot 5).

| Step | Result | What was seen |
|---|---|---|
| T-2256 8 | PASS on the new build | The kept v0.24.528 run (76 s): 25 moments of book and pages, no exception. Not watched beside the old build; its book shows several tabs raised all the time |
| T-2256 7 | PASS | A real Esc ends the replay (no own menu during one); then own Esc menu, 4 pages, COLOR GRADING's list, a dragged slider, own book and a tab |
| T-2256 2, tabs at 1x | PASS | `tabs-live-and-replay.jpg`, 0.1 s apart; my live clock is fitted by 0.4 s |
| T-2325 1 | PASS | 10 starts filmed (`body` 5, `bag` 5), never the runner from outside; about 20 pictures/s, a gap of about 0.2 s at the load. Body 0.84 to 1.59 m off each time; put right before drawing 0.00 m |
| Costs | means PASS, a worst value over 0.5 ms | below |
| The link's blemish on the old run | there too | v0.24.528's run on the new build: FURNITURE white all over (`link-old-run.jpg`). Not watched on the old build |

## Costs in ms, windows of 4 s from zero

| Part | v0.24.528 mean, worst | 531bb2809 mean | worst per window |
|---|---|---|---|
| Recorder, standing | 0.022, 0.22 | 0.024; second run 0.036 | 0.28, 0.21; second run 3.32 (one call, first window after the profiler went on, cause not looked at) |
| Recorder, book open | 0.052 to 0.057, 0.50 to 0.64 | 0.054 to 0.062; second run 0.065 to 0.070 | 0.54, 0.76, 0.63, 0.57; 0.93, 0.68, 0.76 |
| Recorder, options | 0.024 to 0.028, 0.34 | 0.025 to 0.031 | 0.18 to 0.29 |
| Replay, camera part | 0.60 to 0.61, 0.83 | 0.31 to 0.53 | 0.44 to 0.95, once 1.01 |
| Replay, drawing, bar hidden | - | 0.02 to 0.08 | 0.08 to 0.43 |
| Replay, drawing, bar held up | 0.22, 0.47 (bar up: my guess) | 0.22 to 0.30 | 0.49 to 0.58 |

Run file 66.8 KB for 121 s (v0.24.528: 38.5 KB for 115 s). Not compared: the log's `Perf` line for `practicerun` (T-2325 5).
