# Every blueprint, run against replay

2026-12-23 18:19, 0.24.496. 129 kinds, 23 the same in every look, 61 differ, 45 not built.

Run of 11:37.576 s, file 1287 KB (20261223_182012_697.576.run.fpk). Reading every building's meshes: 72 buildings, 9280 meshes; find 0.631 ms (worst 0.798), read 0.588 ms (worst 0.783) = 0.063 us a mesh, 100 meshes 0.006 ms; garbage 0 bytes a round (5)

The recorder in the run: 86 buildings, 4213 meshes; 19516 readings, 0.080 ms each, worst 0.722 ms, 7 over 0.5 ms; sweep 50 m

| Blueprint | Seen | Differences |
|---|---|---|
| ArmorMannequin | all still standing: built<br>all still standing: used<br>save loaded again: built<br>save loaded again: used | 1 missing () |
| ArmorMannequin | all still standing: after<br>save loaded again: after | 4 missing (, char1_char1_Mouth_Leg_low, char1_char1_Attack_ArmSmall_low, ...) |
| Bed | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (MapleBig_afsTREE_xlprl_xlb01_xmw02_xef02_xcst_xao_Tree); 1 too much (MapleBig_LOD1_afsTREE_xlprl_xlb01_xmw02_xef02_xcst_xao_Tree) |
| Birdhouse | all still standing: used<br>save loaded again: used | 2 missing (char_newGeo, ) |
| Birdhouse | all still standing: after<br>save loaded again: after | 3 missing (char_newGeo, Quad, ) |
| BonFire | all still standing: used<br>save loaded again: used | 45 layer (default x35, Log_Main_low x10); 18 turned (default x18); 12 moved (Log_Main_low x7, default x5); 5 missing (ShelterDustburst, WoodbitsModel, ShelterCollapseDust(Clone), ...); 4 too much (default, BonFireUnlit_LOD2, bonFireCollision, ...) |
| BonFire | all still standing: after<br>save loaded again: after | 42 layer (default x35, Log_Main_low x7); 11 moved (default x6, Log_Main_low x5); 6 turned (default x6); 2 missing (WoodbitsModel, ShelterCollapseDust(Clone)) |
| Cage | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 9 missing (char1_worm_Var1, toyplane_01, char1_char1_Womb_low, ...) |
| Cage | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 2 missing (char2_rabbitOld, ); 1 too much (char2_rabbitOld) |
| CarEffigy | all still standing: blueprint<br>save loaded again: blueprint | 5 turned (Log_Full_low x5) |
| CarEffigy | all still standing: built<br>save loaded again: built | 5 turned (Log_Full_low x5); 1 missing (polySurface1) |
| CarEffigy | all still standing: used<br>save loaded again: used | 8 missing (polySurface1 x4, Stick_03, Stick_01, ...); 5 turned (Log_Full_low x5); 1 too much (PineTreeMoss_LOD1_afsTREE_xlprl_xlb04_xmw03_xef01_xcst_xao_Tree) |
| CarEffigy | all still standing: after<br>save loaded again: after | 9 missing (polySurface1 x4, Stick_03, Stick_01, ...); 5 turned (Log_Full_low x5); 1 too much (PineTreeMoss_LOD1_afsTREE_xlprl_xlb04_xmw03_xef01_xcst_xao_Tree) |
| Church | all still standing: blueprint<br>all still standing: built<br>save loaded again: built | 3 missing (polySurface1 x2, Stick_03); 1 turned (Half_Log_03_low) |
| Church | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 6 missing (polySurface1 x2, default x2, , ...); 1 turned (Half_Log_03_low) |
| Church | save loaded again: blueprint | 4 missing (polySurface1 x2, RedBushHigh, Stick_03); 1 turned (Half_Log_03_low) |
| Couch | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 1 missing (polySurface1) |
| Couch | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (, polySurface1) |
| Crane | all still standing: built<br>all still standing: used<br>save loaded again: built<br>save loaded again: used | 1 missing (rope) |
| Crane | all still standing: after<br>save loaded again: after | 2 missing (rope, Ground Sub) |
| Decoration_BoneChandelier | all still standing: built<br>save loaded again: built | 1 missing (Light) |
| DefensiveSpikes | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Stick_01) |
| Dogeffigy | all still standing: built<br>save loaded again: built | 1 missing (default_LOD1) |
| Dogeffigy | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Stick_02) |
| DryingRackLite | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 1 missing () |
| EffigyHead | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built<br>after a jump back: blueprint<br>after a jump back: built | 1 missing (Snow_Constant Sub) |
| EffigyHead | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 3 missing (FireSmall, Snow_Constant Sub, Snow_Constant); 1 too much (FireSmall(Clone)) |
| EffigyLarge | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (FireEmbers, Fire) |
| EffigyRain | all still standing: built<br>save loaded again: built | 2 missing (Stick_03, Stick_01) |
| EffigyRain | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 4 missing ( x2, FireEmbers, Fire (2)) |
| EffigySmall | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (FireEmbers, Fire (1)) |
| Fire | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 4 missing (default x2, WoodbitsModel, ShelterCollapseDust(Clone)) |
| FireRockPit | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 7 layer (default x7); 3 missing (WoodbitsModel, ShelterCollapseDust(Clone), default); 2 moved (default x2); 1 too much (default) |
| FishTrap | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (Snow_Constant) |
| Garden | all still standing: blueprint<br>save loaded again: blueprint | 1 missing (ParticleLeaves) |
| Garden | all still standing: built<br>save loaded again: built | 2 missing (ParticleLeaves, charBird_redBird) |
| Garden | all still standing: used<br>save loaded again: used | 1 missing (charBird_redBird) |
| Garden | all still standing: after<br>save loaded again: after | 3 missing (Ground Sub, ParticleLeaves, charBird_redBird) |
| GardenEx | all still standing: built<br>save loaded again: built | 1 turned (Half_Log_01_low) |
| GardenEx | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 9 missing (char1_worm_Var1, toyplane_01, char1_char1_Womb_low, ...); 1 turned (Half_Log_01_low) |
| HangGlider | all still standing: blueprint<br>save loaded again: blueprint | 3 missing (Stick_03, Stick_02, ) |
| HangGlider | all still standing: built<br>all still standing: used<br>save loaded again: built<br>save loaded again: used | 4 missing ( x2, Stick_03, Stick_02) |
| HangGlider | all still standing: after<br>save loaded again: after | 77 moved (default x38, rope_lever x33, Humerus_Wall_Deco x6); 58 too much (default x32, rope_lever x25, glider_LOD); 2 missing (Stick_03, Stick_02) |
| HouseBoat | all still standing: blueprint | 9 too much (HouseboatFoamBack, HouseboatSplashesRightRight, HouseboatSplashesRightFront, ...); 1 missing (ParticleLeaves) |
| HouseBoat | all still standing: built | 9 moved (HalfLog:HalfLog, HouseboatSplashesRight, HouseboatFoamHorizontalRight, ...); 2 missing (Ground Sub x2); 1 turned (Dandelion_cut04) |
| HouseBoat | all still standing: used<br>all still standing: after | 2 missing (Ground Sub x2) |
| HouseBoat | all still standing: before | 9 too much (HouseboatFoamBack, HouseboatSplashesRightRight, HouseboatSplashesRightFront, ...) |
| HouseBoat | save loaded again: blueprint | 1 missing (ParticleLeaves) |
| HouseBoat | save loaded again: built | 11 missing (Ground Sub x2, HouseboatFoamBack, HouseboatSplashesRightRight, ...); 4 moved (HalfLog:HalfLog, Dandelion_cut01, Dandelion_cut03, ...); 1 turned (Dandelion_cut04) |
| HouseBoat | save loaded again: used<br>save loaded again: after | 11 missing (Ground Sub x2, HouseboatFoamBack, HouseboatSplashesRightRight, ...) |
| LeafShelter | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 moved (polySurface1) |
| LeafShelter | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 2 missing (polySurface1, PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree); 1 too much (PineTree_LOD1_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree) |
| LeafShelter | save loaded again: blueprint | 1 missing (Sapling05_High) |
| LogCabin | all still standing: built<br>save loaded again: built<br>after a jump back: built | 5 moved (RedBushCut_01, BushEightCut3, BushEightCut2, ...); 1 turned (Half_Log_03_low); 1 missing (fat_creepy_RIG_REF:fat_creepy_mesh) |
| LogCabin | all still standing: used<br>save loaded again: used<br>after a jump back: used | 3 turned (Log_Main_low x2, Half_Log_03_low); 3 missing (WoodHitPSPooled(Clone)002, WoodHitPSPooled(Clone)001, fat_creepy_RIG_REF:fat_creepy_mesh); 1 moved (RedBushCut_01) |
| LogCabin | all still standing: after<br>save loaded again: after<br>after a jump back: after | 3 turned (Log_Main_low x2, Half_Log_03_low); 1 missing (fat_creepy_RIG_REF:fat_creepy_mesh) |
| LogCabinMed | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used | 1 turned (Half_Log_02_low) |
| LogCabinMed | all still standing: after<br>save loaded again: after | 1 turned (Half_Log_02_low); 1 missing (Gibs4_low) |
| LogSled | all still standing: built<br>save loaded again: built | 1 moved (logSled_geo1); 1 missing () |
| LogSled | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 3 missing ( x3); 1 moved (logSled_geo1) |
| LogSled | save loaded again: blueprint | 1 missing (Sapling05_High) |
| MomEffigy | all still standing: blueprint<br>all still standing: before | 1 too much (Log_Main_low) |
| MomEffigy | all still standing: built | 1 missing (char1_char1_Mouth_Leg_low); 1 too much (Log_Main_low) |
| MomEffigy | all still standing: used<br>all still standing: after | 10 missing (, char1_worm_Var1, toyplane_01, ...); 1 too much (Log_Main_low) |
| MomEffigy | save loaded again: built | 1 missing (char1_char1_Mouth_Leg_low) |
| MomEffigy | save loaded again: used<br>save loaded again: after | 10 missing (, char1_worm_Var1, toyplane_01, ...) |
| Platform | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| Raft | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| RaftEx | all still standing: blueprint<br>save loaded again: blueprint | 14 turned (default x14) |
| RaftEx | all still standing: built<br>save loaded again: built | 157 moved (Half_Log_02_low x115, default x32, polySurface1 x8, ...) |
| RaftEx | all still standing: used<br>save loaded again: used | 156 moved (Half_Log_02_low x114, default x32, polySurface1 x8, ...); 1 missing (Half_Log_02_low); 1 too much (Half_Log_02_low) |
| RaftEx | all still standing: after<br>save loaded again: after | 157 missing (Half_Log_02_low x115, default x32, polySurface1 x8, ...); 157 too much (Half_Log_02_low x115, default x32, polySurface1 x8, ...) |
| RaftOarEx | all still standing: blueprint<br>save loaded again: blueprint | 5 too much (polySurface1 x4, HalfLog:HalfLog) |
| RockHolderLarge | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (Snow_Constant) |
| RockSidePlatform | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 6 turned (Log_Full_low x3, Half_Log_02_low x3) |
| Shelter | all still standing: blueprint<br>save loaded again: blueprint | 6 turned (Log_Main_low x6) |
| Shelter | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 8 turned (Log_Main_low x8) |
| SkinRack | all still standing: blueprint<br>save loaded again: blueprint | 1 missing (Quad) |
| SkullLight | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 missing (Light) |
| SkullLight | all still standing: used<br>save loaded again: used<br>after a jump back: used | 6 layer (polySurface1_002 x3, default x2, polySurface1); 6 missing (ShelterDustburst, WoodbitsModel, ShelterCollapseDust(Clone), ...); 3 moved (polySurface1, default, polySurface1_002); 2 too much (Quad, SkullLight_LOD2); 1 turned (polySurface1_002) |
| SkullLight | all still standing: after<br>save loaded again: after<br>after a jump back: after | 6 layer (polySurface1_002 x3, default x2, polySurface1); 4 missing (WoodbitsModel, ShelterCollapseDust(Clone), char1_char1_Mouth_Leg_low, ...) |
| SnackHolder | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| StickHolderLarge | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 1 missing (default) |
| StickHolderLarge | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (, default) |
| TVeffigy | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 turned (Half_Log_02_low) |
| TableSmall | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (Ground Sub) |
| TimmyEffigy | all still standing: blueprint<br>save loaded again: blueprint | 1 missing (charBird_redBird) |
| TimmyEffigy | all still standing: built<br>save loaded again: built | 4 missing (Stick_01, char1_char1_Mouth_Leg_low, char1_char1_Attack_ArmSmall_low, ...) |
| TimmyEffigy | all still standing: used<br>save loaded again: used | 14 missing (EnemyCreepyFireBody(Clone) x3, Stick_01, char1_worm_Var1, ...) |
| TimmyEffigy | all still standing: after<br>save loaded again: after | 8 missing (EnemyCreepyFireBody(Clone) x4, Stick_01, char1_char1_Back_Leg_R_low, ...) |
| Tower | all still standing: used<br>save loaded again: used | 3 moved (RedBushCut_03, RedBushCut_01, RedBushCut_02) |
| Tower | save loaded again: blueprint | 1 missing (RedBushHigh) |
| TrapDeadfall | all still standing: built<br>save loaded again: built | 4 moved (RedBushCut_03, RedBushCut_02, RedBushCut_01, ...); 2 too much (Chicory_Cut03, Chicory_Cut01) |
| TrapDeadfall | all still standing: used<br>save loaded again: used | 8 moved (Chicory_Cut01, Chicory_Cut03, Chicory_Cut04, ...); 1 missing () |
| TrapDeadfall | all still standing: after<br>save loaded again: after | 1 moved (char_stick_geo_temp2); 1 missing () |
| TrapLeafPile | all still standing: blueprint<br>all still standing: before | 1 too much (PineTree_Stump) |
| TrapLeafPile | all still standing: built | 1 missing (Ground Sub); 1 too much (PineTree_Stump) |
| TrapLeafPile | all still standing: used | 13 missing (EnemyCreepyFireBody(Clone) x3, FireEmbers, FlamesParticleEffect, ...); 1 too much (PineTree_Stump) |
| TrapLeafPile | all still standing: after | 14 missing (EnemyCreepyFireBody(Clone) x3, FireEmbers, FlamesParticleEffect, ...); 1 moved (PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_TreeCut); 1 too much (PineTree_Stump) |
| TrapLeafPile | save loaded again: built | 1 missing (Ground Sub) |
| TrapLeafPile | save loaded again: used | 13 missing (EnemyCreepyFireBody(Clone) x3, FireEmbers, FlamesParticleEffect, ...) |
| TrapLeafPile | save loaded again: after | 14 missing (EnemyCreepyFireBody(Clone) x3, FireEmbers, FlamesParticleEffect, ...); 1 moved (PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_TreeCut) |
| TrapSpikedWall | all still standing: built<br>save loaded again: built | 1 missing () |
| TrapSpikedWall | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (, Stick_02) |
| TrapTripWireExplosive | all still standing: built<br>save loaded again: built | 1 missing (Point light) |
| TrapTripWireExplosive | all still standing: used<br>save loaded again: used | 1 missing (Explosion); 1 too much (Point light) |
| TrapTripWireExplosive | all still standing: after<br>save loaded again: after | 1 too much (Point light) |
| TrapTripWireMolotov | all still standing: blueprint | 2 too much (PineTree_Stump, ZBrush_defualt_group_cell_022); 1 missing (ParticleLeaves) |
| TrapTripWireMolotov | all still standing: built | 10 missing (char1_worm_Var1, toyplane_01, char1_char1_Womb_low, ...); 2 too much (PineTree_Stump, ZBrush_defualt_group_cell_022) |
| TrapTripWireMolotov | all still standing: used | 6 missing (EnemyCreepyFireBody(Clone), SmokeEffect, FireEmbers, ...); 3 moved (ZBrush_defualt_group_cell_033, ZBrush_defualt_group_cell_015, ZBrush_defualt_group_cell_060); 1 too much (PineTree_Stump) |
| TrapTripWireMolotov | all still standing: after | 13 missing (Light x2, EnemyCreepyFireBody(Clone), SmokeEffect, ...); 3 moved (ZBrush_defualt_group_cell_033, ZBrush_defualt_group_cell_015, ZBrush_defualt_group_cell_060); 1 too much (PineTree_Stump) |
| TrapTripWireMolotov | all still standing: before | 2 too much (PineTree_Stump, ZBrush_defualt_group_cell_022) |
| TrapTripWireMolotov | save loaded again: blueprint | 1 missing (ParticleLeaves) |
| TrapTripWireMolotov | save loaded again: built | 10 missing (char1_worm_Var1, toyplane_01, char1_char1_Womb_low, ...) |
| TrapTripWireMolotov | save loaded again: used | 10 missing (EnemyCreepyFireBody(Clone), SmokeEffect, FireEmbers, ...) |
| TrapTripWireMolotov | save loaded again: after | 17 missing (Light x2, EnemyCreepyFireBody(Clone), SmokeEffect, ...) |
| TreeHouse | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 8 turned (Half_Log_02_low x8) |
| TreeHouseAnchor | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 8 turned (Half_Log_02_low x8) |
| TreeHouseChatel | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 8 turned (Half_Log_02_low x8) |
| TreeHouseChatel | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 8 turned (Half_Log_02_low x8); 5 missing (ParticleLeaves x2, , polySurface1, ...); 1 too much (MapleBig_LOD1_afsTREE_xlprl_xlb01_xmw02_xef02_xcst_xao_Tree) |
| TreeHouseChatelAnchor | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after<br>after a jump back: blueprint<br>after a jump back: built<br>after a jump back: used<br>after a jump back: after | 8 turned (Half_Log_02_low x8) |
| TreePlatform | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 7 turned (Half_Log_02_low x7) |
| TreePlatformAnchor | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 7 turned (Half_Log_02_low x7) |
| UndergroundGardenEx | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used | 1 missing (Ground Sub) |
| Walkway | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 3 turned (Half_Log_02_low x3) |
| WaterCollector | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (default) |
| WeaponRack | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 1 missing () |
| WeaponRack | all still standing: used<br>save loaded again: used | 3 missing (, char1_char1_Mouth_Leg_low, char1_char1_Attack_ArmLarge_low) |
| WeaponRack | all still standing: after<br>save loaded again: after | 10 missing (, char1_worm_Var1, toyplane_01, ...); 1 moved (Log_Main_low) |
| WorkBench | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| Zipline | all still standing: blueprint<br>save loaded again: blueprint | 10 too much (Log_Main_low x8, rope, rope_lever1); 3 moved (Log_Main_low x2, rope_lever1); 3 layer (Log_Main_low x2, rope_lever1); 3 missing (Log_Main_low x2, fat_creepy_RIG_REF:fat_creepy_mesh) |
| Zipline | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (fat_creepy_RIG_REF:fat_creepy_mesh) |

