# PC tester-2, 2026-12-22 from 09:07 UTC

Game copy 2, Slot 4, bridge and probe only. Follows `pc-2026-12-22y-tester2`.

## PR 119 at 765a07b4
- **Step 3, surface (t16 surf), RESPAWN, WATCH as a TIMES row calls it, god mode on: FAIL, one long frame.** Two runs: 1 of 421 and 1 of 1179 replay frames had live enemies drawn, 3 and 5 of them (c1dbc961: 719 of 1799). It is the frame about 0.2 s after the replay's start, on screen for about 0.04 s in the first run and 0.15 s in the second, while `EnemyKeeper.Restoring` is true. `surf-flash-765a07b4.jpg`: left that frame, right the next one. Both read and drawn after `WaitForEndOfFrame`.
  - Those enemies are the `*_BASE` objects the restore has just made. In that frame they are not under any object in `activeCannibals` / `activeBabies`; a probe that reads only the lists misses them. One frame later they are hidden. So neither the lists nor `RebuiltMembers` seem to have them when `BeforeDraw` runs in that frame (read from the code, not proved).
  - After the replay: same 8 objects, 0.00 m moved between the middle and the end, "8 live enemies switched back on".
