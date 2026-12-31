# T-1234: what our 36 to 49 ms of the first finish are (read only, 2026-12-31)

`Finish frame:` counts as ours the plugin's whole Update and OnGUI of that frame. `Finish memory:` names only the steps inside
`RunTimerModule.FinishRun`. The gap between them is work of the same frame after FinishRun, which no line names.

| Play | Ours, ms | Named steps, ms |
|---|---|---|
| v0.24.528, main install, first finish | 18.0 | |
| v0.24.529, main install, two finishes | 16.5, 21.1 | |
| v0.24.530, copy 2, tracker on | 39.5 | 13.5 |
| 25ac61eee, copy 2, first finish, two plays | 48.9, 36.3 | 16.6 of the first |
| 25ac61eee, copy 2, second finish of that start | 21.2 | |

**Named, some 13 to 17 ms:** the run's file 5 to 6, its header and performance 2 to 3, the results 3, the rest 1 to 5. T-1231,
T-1234 and T-2650 have made these small; the file has to be written there, or a game closed right after a finish loses the run.

**Not named, some 20 to 30 ms in the first finish.** By the code, in the same frame after FinishRun (`PracticeRunModule.Tick`):
the run just finished becomes the comparison (always so for a spot's first run and for a new best), and everything drawn of a
comparison is made anew at once:

1. `WarmFigure` -> `EnsureArms` -> `SetUpArms`: the ghost's figure is set up for the new run; `ArmsReplica.Prepare` copies every
   thing the run held (this run: bombs, bag, weapons), then clothes, book, upgrades, view. Its comment calls it a hitch. The same
   work was 33 ms of a WATCH's start (`Replay start: ... the arms' copy 33`, pc-2026-12-30-tester-1-gate528).
   Things copied once stay, so a later finish is cheaper: it fits 48.9 / 36.3 against 21.2.
2. `UpdateLines`: the line, its speed colours and its checkpoint marks for three minutes of samples.
3. `UpdateReplay`: markers, their labels, and the models of buildings the run made (none in round 7).

**This is the likely cause, not a proven one:** no line measures 1 to 3 in that frame. Why the main install read 16 to 21 is open
too; `Runs/Ghost` or the look of the ghost may be set otherwise there. Pictures cut on the PC during the first play may have added
to its 58 ms.

**An official run has none of it:** 1 to 3 are the practice file's, and with that loaded no run is official.

**Can it move? Yes, 1 to 3 can wait:** nothing shows the figure before the next run or a WATCH. About a second after the finish,
one of the three a frame, at the latest at the next RESTART (there `WarmFigureForRun` already works before the clock). The first
is one piece of maybe 20 to 30 ms; moved as it is, it is only a hitch elsewhere, inside the 4 s that round 7 measures, though
under its 50 ms. Split into one held thing a frame it would be none.

**The one play that settles it**, no code: copy 2, round 7 `--alone --only 1` in a fresh start with `Ghost = false` under `[Runs]`,
nothing else working on the PC. Ours near 20 = it was the figure. Ours still over 35 = look elsewhere, and do not build this.