| Not built or not looked at | Why |
|---|---|
| ArrowBasket | no dry, level place left within 240 m |
| BoneBasket | no dry, level place left within 240 m |
| BoneChair | no dry, level place left within 240 m |
| BoneFence | no dry, level place left within 240 m |
| CeilingSkullLight | no dry, level place left within 240 m |
| Chair | no dry, level place left within 240 m |
| ClimbingRope | no dry, level place left within 240 m |
| Coaster | no dry, level place left within 240 m |
| Decoration_BoneFrame | no dry, level place left within 240 m |
| Decoration_GroundWeaponHolder | no dry, level place left within 240 m |
| Decoration_StickFrame | no dry, level place left within 240 m |
| Decoration_Trophy | no dry, level place left within 240 m |
| Decoration_WallPlantPot | no dry, level place left within 240 m |
| Decoration_WallWeaponHolder | no dry, level place left within 240 m |
| Decoration_rabbitSkin | no dry, level place left within 240 m |
| Decoration_skull | no dry, level place left within 240 m |
| Dock | no dry, level place left within 240 m |
| DryingRack | nothing stands there: nothing to aim; placed Ghost_DryingRack(Clone) at 169.85,-877.66; nothing left to finish |
| EffigyEx | no dry, level place left within 240 m |
| FireStand | no dry, level place left within 240 m |
| Floor | no dry, level place left within 240 m |
| FloorHole | no dry, level place left within 240 m |
| Foundation | no dry, level place left within 240 m |
| MomEffigySitting | no dry, level place left within 240 m |
| PlatformBridge | no dry, level place left within 240 m |
| RockFence | no dry, level place left within 240 m |
| RockPathEx | no dry, level place left within 240 m |
| Roof | no dry, level place left within 240 m |
| RoofOLD | no dry, level place left within 240 m |
| Stairs | no dry, level place left within 240 m |
| StickFence | no dry, level place left within 240 m |
| StickMarker | no dry, level place left within 240 m |
| Swap_AnimalTrap | no dry, level place left within 240 m |
| Swap_Floor | no dry, level place left within 240 m |
| Swap_Platform | no dry, level place left within 240 m |
| Swap_WeaponHolderDecoration | no dry, level place left within 240 m |
| TrapRope | nothing stands there: nothing to aim; placed Ghost_TrapRope(Clone) at 594.22,-684.72;  built Ghost_TrapRope(Clone) |
| TreeSapCollector | no dry, level place left within 240 m |
| WallDefensive | no dry, level place left within 240 m |
| WallDefensiveGate | no dry, level place left within 240 m |
| WallDefensiveReinforcement | no dry, level place left within 240 m |
| WallEx | no dry, level place left within 240 m |
| WallExH | no dry, level place left within 240 m |
| WallSmall | no dry, level place left within 240 m |
| ZiplineTree | no dry, level place left within 240 m |

