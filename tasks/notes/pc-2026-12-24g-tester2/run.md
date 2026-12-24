# PC tester-2, 2026-12-24 07:03 to 07:26 UTC: v0.24.503, the last gates

947312b0a, Dev build (calls itself v0.24.502), copy 2, build id 12345678 (saves folder 0). Goes on from `../pc-2026-12-24f-tester2/run.md`. Pictures: `C:\ForestCopies\t58`. The version before = own Dev build of 927605e42 (v0.24.502).

## Results

| Step | State |
|---|---|
| T-2193 1 to 5 | **PASS**, run file alone, local site, real mouse. The same clicks in both versions, 34 pictures compared by pixel: only the plane spawn's name differs, left on another entry by the runs before. Not clicked: OPEN ON SPEEDRUN.COM (opens a browser). Own row seen at the bottom edge and in place, not at the top edge |
| T-2192 13 | **PASS**. `do restart run` over the pause menu starts attempt 2; `compare average` in an attempt: COMPARISON NOT CHANGED, a run is on, end it first; no savespot, no watch. Unpaused in an attempt the line does not open: WINDOW NOT OPENED, pause first |
| T-2190 6, last part | **PASS**. Real Esc: rules or an open list first, then category page to category list, menu still open |
| T-1588 37 | **PASS** on times. Log holder (probe `Use`, three logs): 0.02 to 0.06 s after the call began, the call took up to 0.05 s. Sticks (`AddIngrendient_Actual`, three): 0.04 to 0.05 s late, the same in v0.24.502. Cabin wall (`BuildingHealthChunk.Collapse`): 0.01 to 0.02 s |
| T-1588 36, rest | **NOT TESTED**: foundation and dock are drawn point by point (no `Make` / `Place`), and no tool builds on a raft afloat |

## Found: I-1199, white boxes in a replay when a cabin wall is knocked off

A log cabin's wall chunk collapses: the replay shows four plain white boxes (mesh `Cube`, material `Default-Diffuse`, layer 31, up to 16 x 6 x 1 m) flying with the logs (looked at for the first 0.8 s). The run draws none (picture `off_new.jpg`, and no `Cube` in the list of drawn meshes). Seen in three replays out of three; the same in v0.24.502, so not new. Guess, not looked up: they are the chunk's colliders, whose renderers are off, and the recorder takes them as pieces. Set off by calling `Collapse` on the chunk; not tried with an axe.
Repeat: `V=new python g37b.py x`.

## Go on from here (tools in `C:\ForestCopies\t56\tools`, mine copied in `tools/`)

1. T-1588 36: foundation, dock, cabin on a floating raft (needs a way to place them first).
2. T-2151 6 (a save made after a replay), T-2150 5 (60 s of rain on a collector after RESTART) and 7, the cooked count on a fresh load without a replay: `hold.py`.
3. `tasks/notes/T-2094.md` items 10 to 12.

Local board: `proxy.py` (5095, made-up categories and boards) in front of `lsite.py` (5096), config `Url` on 5095. Launching turns SendRuns off again; `tour2.py <prefix> own` turns it on for the own row.

## End

Game closed, all locks free, my local servers stopped. Copy 2: frozen build with the practice file, main config file and `categories.txt` as at my start, uploads off. Saves folder 0 unchanged (compared with `saves-backup-t58-start`). Left over: two aborted attempts' reports in copy 2's `run-reports`; the client asked the local site for a start code and got 401, nothing went further.
Not put back, as before: copy 2's config against `t56\config-start`, and the window size (1920x1080; 2560x1664 at the very end).
