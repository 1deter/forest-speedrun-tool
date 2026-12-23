# PC tester-2, 2026-12-23: every blueprint, run against replay (T-1586), and T-1210 step 22

Dev build of 7bd2ec083 plus cf9f6c586 (test tool only), copy 2, slot 5, 1920x1080. Tester-1's game ran beside it all the time, so the costs are rough.

125 of 129 kinds were built, used and compared. Not built: `DryingRack` (the blueprint was put down hundreds of metres away, twice), `FloorHole` (needs a floor under it), `PlatformBridge` and `WallDefensiveReinforcement` (`Build` throws; probably they need something to hang on).

| Files | What |
|---|---|
| `report-full.md`, `-rest`, `-custom`, `-short` | the reports. Full: one run of 11:43, 24 min in all; it had room for 86 kinds. Rest and custom: the others. Short: the first try, before the wall fix (keep it for FireStand and Floor only) |
| `causes-*.txt`, made by `causes.py` | the same grouped by cause. "used" counts two looks (used, after), so halve it |
| `lists.zip` | what was drawn, for `--compare` and `causes.py` |

## Differences by cause, worst first
1. **After one hit, a heap of copies of the building (38 kinds).** Seen by eye: `cross.jpg`, left half of `fireplace-and-church.jpg`. Cross 112 things in the run, 5185 in the replay; FirePlace 72 and 4247. Read live: the hit moves many logs, each is a track of `BuildingHealth` (`%r#n`), and `PartStage.Stand` makes a whole stand-in for each: 516 for this run; of 172 sampled 149 hold one log only, and 151 name no building of the run (`Building` -1). Each copy is turned and put by its own log, so they lie across each other. Likely cause, not proven: the 5 cm test that should gather the other logs fails because the recorded log is already moved and turned, while the prefab's is not. That a real axe blow does the same is likely but not tried: the test calls `LocalizedHit`, damage 1.
2. **Missing on the finished building:** Church, 50 logs, so it floats (right half of `fireplace-and-church.jpg`); Tower, 19 logs; both `Log_Main_low`, both `default_LOD1` as blueprints. Perhaps the stilts laid to the ground, not checked. LogCabin: 8 magazines and 2 pillows.
3. **Moved:** RaftEx and HouseBoat (everything, over 3 m) and Raft: they stood on land and probably slid. HangGlider 0.3 to 0.4 m. Not looked at by eye.
4. **Too much on the finished building:** the coarse far model drawn inside the fine one, on 62 kinds (`*_LOD2` and the like; seldom visible). TreePlatform 16, LogCabin 10 and StickHolder 6 sticks.
5. **Other mesh or colour:** StickFence, RockPathEx and ZiplineTree show a coarser mesh. Crane, Gazeebo, Foundation, Dock, Stairs, Floor and the gardens: logs with another material (`HalfLog` against `Half_Log_03_lowMat`, `MainLog` against `bark`). How much one sees of it was not checked.
6. **Blueprints:** nothing or nearly nothing is drawn for RabbitTrap, Swap_AnimalTrap, Swap_Platform, LogSled and TrapSpikedWall. A wall, crane, coaster or dock blueprint shows the finished logs' layout, up to 1.5 m off. A red (blocked) blueprint is shown in the normal colour (Church, rafts, tree houses, coaster).
7. Flames, smoke and lights of what was lit, and differences of layer alone: known beforehand.

No kind is the same in every look, mostly because of the layer and the far model; nothing in the report separates those from what one sees, `causes.py` does. "World round it" (rocks, bushes, birds) is noise.

## Cost of reading every building's meshes
69 buildings, 9288 meshes: finding them 0.505 ms (worst 0.609), reading 0.464 ms (worst 0.508), 0.05 us a mesh, no garbage. 100 meshes a frame: 0.005 ms (allowed 0.1). Two smaller runs: 0.005 and 0.006 ms. The run file was 835 KB for 11:43.

## T-1210 step 22: yes, both carry the switch
Mannequin and food holder have `LOD_GroupToggle` on their child `LodGroup`, two levels of `VisibleDistance`: mannequin 10 and 70 m, food holder 20 and 70 m. Live, food holder: near = the fine parts; at about 26 and 46 m = the one coarse mesh; at 86 m and more = its coarse mesh off too. IL: `ThreadedRefresh` measures from `PlayerCamLocation.PlayerLoc`, so probably from the player's place and not the replay camera's. NOT DONE: the reads inside a WATCH (`isVisible`, `PlayerLoc` against the camera, switching a renderer on by hand).

## The test tool (cf9f6c586)
Walls and fences were never laid: `WallArchitect.OnPlaced` builds from `_edges`, not from the points. `Aim` now makes the edge as `LockCurrentPoint` does. Also: the run file's size is found, and "nothing stands there" says what the game answered. Still open: a full run has no room for all kinds within 240 m (43 left out); run those with `--only`, or use a larger `--reach`.

## End
Game closed, lock free, copy 2 off. Uploads off, speedrun.com key empty. The plugins of copy 2 are this branch's Dev build. Slot 5 as before. Five kinds of exceptions in the log, among them the zipline's and the bridge's own `OnPlaced`, all from game code during the test's calls.
