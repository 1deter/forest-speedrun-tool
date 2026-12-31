# Session P: the first finish with T-2205, the ghost after a restart. "tester-2", 2026-12-31, 07:43 to 07:57 UTC

Dev build of f10730d64 (it calls itself v0.24.536), test copy 2, slot 5, `Ghost = true`, nothing else working on the PC (`alone` held). Two fresh starts; each slot list looked at before the load: ANONYMOUS. Reports, uploads, sends off; speedrun.com key and site token empty.

| Step of `T-1234-finish.md`, *Settled* | Result | What was seen |
|---|---|---|
| 1, round 7 `--alone --only 1` | **PASS** 7 of 7 | finish frame 31.3 ms, **ours 23.2** (update 21.6, drawing 1.6), save 6.0; longest frame to 4 s after: 31 (limit 50) |
| 1 again, the first finish of another fresh start (`tools/1-long.py`, the same step by hand) | **PASS** 7 of 7 | frame 30.7 ms, **ours 21.9**, save 6.6; longest 31 |
| 2, the figure's line | there each time; **over 12 ms once** | first start: 9 frames, the longest **11.0 ms** (whole frame 16.2); second start: 9 frames, the longest **19.9 ms** (whole frame 26.8). Later in the second start, a short run: 8 frames, 7.5 ms |
| 3, RESTART and run again | **PASS** | the long run: the ghost in the first picture, clock 1.2 s. A spot whose run carries the axe: axe in the ghost's hand at 0.8 and 2.3 s (`ghost-side.jpg`, upper two) |
| 4, new best, restart from the checkpoint | **PASS** | the restart asked for 0.3 s after a finish of 4.223 (best); the ghost has the axe at 2.0 and 3.6 s of the clock (`ghost-side.jpg`, lower two). No "set up after the finish" line for that finish: the rest was set up at once, as meant |

Before the mend ours was 48.9 and 36.3 with the ghost on, 20.1 with it off.

- **The 19.9 ms part:** one of the nine parts is still a small hitch, 1.5 s after the finish. Which part is not in the log.
- The first view of step 4 in run 2 (`answer-3-checkpoint.txt`) shows nothing useful: enemies left from the long run stood in the way and I stood too near. `tools/5-side.py` is the play that counts, the enemies removed.
- 150 and 210 ms frames after two finishes of the checkpoint spot are the restore I asked for 0.3 s after them, not the finish.
- Files: `output-07-1.txt`, `output-hands.txt`, `answer-*.txt`, `tools/` (pieces for `play-hands.py do`, each begins with `lib.py`).

## The PC (after sessions P and U)

Game closed by the scripts, all locks free, Steam running and never restarted. Saves put back: 0 of 48 files had changed. Window size 2560x1664, as before. Copy 2's settings file is byte-equal to the start; it now holds the plugin files of f10730d64. The rounds' PROBLEM line about 1920x1080 is about the registry copy that programs of the Claude app see (`window-size.py show` read 2560x1664 before and after). No Windows question came.
