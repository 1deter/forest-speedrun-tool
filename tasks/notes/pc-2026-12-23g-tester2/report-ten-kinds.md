# Every blueprint, run against replay

2026-12-23 17:36, 0.24.496. 11 kinds, 0 the same in every look, 11 differ, 0 not built.

Run of 01:30.773 s, file 26 KB (20261223_173625_90.773.run.fpk). Reading every building's meshes: 23 buildings, 4951 meshes; find 0.226 ms (worst 0.253), read 0.276 ms (worst 0.296) = 0.056 us a mesh, 100 meshes 0.006 ms; garbage 81 bytes a round (0)

| Blueprint | Seen | Differences |
|---|---|---|
| BonFire | all still standing: blueprint | 47 layer (default x35, Log_Main_low x12); 1 too much (BonFireUnlit_LOD2) |
| BonFire | all still standing: built<br>save loaded again: built | 17 too much (default x16, BonFireUnlit_LOD2); 3 moved (RedBushCut_01, RedBushCut_02, RedBushCut_03) |
| BonFire | all still standing: used<br>save loaded again: used | 4 missing (Log_Main_low, Smoke, Embers, ...); 2 too much (LogHolder_LOD2, BonFireUnlit_LOD2); 1 moved (RedBushCut_02) |
| BonFire | all still standing: after<br>save loaded again: after | 4 missing (Log_Main_low, Smoke, Embers, ...); 2 too much (LogHolder_LOD2, BonFireUnlit_LOD2) |
| BonFire | save loaded again: blueprint | 47 layer (default x35, Log_Main_low x12); 1 missing (RedBushHigh); 1 too much (BonFireUnlit_LOD2) |
| Couch | all still standing: blueprint | 30 layer (default x19, Half_Log_03_low x6, Half_Log_02_low x5); 1 too much (Renders_LOD1) |
| Couch | all still standing: built<br>save loaded again: built | 2 moved (RedBushCut_03, RedBushCut_02); 1 too much (Renders_LOD1) |
| Couch | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (); 1 too much (Renders_LOD1) |
| Couch | save loaded again: blueprint | 30 layer (default x19, Half_Log_03_low x6, Half_Log_02_low x5); 1 missing (RedBushHigh); 1 too much (Renders_LOD1) |
| Cross | all still standing: blueprint<br>save loaded again: blueprint | 108 layer (default x66, Log_Main_low x26, Half_Log_02_low x10, ...); 1 too much (Cross_LOD1) |
| Cross | all still standing: built<br>save loaded again: built | 1 too much (Cross_LOD1) |
| Cross | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (polySurface1, Leaves 3 PS 4x4 Collider Spawn); 1 too much (Cross_LOD1) |
| Dogeffigy | all still standing: blueprint<br>save loaded again: blueprint | 22 layer (Mom_Sticks17 x5, Mom_Sticks27 x4, Mom_Sticks34 x4, ...) |
| EffigyLarge | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 30 layer (default x16, Arm_low x10, Leg_low x4); 1 too much (Renders_LOD3) |
| EffigyLarge | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 too much (Renders_LOD3) |
| EffigyLarge | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 3 missing (FireEmbers, Fire, ); 1 too much (Renders_LOD3) |
| FirePlace | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 71 layer (StoneWall_1U_r1 x11, StoneWall_2U_r4 x8, StoneWall_1U_r2 x6, ...); 1 too much (Fireplace_LOD2) |
| FirePlace | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after<br>after a jump back: built<br>after a jump back: used<br>after a jump back: after | 1 too much (Fireplace_LOD2) |
| LogHolderLarge | all still standing: blueprint<br>save loaded again: blueprint | 26 layer (polySurface1 x26) |
| LogHolderLarge | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Log_Main_low) |
| Raft | all still standing: blueprint | 19 material (Half_Log_02_low x15, polySurface1 x4); 19 layer (Half_Log_02_low x15, polySurface1 x4); 19 too much (Half_Log_02_low x15, polySurface1 x4) |
| Raft | all still standing: built | 19 moved (Half_Log_02_low x15, polySurface1 x4); 19 too much (Half_Log_02_low x15, polySurface1 x4) |
| Raft | all still standing: used<br>all still standing: after<br>all still standing: before | 19 too much (Half_Log_02_low x15, polySurface1 x4) |
| Raft | save loaded again: blueprint | 19 material (Half_Log_02_low x15, polySurface1 x4); 19 layer (Half_Log_02_low x15, polySurface1 x4) |
| Raft | save loaded again: built | 18 moved (Half_Log_02_low x15, polySurface1 x3); 1 missing (polySurface1); 1 too much (polySurface1) |
| RaftEx | all still standing: blueprint | 147 material (Half_Log_02_low x115, default x32); 147 layer (Half_Log_02_low x115, default x32); 87 too much (Half_Log_02_low x61, default x14, polySurface1 x10, ...); 2 missing (Quad, char_tortoise_GEO) |
| RaftEx | all still standing: built | 157 moved (Half_Log_02_low x115, default x32, polySurface1 x8, ...); 157 too much (Half_Log_02_low x115, default x32, polySurface1 x8, ...); 4 missing (Quad x2, char_tortoise_GEO x2) |
| RaftEx | all still standing: used<br>all still standing: after | 77 too much (Half_Log_02_low x61, default x14, polySurface1 x2); 5 missing (Quad x2, char_tortoise_GEO x2, ) |
| RaftEx | all still standing: before | 77 too much (Half_Log_02_low x61, default x14, polySurface1 x2) |
| RaftEx | save loaded again: blueprint | 147 material (Half_Log_02_low x115, default x32); 147 layer (Half_Log_02_low x115, default x32); 10 too much (polySurface1 x8, HalfLog:HalfLog x2); 2 missing (Quad, char_tortoise_GEO) |
| RaftEx | save loaded again: built | 82 missing (Half_Log_02_low x54, default x16, polySurface1 x6, ...); 79 moved (Half_Log_02_low x61, default x16, polySurface1 x2); 78 too much (Half_Log_02_low x54, default x16, polySurface1 x6, ...) |
| RaftEx | save loaded again: used<br>save loaded again: after | 5 missing (Quad x2, char_tortoise_GEO x2, ) |
| RaftOarEx | all still standing: blueprint<br>save loaded again: blueprint | 5 too much (polySurface1 x4, HalfLog:HalfLog) |
| WeaponRack | all still standing: blueprint<br>save loaded again: blueprint | 10 layer (default x10); 1 too much (WeaponRack_LOD2) |
| WeaponRack | all still standing: built<br>all still standing: used<br>save loaded again: built<br>save loaded again: used | 1 missing (charBird_birdLow); 1 too much (WeaponRack_LOD2) |
| WeaponRack | all still standing: after<br>save loaded again: after | 1 too much (WeaponRack_LOD2) |

The same: none.

Nothing on it changed when it was used (try by hand): Dogeffigy, FirePlace, RaftOarEx.
