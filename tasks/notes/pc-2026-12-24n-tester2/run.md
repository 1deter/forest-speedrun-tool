# PC tester-2, 2026-12-24 11:52 to 12:25 UTC: v0.24.505's gates on copy 2, second part; ended at the context cap

54f640de1 (calls itself v0.24.504), Dev build, copy 2, build id 12345678, slot 5, sends off, keys and tokens empty. Files `C:\ForestCopies\t66`, scripts also in `tools/` here.

## Results

| Item | Result |
|---|---|
| T-2010 3, rest (run F, 400 / 800 / 1,200 / 1,600 m) | **PASS**: large trees, bushes, plants as in the run; shadows lie a little differently |
| T-2010 5, rest | **PASS**, one frame excepted (below; the coordinator: does not hold the release) |
| T-2010 7, rest: bar, dumps, rain collector | **PASS** |
| T-2096 7 (official run), 8 (seams) | **not begun** |
| T-2310 names, 4, 5; I-1197 questions; T-2153 3's rest, 8 | **not begun** |

**T-2010 5.** Counts of plants within 80 m of (386, 1062), 1,780 m off. ESC: 114, at 3.6 s 10, at 4.3 s 0, asked again 6.4 s. WATCH again 4.2 s after ESC for 3 s, ESC: 0 at 4.2 s, 8.7 s.
Pause menu 1 s after ESC, open 8 s: 115 all the while; after it 0 at 2.3 s, 5.1 s. A spot that waits for the first move: 126 for 20 s, after the move 0 at 3.0 s, 4.5 s. Quick load 0.7 s after ESC: 0 at 2.5 s after the first move, 5.1 s.
**Start 500 m off** (watcher at 750, spot `zzq` starts at 250): the first picture after ESC has no large trees and bushes near the watcher (2 of 2); one bridge line later all are there. The same with `ReplayFarViews` off (1 round). No real v0.24.504 control.

**T-2010 7.** Bar: the time set in 72 steps over 1 km there, back, there (over the bridge, no real mouse), ESC, asked again, save, load: 0 zones differ after ESC, 4 after the load, the same 4 with the same marks in a control save without a replay (the cages trap of the first handover).
Rain (base at -940, -704; `zzr`, 25.9 s; heavy rain switched on by hand, in the run the collector went 0.04 to 0.22): in the watcher's own rain it stays 0 during the replay and 10 s after ESC, as in the control. Its start was 0, so "goes down" could not show.
Dumps before WATCH and 10 s after ESC against the same time without a replay: nothing added or removed, the same fields changed in both, but one rotation by 0.00000001. The dumps were not made with sap collector and garden this time.

## Problem reports

None at the start of the game (only `SteamAPI_Init() failed`, known since 22 Dec, 3 reports made long ago, now only counted). **One was held at 12:08:16, in the middle of a save load** (the load with the scene, before any replay in that world):
`NullReferenceException at FMOD_AnimationEventHandler.playFMODEvent`, once in 9 loads. New for this copy's ledger. Not shown whether v0.24.504 has it. Kept: `config/ForestOverlay/problems/held/20261224_120816_000_488a980b9fc8f6d7.zip`; the log is `t66\log-session.txt`, line 2724.

## Next, in this order

1. T-2096 7: `T-1690-in-game.md` 2 with the run file alone (move `ForestOverlay.Practice.dll` out of copy 2's plugins, keep it), sent to the local site, watched with the practice file; `T-2310-in-game.md` 1, 3.
   Ready: `t66\site\t\tools\lsite.py <checkout> <port>` (makes the site with a new-game category; not tried here); the site builds in a checkout with `dotnet build site/ForestSite -c Release`. `[Site] Url` of copy 2 must point at it.
   How a run is started: `tests/e2e/06_runmode.py` (`newrun <category>`).
2. T-2096 8, the seams. 3. T-2310's names, 4, 5. 4. `I-1197-questions.md` (b6da5dfc1), T-2153 3's rest and 8.

## Set up again

As in the first handover (`pc-2026-12-24m-tester2/run.md` at 1e10bf1ff), from `t66`: only the checkout's name in `tools\*.py` changes. New helpers: `n5.py hold|quick|off` (spot `zzq`, has a start state and waits for the first move: `axis Vertical 1 .3` is the first move over the bridge, `press` and `hold` are not),
`n7.py <spot> <tag> <frames>` (first frames after ESC), `n12.py rec|rep|ctl` (rain; slot copy `rainbase`). WATCH is refused while a run is going: `go <spot>` first. Dumps land in `LocalLow\SKS\TheForest`: move them out.

## End

Game closed, slot 5 equal to the start, window 2560x1664 in the registry, Steam running, no server started, game-2 free. Tester-1's game was running and was left alone. In copy 2 the spots `zzf`, `zzq`, `zzr` and their runs are new. No new ids used.
