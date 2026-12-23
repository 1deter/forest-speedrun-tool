# PC tester-2, 2026-12-23: the one recorder for buildings, T-1588 with T-1617, 9b17a2e09 (Dev)

Copy 2, slot 5, 1920x1080, no other game, `alone` lock held. The task file is not touched: evidence is still to be recorded from here.

**Verdict: steps 4 (on land), 12 and 13 PASS. Two faults in pictures (below). Steps 4 (on water), 11 (WATCH time), 14 (whole test), 16 and the racks and garden of 15 are NOT TESTED.**

| Step of T-1588 | Result |
|---|---|
| 4 smoothness, on land | PASS, table below |
| 4 beside a raft and a houseboat that float | NOT TESTED |
| 12 nothing twice | PASS. 23 kinds built, 23 looked at. No kind has "too much". RockPathEx has its own stones. No line ends in `ForestOverlay_ReplayBuildings` in the 115 `now` and the `fresh` lists. RaftOarEx is not among the names given, so not built. Not looked at by eye: sled on a slope, skull and skin on a wall |
| 13 the first reading | PASS. `ready for a run in 30.7 ms` once, while the save loaded. First run after the game's start: worst 0.437 ms of 5226 readings, none over 0.5 (was 4.869). Long frames below. A skull put down before the run (on the ground, not a wall) is in the next run's replay from 0.05 s, after a restart in the middle of the first |
| 7 things that move | Gate opened and shut by the key: PASS, no part off in 12 looks. Door pushed by the runner: PASS, once 0.12 m off in mid swing. Swinging rock trap: PASS. Deadfall: FAULT 2. Sled moved by hand over the bridge: the seat's cloth-like mesh 0.14 to 0.19 m off, not seen by eye; known since b7af714ac. Raft, houseboat, half speed: NOT TESTED |
| 8 a fire | FAULT 1, on a fire stand. A plain fire: NOT TESTED |
| 9, 15 hits and a wall that falls | PASS with real axe hits: gate twice, wall twice, cabin three times (one log 3 degrees turned, the same in the replay). The wall broken by an axe hit (its health set to 1 first): each log flies once, 0.06 to 0.3 m off in flight, then gone. The splinters of the break are not in the replay |
| 10 a jump back | PASS: all looks of steps 7 to 9 again in reverse order, no building part differs from the first pass, birds, ropes that swing and dust left out |
| 11, 14 size | 57 KB for 3:07 with 23 kinds, table in `report-step12.md`. Not comparable with 1287 KB: that was the whole test |
| 15 racks, garden, drying rack | NOT TESTED, script ready (`s15.py`, never run) |
| 16 loose stones | NOT TESTED |

## Step 4: frame times
26 buildings, 8 walks a run, the same walk. Run 1 on off off on (twice), run 2 off on on off (twice; from 10 ms on, `frames_rev.py`).

| | mean frame on | off | difference | long frames |
|---|---|---|---|---|
| run 1 | 3.922 ms | 4.000 ms | -0.078 ms | none of 20 ms or more, on or off |
| run 2 | 3.895 ms | 3.866 ms | +0.028 ms | of 10 ms or more: 4 on, 4 off, longest 11 and 12 ms |

One "off" walk of run 1 had 231 fps (the other 15: 252 to 261), why is not known; without that pair run 1 gives +0.016 ms. The recorder's own count: 0.157 and 0.166 ms a reading, 30 a second, so about 0.02 ms a frame. Worst 0.446 and 0.308 ms. At the walk's end it followed 14 buildings with 893 meshes, not all 1900 (reach 50 m).

## Step 13: the longest frame at each act (from 12 ms on)
| | with | `RecordWorld = false` |
|---|---|---|
| five placed and the cabin | none | none |
| Platform, LogCabin, Cross, Shelter, Table, Bed finished | 26, 44, 27, 35+34, 28, 26 | 27, 42+13, 28, 33+30, 27, 27 |
| cabin hit 1, 2, 3 | 44, 40, 43 | 50, 40, 39 |

The same with and without. Part of each frame is the test tool, which searches the whole world to finish or hit.

## Faults
1. **A fire stand that breaks: two of its pieces get another mesh in the replay** (`fire-stand-broken.jpg`, left run, right replay). It was lit and hit by the test tool in the same moment. A leaf (`default`, 10 vertices, size 0.19, BurningLeaves) is drawn as the whole coarse stand (`FireStandBuilt_ProxyMesh_LOD2`, size 1), a rock (`default`, 209 vertices, Rock04Plain, 0.56) as a stick (`polySurface1`, StickHeld, 1.5). Places are right, root is `ForestOverlay_Part`, so not the new recorder's. It stays at least 4 s and stands large in the view. The earlier test had it as "one too many, for a moment". Cause not looked into.
2. **Deadfall sprung: one of its three thin sticks (`char_stick_geo_temp2`) stays where it stood**, 1.56 m from its place in the run, as long as I looked (6 s) (`deadfall-rock.jpg`, a dark upright stick between the posts). Also in the reports of b7af714ac, not named there.

## Also seen
- Lights of the skull ceiling lamp (always) and the bone chandelier (just built) are missing in the replay, as before.
- RaftEx: 14 sticks about 10 degrees off, in every look, as before.
- In the first looks of one replay there was red at the edges of the screen that the run did not have (`gate-door-wall-cabin.jpg`, first three rows). Perhaps the watcher's own body, hurt by the cabin or logs just before; not looked into.

## Tools here
`s7a.py` (records looks and pictures in a run, compares them with the replay), `lib.py`, `s7.py`, `s8.py`, `s13.py`, `s13off.py` (needs `cfg.py RecordWorld false` and a restart), `s15.py`, `det.py` (differences of building parts only). `g.py <bridge lines>` talks to the copy; the `forest` MCP tools of a session started before `game-copy.py use` point at the main install. A gate turns with `GrabEnter`, then `press Take`. In `s7.py`'s run the looks were up to 0.04 s late, so moving things look 0.1 to 0.4 m off there; `s8.py` has it right.

## End
Game closed, copy 2 off, all locks free. Slot 5 equals the copy made at the start, config unchanged, uploads off, speedrun.com key and site token empty.

## Next session
In this order: step 16, `s15.py` (racks, garden, drying rack; first try whether a bow hangs), a plain fire by eye, the raft and houseboat on water (a place on water near slot 5 has to be found: none within 240 m of its start; `BuildProbe Heights` with a wider reach), then step 14 if there is time.
