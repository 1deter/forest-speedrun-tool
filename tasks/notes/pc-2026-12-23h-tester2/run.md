# PC tester-2, 2026-12-23: the one recorder for all buildings (T-1588), b7af714ac (Dev)

Copy 2, slot 5, 1920x1080. The task file is not touched: evidence is still to be recorded from here.

**Verdict: PASS for what a replay shows, with four small faults below. The frame times (step 4) are NOT TESTED.**

| Step of T-1588 | Result |
|---|---|
| 1 short try | PASS. 22 of 23 kinds built. No "goes without", no "not in this game" line in any run |
| 2 all of it | PASS but for the kinds below. 125 of 129 kinds built over three runs (never: DryingRack, FloorHole, PlatformBridge, WallDefensiveReinforcement, as before). Differences one can see, old against new over all looks: 77883 to 1814 (84 kinds) and 2170 to 176 (46 kinds). The heap after a hit is gone everywhere |
| 3 cost | average PASS, worst not quite, see below |
| 4 smoothness | **NOT TESTED**, see below |
| 5 left otherwise | the lists are NOT empty, see below |
| 6 from far | PASS: of 84 buildings 79 are drawn from 100 and 65 m, camera there, body elsewhere, save loaded again (`far.json`: meshes at 100 / 65 / 12 m). The other five (EffigyHead, EffigyRain, Fire, FireRockPit, TrapTripWireMolotov) are not drawn from 12 m either: they had burnt down or been broken by then. Pictures: `from-far.jpg`. NOT TESTED: flicker while flying in |
| by eye | Church, Tower, log cabin, rabbit trap blueprint and log sled blueprint match (`church-tower.jpg`, `cabin-rabbittrap-sled.jpg`); so do Cross, FirePlace, HouseBoat, HangGlider, TrapSpikedWall (`others.jpg`). Left = run, right = replay |
| 7 to 11 | NOT TESTED, but for the file: 1287 KB for 11:38 (835 KB for 11:43 before) |

## What the numbers mean
- `oldnew.py` counts both reports the same way: without layer, flames, animals, enemies, bushes and loose things of the world. Raw tables: `report-*.md`; per kind: `old-new-*.txt`.
- **A fault of the test tool:** "turned 180 degrees" (tree houses, shelter, platforms, walkway, car effigy) is no difference. Those logs are mirrored (a negative size); turn and size together give the same shape (`mat.py`: 312 such lines). `differences()` should compare turn times size.
- 1270 or so of the 1814 are the large raft: put down on land it fell through the ground, and the replay is about a metre behind in the fall. Not a case of play.

## Kinds with more than before
1. **HangGlider, a second after it was used: drawn twice.** In the full run it moved about 8 m within a second (why: not found). The run had 77 parts, the replay 67 of the new recorder and 68 of the older table, 0.4 m off. In my second run it stayed put and was right.
2. **LogSled, one run of three: a second sled** 2.5 m beside it, drawn by the older way (`ForestOverlay_ReplayBuildings`).
3. **RockPathEx:** the 8 stones are drawn by the older way with another mesh than the run's, at the same places. Decoration_skull and CeilingSkullLight: the coarse model as well, also by the older way. In the logs 3 of 183 and 4 of 107 buildings are not made by the new one; probably these.
4. **SkullLight, Fire, FireStand, FireRockPit while they fall apart:** pieces a little off or one too many, for a moment.
Zipline and ZiplineTree blueprints: about as wrong as before, older way too.

## Cost ("The recorder in the run")
| Run | average | worst | over 0.5 ms |
|---|---|---|---|
| short, 918 meshes | 0.075 ms | 4.869 ms | 4 of 5238 |
| full, 4213 meshes | 0.080 ms | 0.722 ms | 7 of 19516 |
| rest, 1167 meshes | 0.121 ms | 0.436 ms | 0 of 11374 |
| mine, 4354 meshes | 0.084 ms | 0.725 ms | 10 of 20669 |

Rough: tester-1's game ran beside some of it. The one reading of 4.9 ms was in the first run after the game's start; not looked into.

## Step 4, why not
`perf.py` (a base of 26 kinds, the same walk with the recorder on and off by turns) hung the copy twice while it was still putting up the base, before any run: the building placer got NaN positions, first a houseboat, then a tree house. It places kinds faster than `all-blueprints.py`. No run was going, so the recorder was not at work. By then tester-1's game was up again, so I left it. To do it: no other game, and the pace of `Test.one`.

## The replay left it otherwise
Animals, an enemy, a fire bomb's fire and smoke, a level by distance (Target), the raft still falling. Three to know: TrapRope's noose hung up to 2 m elsewhere (it swings), a plant in the garden was a little larger, and of EffigyRain 20 loose bones and rocks were gone afterwards (whether the game cleared them or the replay did: not found out).

## Also seen
A sapling that still stood beside the log sled's blueprint in the run is already gone in the replay at that moment.

## End
Both hung copies stopped by their process id. Lock free, copy 2 off. Slot 5 equals the copy made at the start, config values unchanged, uploads off, speedrun.com key and token empty. Kept: my run `runs\e2e-blueprints-185818` in the copy (its spot file is removed).
