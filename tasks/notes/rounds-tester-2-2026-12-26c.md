# Rounds of the test plan, tester-2, 2026-12-26, eighth session

Dev build of 847034e4d (reads v0.24.518), game copy 2, slot 5. Every `look` picture was looked at.

- **30, 1: all right, played twice.** 1k's first read was a script fault, mended: a felled tree leaves no `TreeHealth`, its stump carries `ExplodeTreeStump`; 1 before WATCH, 1 after. T-1210, T-1228 stay open: a fern (1f) and 1m are by hand.
- **31, 1 1t: no FAIL**, the taken thing stays gone after ESC, after WATCH again, after a walk off and back. T-1226 stays open (by hand, 1r, 1s).
  - Seen in passing at 830 m, in first person and FREE CAM: a leafy branch of a sapling stands before the trunk in the replay (15.6 s), not in the run's picture; two small pale things (stones or the like) in the grass at 18.5 s in the run are not in the replay. Perhaps the run's picture came before all was streamed in. Not looked into.
- **33, 2c: all right:** the piece reads Cooked 30 s on, as without a RESTART. 2cb by hand.
- **33, 3:** the effigy aged 10.6 s over a replay of 100 s, right. 3c not read, script fault, mended: `enableEffigy.receiveLightFire` does nothing while the script is off (IL), which it is until the player stands in reach, so the effigy never burned; the pictures show no flames either.
- **33, 3 again, all right now:** the effigy is lit and burns in both pictures, its flag and its end stand the same before and after the replay. T-2151 stays open: 600 s by hand.
- **38, 4: right in the pictures** at 1080 and 1440 lines: the count over the blueprint, its keys and icons have the same size and place. No log holder's card was on, in the run either (4c, 4g): T-2254 stays open for that, by hand.
- **35, 6, FAIL, for playing by hand:** the cannibals came this time, but in 12 s of noclip none got nearer than 11.7 m; health lost 0, no blood. T-2251, T-2252 stay open.
- **39, 4r:** 4ra, 4rc, 4rd, 4re right: neither his own water nor its clock moves while a replay is watched, nor by RESTART out of one. The run's own picture shows no rain that can be made out either, so 4rb proves little. 4rf FAIL was a script fault, mended: RESTART waits for the first move with the game's time stopped (timeScale 0 in the log), so nothing could fill.
- **37, 2 not read, script fault, mended:** the fire stood 6 m from its plot, the step looked 5 m round it. The church again does not stand.
- **40, 3r not read, script fault, mended:** after the revive the clock stands at 0 without the wait for the first move, and starts with the next step; the script only stepped when the wait was on. The revive itself: 0.0 m from the spot, in the cave.

## Second plays
- **40, 3r: all right with the mended script:** revived 0.0 m from the spot, the replay in Cave 5 all the time, no `taken from its path`. T-2297 has the evidence; of it only item 6 with a first death inside the run is left, by hand.
- **39, 4r: all right:** the collector fills again in his own rain after RESTART out of the wet replay; streaks of rain against the sky in the run's and the replay's picture at full size. T-2150 confirmed.
- **37, 2, with the fire found:**
  - 2c FAIL: in the replay the fire's unlit stick (`StickHeld`) lies under the burning one, filed.
  - 2d, seen: the fire's glow is there, its flames and smoke are not, though their renderers are (`P_FireMain`, `Smoke` in replay-lit.txt): I-1564 again, here too right after a paused jump. A grey stone at the lower left of the run's picture is not in the replay, filed with 31's two pale things.
  - 2b not read, script fault, mended (the reply's number stands behind a quote mark, so rounds 27, 31, 36 never read theirs by it either). By the game's log: WATCH's longest frame 535 ms with buildings off, 486 ms with them on, another game running beside it: both over 300, the buildings add nothing.
  - T-1588 stays open.