| The replay left it otherwise | |
|---|---|
| Church | 2 missing (default x2); 1 moved (char_tortoise_GEO) |
| EffigyRain | 20 missing ( x10, Humerus_Wall_Deco x7, default x3) |
| RaftEx | 159 missing (Half_Log_02_low x115, default x32, polySurface1 x8, ...); 157 too much (Half_Log_02_low x115, default x32, polySurface1 x8, ...) |
| Target | 1 too much (Target_LOD2) |
| Tower | 29 too much (Light x4, default x3, SmokeEffect x2, ...); 1 size (Aloe); 1 material (RedBushHigh) |
| TreePlatform | 3 missing (default x2, Quad) |

The same: Coffin, Cross, Decoration_deerSkin, ExplosiveHolder, FirePlace, Gazeebo, LogHolder, LogHolderLarge, MedicineCabinet, RabbitTrap, RockHolder, RockThrower, Signal, Staircase, StickHolder, Table, Target, TimmyEffigySitting, TrapSwingingRock, Wall, WallDoorway, WallWindow, Wardrobe.

Nothing on it changed when it was used (try by hand): Coffin, Crane, Cross, Decoration_BoneChandelier, ExplosiveHolder, FirePlace, Gazeebo, HangGlider, LogCabinMed, MedicineCabinet, RaftOarEx, RockSidePlatform, Shelter, Signal, SkinRack, SnackHolder, Staircase, TVeffigy, Table, TableSmall, Target, TimmyEffigySitting, TreeHouse, TreeHouseChatelAnchor, TreePlatformAnchor, Walkway, Wall, WallDoorway, WallWindow, Wardrobe.
