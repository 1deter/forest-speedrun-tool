# The gate of v0.24.529, session 1, steps 2 and 3. "tester-1", 2026-12-30, from 06:08 UTC

Dev build of 0ba55c948 (it calls itself v0.24.528), main install, `alone` held, Steam closed, test settings in first, ANONYMOUS seen by real clicks before the first load.

## Round 7 `1 2 2b 3`: 28 pass, 2 FAIL (2d, 2f), 3 looks right

- 2f [False, False]: the site never asked for the start state (round 7's spot has none in its route); the coordinator: T-2159 is taken out of v0.24.529.
- 2d 130 ms: garbage collections (`GC frames 130 ms avg, 130 max`), two in the 30 s; not a gate. The frames of 33 and 36 ms are not the send's: 34 and 36 ms come in the pause too, our tick 6 ms at the most.
- Finish frames 22.4 ms (step 1), 28.8 ms (step 2). The send's longest step 7.1 ms.
- By eye: each run and replay picture of 3f shows the same trees, enemies and bag; 2bd and 3l stand in the world with the axe.

## T-2648, steps 1 to 4 (round 99, `gate slot kept`): 12 pass, 2 FAIL of the round's own

- RESTART 1 to 10 and WATCH 1 to 6, during and after: 2 points each, both gates. Cut lines 0.1 ms each. Sizes 420,636 to 421,342 bytes, spread 0.17 %. No `Savestate growth:`.
- The swollen state, 10,240,736 bytes: `Point lists: 2 list(s) cut after the load in place, 524284 extra entries gone (WallChunkArchitect 262144 -> 2, WallDefensiveGateArchitect 262144 -> 2), 2.9 ms.`; a new capture 416,129 bytes.
- After a slot and the title screen: 2 points each. The gate's turning read [0, 7] and [0, 8]: the round turned it first to the side it is built on. Turned round in the script, played again below.
