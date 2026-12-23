# Every blueprint, run against replay

2026-12-23 16:10, 0.24.495. 27 kinds, 0 the same in every look, 25 differ, 2 not built.

Run of 03:39.501 s, file 44 KB (20261223_161031_219.501.run.fpk). Reading every building's meshes: 36 buildings, 4107 meshes; find 0.247 ms (worst 0.266), read 0.198 ms (worst 0.229) = 0.048 us a mesh, 100 meshes 0.005 ms; garbage 0 bytes a round (7)

| Blueprint | Seen | Differences |
|---|---|---|
| BoneFence | all still standing: blueprint<br>save loaded again: blueprint | 16 turned (Humerus_Wall_Deco x16); 16 layer (Humerus_Wall_Deco x16) |
| BoneFence | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 16 layer (Humerus_Wall_Deco x16) |
| Coaster | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 44 layer (CoasterStick x36, CoasterCrossSection x6, Log_Main_low x2); 42 material (CoasterStick x36, CoasterCrossSection x6); 35 moved (CoasterStick x35); 4 turned (CoasterCrossSection x3, CoasterStick) |
| Coaster | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after<br>after a jump back: built<br>after a jump back: used<br>after a jump back: after | 8 layer (CoasterCrossSection x6, Log_Main_low x2) |
| Crane | all still standing: blueprint<br>save loaded again: blueprint | 89 too much (default_LOD1 x88, rope_lever1); 32 layer (default_LOD1 x10, rope_lever1 x7, rope x5, ...); 15 moved (Half_Log_02_low x4, Half_Log_01_low x4, default_LOD1 x4, ...); 5 size (rope x5); 2 missing (rope, rope_lever1) |
| Crane | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 108 layer (default_LOD1 x98, Half_Log_01_low x4, Half_Log_02_low x4, ...); 102 material (default_LOD1 x92, Half_Log_01_low x4, Half_Log_02_low x4, ...); 1 missing (rope) |
| Dock | all still standing: blueprint<br>save loaded again: blueprint | 7 missing (Half_Log_01_low x7); 6 layer (Log_Main_low x6); 6 too much (Half_Log_02_low x5, Half_Log_03_low); 4 moved (Log_Main_low x4) |
| Dock | all still standing: built<br>all still standing: after<br>save loaded again: built<br>save loaded again: after | 12 layer (Log_Main_low x6, Half_Log_02_low x5, Half_Log_03_low); 6 material (Half_Log_02_low x5, Half_Log_03_low) |
| Dock | all still standing: used<br>save loaded again: used | 12 layer (Log_Main_low x6, Half_Log_02_low x5, Half_Log_03_low); 6 material (Half_Log_02_low x5, Half_Log_03_low); 1 missing (Ground Sub 3) |
| Foundation | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 11 too much (Log_Main_low x8, Half_Log_02_low x3); 4 layer (Half_Log_01_low x4); 4 missing (Half_Log_01_low x3, default_LOD1) |
| Foundation | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after<br>after a jump back: built<br>after a jump back: used<br>after a jump back: after | 15 layer (Log_Main_low x8, Half_Log_01_low x4, Half_Log_02_low x3); 7 material (Half_Log_01_low x4, Half_Log_02_low x3) |
| Garden | all still standing: blueprint | 5 layer (Half_Log_02_low x4, Cube) |
| Garden | all still standing: built | 2 moved (RedBushCut_03, RedBushCut_02) |
| Garden | save loaded again: blueprint | 5 layer (Half_Log_02_low x4, Cube); 2 missing (default, RedBushHigh); 1 too much (default) |
| Garden | save loaded again: built | 2 moved (RedBushCut_03, RedBushCut_02); 1 missing (default); 1 too much (default) |
| Garden | save loaded again: used<br>save loaded again: after | 1 missing (default); 1 too much (default) |
| GardenEx | all still standing: blueprint<br>save loaded again: blueprint | 2 moved (Half_Log_01_low x2); 2 layer (Half_Log_01_low x2); 2 missing (Half_Log_01_low x2); 2 too much (Half_Log_01_low x2) |
| GardenEx | all still standing: built<br>save loaded again: built | 5 material (Half_Log_01_low x4, Cube); 4 layer (Half_Log_01_low x4) |
| GardenEx | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 5 material (Half_Log_01_low x4, Cube); 4 layer (Half_Log_01_low x4); 1 missing () |
| RockFence | all still standing: blueprint<br>save loaded again: blueprint | 17 missing (StoneWall_4U_r8, StoneWall_4U_r7, StoneWall_4U_r6, ...); 3 too much (StoneWall_9_LOD1, StoneWall_4U, StoneWall_51U) |
| RockFence | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 layer (StoneWall_4U, StoneWall_51U); 1 too much (StoneWall_9_LOD1) |
| RockPathEx | all still standing: blueprint | 8 moved (default x8); 8 material (default x8); 8 layer (default x8); 8 too much (default x8) |
| RockPathEx | all still standing: built<br>all still standing: used<br>all still standing: after<br>all still standing: before | 8 too much (default x8) |
| RockPathEx | save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 8 missing (default x8); 8 too much (default x8) |
| Roof | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 14 layer (ExLog_Roof x14) |
| Roof | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 14 layer (ExLog_Roof x14); 1 missing (char_crow) |
| RoofOLD | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 14 layer (ExLog_Roof x14) |
| RoofOLD | all still standing: used<br>save loaded again: used | 14 layer (ExLog_Roof x14); 3 missing (Dust, FootDust(Clone)001, ) |
| RoofOLD | all still standing: after<br>save loaded again: after | 14 layer (ExLog_Roof x14); 1 missing () |
| Stairs | all still standing: blueprint<br>save loaded again: blueprint | 9 missing (Half_Log_01_low x9); 8 too much (Half_Log_02_low x7, Half_Log_03_low); 2 layer (Log_Main_low x2) |
| Stairs | all still standing: built<br>save loaded again: built | 10 layer (Half_Log_02_low x7, Log_Main_low x2, Half_Log_03_low); 8 material (Half_Log_02_low x7, Half_Log_03_low) |
| Stairs | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 10 layer (Half_Log_02_low x7, Log_Main_low x2, Half_Log_03_low); 8 material (Half_Log_02_low x7, Half_Log_03_low); 1 missing () |
| StickFence | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 10 missing (polySurface1 x10); 10 too much (polySurface1 x10) |
| StickFence | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 11 missing (polySurface1 x10, Stick_03); 10 too much (polySurface1 x10) |
| Swap_AnimalTrap | all still standing: blueprint<br>save loaded again: blueprint | 31 missing (default x31) |
| Swap_AnimalTrap | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 too much (stick, cage); 1 missing (Stick_01) |
| Swap_Floor | all still standing: blueprint<br>save loaded again: blueprint | 7 material (Half_Log_03_low x3, Half_Log_02_low x2, Half_Log_01_low x2); 7 layer (Half_Log_03_low x3, Half_Log_02_low x2, Half_Log_01_low x2); 5 moved (BushEightCut1, BushEightCut4, BushEightCut2, ...) |
| Swap_Floor | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 7 material (Half_Log_03_low x3, Half_Log_02_low x2, Half_Log_01_low x2); 7 layer (Half_Log_03_low x3, Half_Log_02_low x2, Half_Log_01_low x2); 1 missing (Ground Sub) |
| Swap_Platform | all still standing: blueprint<br>save loaded again: blueprint | 25 missing (default_LOD1 x20, Half_Log_02_low x3, Half_Log_03_low x2) |
| Swap_Platform | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 27 layer (Log_Main_low x22, Half_Log_02_low x3, Half_Log_03_low x2) |
| Swap_WeaponHolderDecoration | all still standing: blueprint<br>save loaded again: blueprint | 2 missing (Log_Full_low x2) |
| Swap_WeaponHolderDecoration | all still standing: built<br>save loaded again: built | 2 missing (Ground Sub x2) |
| Swap_WeaponHolderDecoration | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 3 missing (Ground Sub x2, charBird_redBird) |
| UndergroundGardenEx | all still standing: blueprint<br>save loaded again: blueprint | 2 moved (Half_Log_01_low x2); 2 layer (Half_Log_01_low x2); 2 missing (Half_Log_01_low x2); 2 too much (Half_Log_01_low x2) |
| UndergroundGardenEx | all still standing: built<br>save loaded again: built | 5 material (Half_Log_01_low x4, Cube); 4 layer (Half_Log_01_low x4); 1 moved (RedBushCut_01) |
| UndergroundGardenEx | all still standing: used<br>save loaded again: used | 5 material (Half_Log_01_low x4, Cube); 4 layer (Half_Log_01_low x4); 2 missing (RedBushCut_01, ); 1 moved (RedBushCut_02) |
| UndergroundGardenEx | all still standing: after<br>save loaded again: after | 5 material (Half_Log_01_low x4, Cube); 4 layer (Half_Log_01_low x4); 1 missing () |
| WallDefensive | all still standing: blueprint<br>save loaded again: blueprint | 6 moved (LogMid_Spike x6); 6 layer (LogMid_Spike x6); 2 too much (ExLog_WallDefensiveBuilt 3_LOD4 x2) |
| WallDefensive | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 6 layer (LogMid_Spike x6); 2 too much (ExLog_WallDefensiveBuilt 3_LOD4 x2); 1 missing (Ground Sub 2) |
| WallDefensiveGate | all still standing: blueprint<br>save loaded again: blueprint | 6 moved (LogMid_Spike x6); 6 layer (LogMid_Spike x6) |
| WallDefensiveGate | all still standing: built<br>save loaded again: built | 6 layer (LogMid_Spike x6) |
| WallDefensiveGate | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 6 layer (LogMid_Spike x6); 2 missing ( x2) |
| WallEx | all still standing: blueprint<br>save loaded again: blueprint | 5 missing (Log_Main_low x5) |
| WallEx | all still standing: built<br>save loaded again: built | 5 layer (Log_Main_low x5); 3 moved (RedBushCut_01, RedBushCut_02, RedBushCut_03) |
| WallEx | all still standing: used<br>save loaded again: used | 5 layer (Log_Main_low x5); 3 moved (RedBushCut_01, RedBushCut_03, RedBushCut_02); 1 missing (Ground Sub 3) |
| WallEx | all still standing: after<br>save loaded again: after | 5 layer (Log_Main_low x5); 1 missing (Ground Sub 3) |
| WallExH | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 4 moved (Log_Main_low x4); 4 layer (Log_Main_low x4); 1 missing (Log_Main_low); 1 too much (Log_Main_low) |
| WallExH | all still standing: built<br>save loaded again: built<br>after a jump back: built | 5 layer (Log_Main_low x5) |
| WallExH | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 5 layer (Log_Main_low x5); 3 missing ( x2, Ground Sub 2) |
| WallSmall | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 layer (Log_Main_low x2) |
| Zipline | all still standing: blueprint | 22 too much (Log_Main_low x17, rope_lever1 x3, rope x2); 4 moved (Log_Main_low x3, rope_lever1); 4 layer (Log_Main_low x3, rope_lever1); 1 missing (Log_Main_low) |
| Zipline | all still standing: built | 29 too much (default x16, Log_Main_low x10, rope_lever1 x2, ...) |
| Zipline | all still standing: used<br>all still standing: after | 14 too much (Log_Main_low x10, rope_lever1 x2, LogHolder_LOD2, ...); 1 missing (Log_Main_low) |
| Zipline | all still standing: before | 13 too much (Log_Main_low x10, rope_lever1 x2, rope) |
| Zipline | save loaded again: blueprint | 9 too much (Log_Main_low x7, rope, rope_lever1); 4 moved (Log_Main_low x3, rope_lever1); 4 layer (Log_Main_low x3, rope_lever1); 1 missing (Log_Main_low) |
| Zipline | save loaded again: built | 16 too much (default x16); 11 layer (Log_Main_low x10, rope) |
| Zipline | save loaded again: used<br>save loaded again: after | 11 layer (Log_Main_low x10, rope); 1 missing (Log_Main_low); 1 too much (LogHolder_LOD2) |
| ZiplineTree | all still standing: blueprint<br>save loaded again: blueprint | 4 too much (polySurface1 x2, rope, rope_lever1); 1 moved (rope_lever1); 1 layer (rope_lever1); 1 missing (polySurface1) |
| ZiplineTree | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 3 missing (polySurface1 x2, ); 2 too much (polySurface1 x2); 1 layer (rope) |

| Not built or not looked at | Why |
|---|---|
| PlatformBridge | FAIL Ghost_Ex_Bridge(Clone) NullReferenceException Object reference not set to an instance of an object; built |
| WallDefensiveReinforcement | FAIL Ghost_Ex_WallDefensiveChunkReinforcement(Clone) NullReferenceException Object reference not set to an instance of an object; built |

The same: none.

Nothing on it changed when it was used (try by hand): Foundation, Swap_Floor, Swap_Platform, WallDefensive, ZiplineTree.
