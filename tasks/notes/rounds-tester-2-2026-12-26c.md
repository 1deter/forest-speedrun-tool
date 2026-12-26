# Rounds of the test plan, tester-2, 2026-12-26, eighth session

Dev build of 847034e4d (reads v0.24.518), game copy 2, slot 5. Every `look` picture was looked at.

- **30, 1: all right, played twice.** 1k's first read was a script fault, mended: a felled tree leaves no `TreeHealth`, its stump carries `ExplodeTreeStump`; 1 before WATCH, 1 after. T-1210, T-1228 stay open: a fern (1f) and 1m are by hand.
- **31, 1 1t: no FAIL**, the taken thing stays gone after ESC, after WATCH again, after a walk off and back. T-1226 stays open (by hand, 1r, 1s).
  - Seen in passing at 830 m, in first person and FREE CAM: a leafy branch of a sapling stands before the trunk in the replay (15.6 s), not in the run's picture; two small pale things (stones or the like) in the grass at 18.5 s in the run are not in the replay. Perhaps the run's picture came before all was streamed in. Not looked into.
- **33, 2c: all right:** the piece reads Cooked 30 s on, as without a RESTART. 2cb by hand.
- **33, 3:** the effigy aged 10.6 s over a replay of 100 s, right. 3c not read, script fault, mended: `enableEffigy.receiveLightFire` does nothing while the script is off (IL), which it is until the player stands in reach, so the effigy never burned; the pictures show no flames either.
