# The gate of v0.24.529, session 1, steps 2 and 3, and session 2, step 1. "tester-1", 2026-12-30, from 06:08 UTC

Dev build of 0ba55c948 (it calls itself v0.24.528), main install, `alone` held, Steam closed, test settings in first, ANONYMOUS seen by real clicks before the first load.

## Round 7 `1 2 2b 3`: 28 pass, 2 FAIL (2d, 2f), 3 looks right

- 2f [False, False]: the site never asked for the start state (round 7's spot has none in its route); the coordinator: T-2159 is taken out of v0.24.529.
- 2d 130 ms: garbage collections (`GC frames 130 ms avg, 130 max`), two in the 30 s; not a gate. The frames of 33 and 36 ms are not the send's: 34 and 36 ms come in the pause too, our tick 6 ms at the most.
- Finish frames 22.4 ms (step 1), 28.8 ms (step 2). The send's longest step 7.1 ms.
- By eye: each run and replay picture of 3f shows the same trees, enemies and bag; 2bd and 3l stand in the world with the axe.

## T-2648, steps 1 to 4 (round 99, `gate slot kept`): 12 pass, 2 FAIL of the round's own

- RESTART 1 to 10 and WATCH 1 to 6, during and after: 2 points each, both gates. Cut lines 0.1 ms each. Sizes 420,636 to 421,342 bytes, spread 0.17 %. No `Savestate growth:`.
- The swollen state, 10,240,736 bytes: `Point lists: 2 list(s) cut after the load in place, 524284 extra entries gone (WallChunkArchitect 262144 -> 2, WallDefensiveGateArchitect 262144 -> 2), 2.9 ms.`; a new capture 416,129 bytes.
- After a slot and the title screen: 2 points each. The gate's turning read [0, 7] and [0, 8]: the round turned it first to the side it is built on. Turned round in the script and played again: [8, 0] after the RESTARTs and after the slot (`round99-gate-and-kinds.jpg`).

## T-2648, step 5 (round 99, `kinds`): what was read passes; the raft and a hole in the roof NOT READ

- Floor with a hole, roof, foundation, stairs, dock, log wall, coaster: list lengths the same after 3 RESTARTs, 2 WATCHes, a Full load and the slot. The line with them: `Point lists: 10 list(s) cut after the load in place, 32 extra entries gone (WallChunkArchitect 4 -> 2, WallDefensiveGateArchitect 4 -> 2, FloorArchitect 10 -> 5, RoofArchitect 10 -> 5, FoundationArchitect 10 -> 5, FloorArchitect 10 -> 5, ...), 0.2 ms.`
- Looks, compared by `tools/cmp.py` (each building's own parts, detail levels left out): after the RESTARTs and WATCHes all seven the same. After the Full load and the slot the logs lie rolled a little differently, centimetres; by my reading the game's own random turn as it rebuilds, not compared with a build without the plugin. The floor's hole shows only from there on: added over the bridge, the game had not redrawn the floor.
- The round's faults, to mend before it is played again: the raft stands on land and falls through the world (needs water, as round 38's SEA); no hole was made in the roof (`b.of` found no RoofArchitect); its looks lines count neighbours, the raft and detail levels, so they say FAIL.
- The game's own `NullReferenceException at WallDefensiveGateArchitect.InitAdditionTrigger` as the round places the gate, before any load, in both plays; in notes of 23 and 24 December too.

## Session 2, step 1: round 96 (T-2647): 17 pass, 0 FAIL, 4 looks right (`round96.jpg`)

- The fault came up in the two loads: `2 destroyed model(s)`, `1 destroyed model(s)`; no tree without a model, no `still none`.
- Lines, whole: `trees: 2 destroyed model(s) taken out of their pool`, `trees: 2 regrown (not cut at capture)`, `TreeViews: 1 destroyed model(s) taken out of the trees' pool, 0 tree(s) stood with no model, 0 have one now (0.2 ms).`
- By eye the same trees stand in every pair and in the world after the later state.
- `TreeViews: looking for trees with no model failed`: nowhere, in the kept log of step 1, round 7's, round 99's and round 96's logs.

## Left

Session 2, steps 2 (trees by hand), 3 (the first press) and 4 (the raft, the roof's hole). Session 3. No evidence recorded in the task file.

## The PC afterwards

v0.24.528's released files and updater, config byte-equal to the start (117 files), saves equal, my copied slot 1 taken out, `runner.txt` lists the live site's line only. Game closed, Steam runs through explorer.exe, locks free. Nothing was sent to speedrun.com or the live site.

    window size: the author's window size was kept before (2560x1664, not put back yet) and stays so; now it is 2560x1664
    window size: the author's window size is 2560x1664, as it was

Read once more through WMI: 2560, 1664, not full screen.
