# Every blueprint, run against replay

2026-12-23 18:11, 0.24.496. 23 kinds, 5 the same in every look, 17 differ, 1 not built.

Run of 03:09.138 s, file 98 KB (20261223_181204_189.138.run.fpk). Reading every building's meshes: 29 buildings, 5364 meshes; find 0.261 ms (worst 0.323), read 0.291 ms (worst 0.385) = 0.054 us a mesh, 100 meshes 0.005 ms; garbage 81 bytes a round (0)

The recorder in the run: 30 buildings, 918 meshes; 5238 readings, 0.075 ms each, worst 4.869 ms, 4 over 0.5 ms; sweep 50 m

| Blueprint | Seen | Differences |
|---|---|---|
| BonFire | all still standing: built<br>save loaded again: built | 2 moved (RedBushCut_02, RedBushCut_03) |
| BonFire | all still standing: used<br>save loaded again: used | 2 missing (Smoke, Embers); 1 moved (RedBushCut_02) |
| BonFire | all still standing: after<br>save loaded again: after | 2 missing (Smoke, Embers) |
| BonFire | save loaded again: blueprint | 1 missing (RedBushHigh) |
| Decoration_WallPlantPot | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 3 missing (polySurface1 x2, PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree); 1 too much (PineTree_LOD1_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree) |
| Decoration_WallPlantPot | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 6 missing (polySurface1 x2, Stick_03, Ground Sub, ...); 1 too much (PineTree_LOD1_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree) |
| Decoration_WallWeaponHolder | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 1 missing () |
| Fire | all still standing: used<br>save loaded again: used | 3 missing (WoodbitsModel, ShelterCollapseDust(Clone), Stick_03); 2 layer (default x2); 1 moved (default) |
| Fire | all still standing: after<br>save loaded again: after | 3 missing (WoodbitsModel, ShelterCollapseDust(Clone), Stick_03); 1 layer (default) |
| FirePlace | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Stick_01) |
| FireRockPit | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 4 layer (default x4); 4 missing (default x2, WoodbitsModel, ShelterCollapseDust(Clone)); 2 too much (default x2); 1 turned (default) |
| FireStand | all still standing: used<br>save loaded again: used | 19 layer (default x13, Stick_01 x4, polySurface1_002, ...); 4 moved (default x3, polySurface1); 4 missing (WoodbitsModel, ShelterCollapseDust(Clone), default, ...); 3 size (default x2, Stick_01); 2 too much (FireStandBuilt_ProxyMesh_LOD2, polySurface1_002); 1 turned (default) |
| FireStand | all still standing: after<br>save loaded again: after | 19 layer (default x13, Stick_01 x4, polySurface1_002, ...); 4 size (default x3, Stick_01); 4 missing (WoodbitsModel, ShelterCollapseDust(Clone), default, ...); 2 moved (default, polySurface1); 2 too much (FireStandBuilt_ProxyMesh_LOD2, polySurface1_002) |
| Raft | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| RaftEx | all still standing: blueprint<br>save loaded again: blueprint | 14 turned (default x14) |
| RaftEx | all still standing: built<br>save loaded again: built | 157 too much (Half_Log_02_low x115, default x32, polySurface1 x8, ...); 73 moved (Half_Log_02_low x61, default x12); 9 turned (default x9); 3 missing (Quad, char_tortoise_GEO, char_crow) |
| RaftEx | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 157 too much (Half_Log_02_low x115, default x32, polySurface1 x8, ...); 14 turned (default x14); 3 missing (Quad, char_tortoise_GEO, char_crow) |
| RaftOarEx | all still standing: blueprint<br>save loaded again: blueprint | 5 too much (polySurface1 x4, HalfLog:HalfLog) |
| TrapDeadfall | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 moved (char_stick_geo_temp2) |
| TrapSpikedWall | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| Wall | all still standing: built<br>save loaded again: built | 2 moved (RedBushCut_03, RedBushCut_02) |
| Wall | save loaded again: blueprint | 1 missing (RedBushHigh) |
| WallDefensiveGate | all still standing: blueprint<br>save loaded again: blueprint | 3 missing (ParticleLeaves, , Feather1) |
| WallDefensiveGate | all still standing: built<br>save loaded again: built | 4 missing (Ground Sub, ParticleLeaves, , ...) |
| WallDefensiveGate | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 12 missing ( x5, polySurface1 x2, Bush03_High, ...) |
| WallDoorway | all still standing: after<br>save loaded again: after | 1 missing (Ground Sub 3) |
| WallEx | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 5 missing (Log_Main_low x5) |
| WallEx | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 2 missing ( x2) |
| WallWindow | all still standing: built<br>save loaded again: built | 1 moved (RedBushCut_01) |
| WallWindow | all still standing: used<br>save loaded again: used | 1 moved (RedBushCut_02) |
| WallWindow | save loaded again: blueprint | 1 missing (RedBushHigh) |

| Not built or not looked at | Why |
|---|---|
| WallDefensiveReinforcement | FAIL Ghost_Ex_WallDefensiveChunkReinforcement(Clone) NullReferenceException Object reference not set to an instance of an object; built |

| The replay left it otherwise | |
|---|---|
| ArmorMannequin | 1 missing (charBird_redBird) |

The same: ArmorMannequin, Cross, WallDefensive, WallExH, WallSmall.

Nothing on it changed when it was used (try by hand): ArmorMannequin, Cross, RaftOarEx, WallDefensive, WallDoorway, WallSmall.
