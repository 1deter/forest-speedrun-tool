# T-1234: what our 36 to 49 ms of the first finish are (read only, 2026-12-31)

`Finish frame:` counts as ours the plugin's whole Update and OnGUI of that frame. `Finish memory:` names only the steps inside
`RunTimerModule.FinishRun`. The gap between them is work of the same Update before and, mostly, after FinishRun, which no line names.

| Play | Ours, ms | Named steps, ms |
|---|---|---|
| v0.24.528, main install, first finish | 18.0 | |
| v0.24.529, main install, two finishes | 16.5, 21.1 | |
| f88a84e95 (v0.24.530), main install, step 2's finish | 24.5 | |
| v0.24.530, copy 2, tracker on | 39.5 | 13.5 |
| 25ac61eee, copy 2, first finish, two plays | 48.9, 36.3 | 16.6 of the first |
| 25ac61eee, copy 2, second finish of that start | 21.2 | |

**Named, some 13 to 17 ms:** the run's file 5 to 6, its header and performance 2 to 3, the results 3, the rest 1 to 5. T-1231,
T-1234 and T-2650 have made these small; the file has to be written there, or a game closed right after a finish loses the run.

**Not named, some 20 to 30 ms in the first finish.** By the code, in the same frame after FinishRun (`PracticeRunModule.Tick`):
the run just finished becomes the comparison (for a spot's first run and a new best, unless Compare to says a runner or the average), and everything drawn of a
comparison is made anew at once:

1. `WarmFigure` -> `EnsureArms` -> `SetUpArms`: the ghost's figure is set up for the new run; `ArmsReplica.Prepare` copies every
   thing the run held (this run: bombs, bag, weapons), then clothes, book, upgrades, view. Its comment calls it a hitch. A
   WATCH's start had 33 ms for "the arms' copy" (pc-2026-12-30-tester-1-gate528), but that one also builds the whole copy anew,
   which a finish does not: the set-up alone was never measured.
   Things copied once stay, so a later finish is cheaper: it fits 48.9 / 36.3 against 21.2.
2. `UpdateLines`: the line, its speed colours and its checkpoint marks for three minutes of samples.
3. `UpdateReplay`: markers, their labels, and the models of buildings the run made (none in round 7).

**This is the likely cause, not a proven one:** no line measures 1 to 3 in that frame. The main install read 16 to 24.5 with
the same code, which speaks against the figure alone; `Runs/Ghost` or the look of the ghost may be set otherwise there. Pictures cut on the PC during the first play may have added
to its 58 ms.

**An official run has none of it:** 1 to 3 are the practice file's, and with that loaded no run is official.

**Can it move? 1 can:** nothing shows the figure before the next run or a WATCH. 2 and 3 are drawn between runs, so they would
come visibly later; they stay. The figure could wait about a second after the finish, at the latest until the next RESTART (there `WarmFigureForRun` already works before the clock). It
is one piece of unknown length; moved as it is, it is only a hitch elsewhere, inside the 4 s
that round 7 measures. Split into one held thing a frame it would be none.

**The one play that settles it**, no code: copy 2, round 7 `--alone --only 1` in a fresh start with `Ghost = false` under `[Runs]`,
nothing else working on the PC. Ours near 20 = it was the figure. Ours still over 35 = look elsewhere, and do not build this.

## Settled (2026-12-31)

Tester-2's play with the ghost off: ours 20.1 ms (`pc-2026-12-31-tester-2-ghost/run.md`), against 48.9 and 36.3 with it on. Between
runs the switch turns off only the figure (`FigureWanted`; the lines and markers have their own), so it is the figure's set-up.
**T-2205 moves it:** 1.5 s after the finish, a held thing or a part a frame. The run's time and its file are made before, in
FinishRun, and nothing there changed; a restart or a WATCH before it is done sets the rest up at once, as it was until now.

On the PC (T-2205, about 8 min, copy 2, Dev build, a fresh start, nothing else working on the PC, `Ghost` on as it is):

1. `python scripts/play-round.py 7 --alone --only 1`: pass, "ours" near 20 ms (limit 50), as with the ghost off.
2. In the log after that finish one line `Ghost's figure: set up after the finish, a part a frame: N frame(s), the longest X ms.`
   Note N and X. X over 12 = say so, one part is still a hitch. No line at all = the figure was not set up: look at 3 first.
3. RESTART the spot and run again: the ghost is there from the first metres on (it hides within 4.5 m) with the run's weapon in
   its hand, not empty-handed. One picture.
4. Only if the spot has a checkpoint with a saved state: a run finished as the new best, then the restart from the checkpoint
   within a second. The ghost's hand is not empty there either.
