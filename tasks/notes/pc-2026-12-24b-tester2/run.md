# PC tester-2, 2026-12-24 from 02:48 UTC: the IL read; v0.24.502's gates NOT started

Stopped by the context cap (250k): the IL listings were read uncut. **No game was started, nothing was deployed, nothing on the PC changed**
but a built ILScan in `C:\ForestCopies\ilscan`.

- **Done:** T-2010's read 1, points 1 to 4: `tasks/notes/T-2010-read1.md`. New: I-1190 (rain collectors in a replay, from the IL and our code, not seen live).
  Next free ids: T-2130, I-1191.
- **NOT TESTED:** everything in the game: T-2092.md items 2, 4, 5 and 6, and T-1551's rest (3, 6, 7, 9).

## For the next session, in this order

1. `python scripts/loop.py lock status`: all locks were free at the end of this session and no TheForest.exe ran when I looked. Tester-1 may
   still start its smoke, so ask before `game launch`.
2. Checkout at d164887a2 (this branch is that commit plus notes). Its Dev build passes here (0 errors), not deployed. Copy 2 holds the build of 93f7075f4.
   `python scripts/game-copy.py use C:\ForestCopies\2 --slot 5`, then `scripts/deploy.ps1` with no `-GameRoot`: this checkout is not aimed at the copy yet.
3. Stored window size, read with `reg query`: 2560 x 1664, not fullscreen. That is what to put back.
4. Before the first start: a backup of saves folder 0, copy 2's config and the registry key (`regcmp.py` compares against `reg-start.txt`). Not made here.
5. Tools: `C:\ForestCopies\t53\tools`, copy them to a folder of your own. `g.py` line 2 names another checkout (competent-chaplygin-3d1c62, still there):
   point it at yours. `regcmp.py`, `zones.py`, `seam.py` and `r2b.py`'s users have `t53` or `t50` paths inside.
   - Item 2 (T-1588.md 28, 31, 33, 34): `s18.py a`, with the fires lit before `R.begin()`; `b25.py`, `dbl.py` and `s7.py`'s fire part are named in the notes; I did not look for the first two.
   - Items 4 and 6: `op.py`, `sg.py` (options pages, icons), `seam.py` and `leave.py` (the ways out of a replay, plant zones by `Zq1 Snap`).
   - T-1551's rest: the hints in `pc-2026-12-24a-tester2/run.md` on claude/project-thread-fyljpr.
6. Cheap to add to a rainy replay, for I-1190: read `WaterSource._amount` of an own water collector beside the watcher before WATCH and after ESC.

`ILScan body` fills a context fast: `bash /c/ForestCopies/ilscan/c.sh <Type::Method>` prints calls, fields and branches only; send it to a file and grep that.
