# PC test, tester 2 (copy 2), Dev build of d9a90ab28 (reads v0.24.507, to be v0.24.509), 2026-12-24 from 19:10 UTC

Follows `pc-2026-12-24ab-tester2/run.md` (claude/project-thread-twjy0s, 5807c9b3d). Both files in, Slot 5, the slot list says ANONYMOUS, build id 12345678. Sending off.
List: `T-2105.md` at d9a90ab28. Scripts: `C:\ForestCopies\t80\tools`; the new one is in `tools/` here.

## Gate 8: PASS

The save has buildings (29 with health, 2 of them wall pieces). RECORD, a wall of two pieces placed and finished by the probe (not by hand).

- **Game started fresh, the wall at once after the load** (`zz8c.py fresh`): `Replay buildings: ready to read one in 4.0 ms.` stands before `Recording: started` and every `placed` line. Both pieces `placed` and `built`, each with its size by 5 logs.
- **The same some moments after the load** (`x_rec.py`, another fresh start): 3.8 ms, the line before the wall too; played back: no wall at 0.5 s, the finished wall later, as in the world.
- The line came once in each start of the game, not again in the second load of the same start. No `getting ready to read one failed`, no exception.
- **The made-up building:** nothing called `Ghost_Warm` in the world after the fresh load and the wall. After the title and a second load the buildings are the save's own, nothing new; the recording's unsaved wall is gone. Nothing odd in the pictures.
