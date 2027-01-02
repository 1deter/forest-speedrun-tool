# Every blueprint, run against replay

2027-01-02 09:50, 0.24.557. 22 kinds, 5 the same in every look, 16 differ, 1 not built.

Run of 02:58.603 s, file 94 KB (20270102_095113_178.603.run.fpk). Reading every building's meshes: 29 buildings, 5224 meshes; find 0.240 ms (worst 0.263), read 0.276 ms (worst 0.301) = 0.053 us a mesh, 100 meshes 0.005 ms; garbage 81 bytes a round (3)

The recorder in the run: 29 buildings, 837 meshes; 4925 readings, 0.061 ms each, worst 0.422 ms, 0 over 0.5 ms; sweep 130 met, asked 0.041, names 0.042

| Line | How many | KB as text | KB packed by itself |
|---|---|---|---|
| wk | 2281 | 140 | 19.5 |
| nk | 2187 | 143 | 15.6 |
| ns | 532 | 36 | 6.5 |
| af | 1215 | 42 | 5.8 |
| us | 499 | 24 | 4.1 |
| s | 4933 | 190 | 4.0 |
| bl | 941 | 27 | 3.7 |
| ak | 896 | 59 | 3.5 |
| l | 4932 | 117 | 3.0 |
| xp | 287 | 15 | 2.4 |
| wp | 120 | 15 | 2.1 |
| u | 1240 | 18 | 1.6 |
| i | 1 | 2 | 1.6 |
| nm | 110 | 5 | 1.5 |

| Blueprint | Seen | Differences |
|---|---|---|
| BonFire | all still standing: built<br>save loaded again: built | 2 moved (RedBushCut_02, RedBushCut_03) |
| BonFire | all still standing: used<br>save loaded again: used | 2 moved (RedBushCut_01, RedBushCut_02) |
| BonFire | save loaded again: blueprint | 1 missing (RedBushHigh) |
| Decoration_WallPlantPot | all still standing: used<br>after a jump back: used | 1 missing (); 1 too much () |
| Decoration_WallPlantPot | all still standing: after<br>after a jump back: after | 1 missing () |
| Decoration_WallPlantPot | save loaded again: used | 1 moved (); 1 too much () |
| Decoration_WallPlantPot | save loaded again: after | 1 moved () |
| Fire | all still standing: used<br>save loaded again: used | 2 missing (WoodbitsModel, ShelterCollapseDust); 1 moved (default) |
| Fire | all still standing: after<br>save loaded again: after | 2 missing (WoodbitsModel, ShelterCollapseDust) |
| FirePlace | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 missing (Quad, char_tortoise_GEO) |
| FirePlace | all still standing: used<br>all still standing: after | 2 missing (Quad, char_tortoise_GEO); 1 moved (char_tortoise_GEO) |
| FireRockPit | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (WoodbitsModel, ShelterCollapseDust); 1 turned (default) |
| FireStand | all still standing: used<br>save loaded again: used | 5 moved (default x5); 4 turned (default x2, polySurface1, Stick_01); 2 missing (WoodbitsModel, ShelterCollapseDust) |
| FireStand | all still standing: after<br>save loaded again: after | 2 missing (WoodbitsModel, ShelterCollapseDust); 1 turned (default) |
| Raft | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| RaftEx | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 14 turned (default x14); 1 missing () |
| RaftEx | all still standing: used<br>all still standing: after | 14 turned (default x14); 3 missing ( x3) |
| RaftEx | save loaded again: used<br>save loaded again: after | 14 turned (default x14); 2 missing ( x2); 1 moved () |
| RaftOarEx | all still standing: blueprint<br>save loaded again: blueprint | 5 too much (polySurface1 x4, HalfLog:HalfLog) |
| TrapSpikedWall | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| Wall | all still standing: built<br>save loaded again: built<br>after a jump back: built | 2 moved (RedBushCut_03, RedBushCut_02) |
| Wall | save loaded again: blueprint | 1 missing (RedBushHigh) |
| WallDefensive | all still standing: blueprint<br>save loaded again: blueprint | 3 missing (ParticleLeaves, PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree, ); 1 too much (PineTree_LOD1_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree) |
| WallDefensive | all still standing: built | 3 missing (PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree, ParticleLeaves, ); 1 too much (PineTree_LOD1_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree) |
| WallDefensive | all still standing: used | 2 missing (ParticleLeaves, ) |
| WallDefensive | all still standing: after | 1 missing () |
| WallDefensive | save loaded again: built | 2 missing (PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree, ); 1 too much (PineTree_LOD1_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree) |
| WallDefensive | save loaded again: used | 2 missing (ParticleLeaves, ); 2 too much (, ParticleLeaves) |
| WallDefensive | save loaded again: after | 2 too much (, ParticleLeaves); 1 missing () |
| WallDefensiveGate | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing ( x2) |
| WallDoorway | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 turned (Log_Main_low) |
| WallEx | all still standing: built<br>save loaded again: built | 1 missing (Ground Sub) |
| WallEx | all still standing: used<br>all still standing: after | 2 missing (ParticleLeaves, Ground Sub) |
| WallEx | all still standing: before | 1 too much (ParticleLeaves) |
| WallEx | save loaded again: used<br>save loaded again: after | 3 missing (ParticleLeaves, Ground Sub, ) |
| WallWindow | all still standing: built<br>save loaded again: built | 1 moved (RedBushCut_01) |
| WallWindow | all still standing: used<br>save loaded again: used | 1 moved (RedBushCut_02) |
| WallWindow | save loaded again: blueprint | 1 missing (RedBushHigh) |

| Not built or not looked at | Why |
|---|---|
| WallDefensiveReinforcement | FAIL Ghost_Ex_WallDefensiveChunkReinforcement(Clone) NullReferenceException Object reference not set to an instance of an object; built |

| The replay left it otherwise | |
|---|---|
| BonFire | 16 too much (default x16) |
| Cross | 108 too much (default x66, Log_Main_low x26, Half_Log_02_low x10, ...) |
| Decoration_WallWeaponHolder | 2 too much (polySurface1 x2) |
| Fire | 1 missing (char_tortoise_GEO) |
| FirePlace | 71 too much (StoneWall_1U_r1 x11, StoneWall_2U_r4 x8, StoneWall_1U_r2 x6, ...) |
| Raft | 1 missing (RedBushHigh) |
| RaftEx | 12 too much (Quad x2, char_male_mutant_mesh1 x2, RedBushCut_03, ...); 2 missing (Quad, RedBushHigh) |
| TrapSpikedWall | 1 too much () |
| WallDefensive | 6 too much (LogMid_Spike x6) |
| WallWindow | 1 too much (charBird_birdLow) |

The same: Cross, Decoration_WallWeaponHolder, TrapDeadfall, WallExH, WallSmall.

Nothing on it changed when it was used (try by hand): Cross, RaftOarEx, WallExH, WallSmall.
