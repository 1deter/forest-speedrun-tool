# Every blueprint, run against replay

2026-12-23 16:18, 0.24.495. 129 kinds, 0 the same in every look, 84 differ, 45 not built.

Run of 11:42.863 s, file 835 KB (20261223_161923_702.863.run.fpk). Reading every building's meshes: 69 buildings, 9288 meshes; find 0.505 ms (worst 0.609), read 0.464 ms (worst 0.508) = 0.050 us a mesh, 100 meshes 0.005 ms; garbage 0 bytes a round (-3)

| Blueprint | Seen | Differences |
|---|---|---|
| ArmorMannequin | all still standing: blueprint<br>save loaded again: blueprint | 38 layer (default x38); 7 size (default x7); 1 too much (ArmorMannequin_Lod2) |
| ArmorMannequin | all still standing: built<br>save loaded again: built | 1 too much (ArmorMannequin_Lod2) |
| ArmorMannequin | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1210 too much (default x1178, ArmorMannequin_Lod2 x32); 20 size (default x20); 5 moved (default x5) |
| Bed | all still standing: blueprint<br>save loaded again: blueprint | 21 layer (default x21); 1 too much (BedBuild_LOD2) |
| Bed | all still standing: built<br>save loaded again: built | 1 too much (BedBuild_LOD2) |
| Bed | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 too much (BedBuild_LOD2, MapleBig_LOD1_afsTREE_xlprl_xlb01_xmw02_xef02_xcst_xao_Tree); 1 missing (MapleBig_afsTREE_xlprl_xlb01_xmw02_xef02_xcst_xao_Tree) |
| Birdhouse | all still standing: blueprint<br>save loaded again: blueprint | 17 material (Half_Log_02_low x13, default x4); 17 layer (Half_Log_02_low x13, default x4); 1 too much (BirdHouse_LOD2) |
| Birdhouse | all still standing: built<br>save loaded again: built | 1 too much (BirdHouse_LOD2) |
| Birdhouse | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 19 too much (Half_Log_02_low x13, default x4, BirdHouse_LOD2 x2); 1 missing () |
| BonFire | all still standing: blueprint<br>save loaded again: blueprint | 47 layer (default x35, Log_Main_low x12); 1 too much (BonFireUnlit_LOD2) |
| BonFire | all still standing: built<br>save loaded again: built | 1 too much (BonFireUnlit_LOD2) |
| BonFire | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 49 too much (default x35, Log_Main_low x12, BonFireUnlit_LOD2 x2); 2 missing (Smoke, Embers) |
| Cage | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 14 layer (default x14); 1 too much (RabbitCage_LOD2) |
| Cage | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 too much (RabbitCage_LOD2) |
| Cage | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 151 too much (default x140, RabbitCage_LOD2 x11); 1 size (default) |
| CarEffigy | all still standing: blueprint<br>save loaded again: blueprint | 173 layer (default x121, Half_Log_03_low x47, Log_Full_low x5) |
| CarEffigy | all still standing: used<br>save loaded again: used | 3 missing (Leaves 3 PS 4x4 Collider Spawn, PineTreeMoss_afsTREE_xlprl_xlb04_xmw03_xef01_xcst_xao_Tree, polySurface1); 1 too much (PineTreeMoss_LOD1_afsTREE_xlprl_xlb04_xmw03_xef01_xcst_xao_Tree) |
| CarEffigy | all still standing: after<br>save loaded again: after | 4 missing (Ground Sub 2, Leaves 3 PS 4x4 Collider Spawn, PineTreeMoss_afsTREE_xlprl_xlb04_xmw03_xef01_xcst_xao_Tree, ...); 1 too much (PineTreeMoss_LOD1_afsTREE_xlprl_xlb04_xmw03_xef01_xcst_xao_Tree) |
| Church | all still standing: blueprint | 368 material (Half_Log_02_low x196, Log_Main_low x164, default x5, ...); 368 layer (Half_Log_02_low x196, Log_Main_low x164, default x5, ...); 79 missing (default_LOD1 x65, polySurface1 x2, Stick_01, ...); 3 moved (Half_Log_03_low x3); 1 too much (church_LOD1) |
| Church | all still standing: built<br>save loaded again: built | 54 missing (Log_Main_low x50, polySurface1 x2, Stick_01, ...); 1 too much (church_LOD1) |
| Church | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 56 missing (Log_Main_low x50, polySurface1 x2, Stick_01, ...); 1 too much (church_LOD1) |
| Church | save loaded again: blueprint | 368 material (Half_Log_02_low x196, Log_Main_low x164, default x5, ...); 368 layer (Half_Log_02_low x196, Log_Main_low x164, default x5, ...); 80 missing (default_LOD1 x65, polySurface1 x2, Stick_01, ...); 3 moved (Half_Log_03_low x3); 1 too much (church_LOD1) |
| Coffin | all still standing: blueprint<br>save loaded again: blueprint | 13 layer (Half_Log_03_low x11, default x2) |
| Couch | all still standing: blueprint<br>save loaded again: blueprint | 30 layer (default x19, Half_Log_03_low x6, Half_Log_02_low x5); 1 missing (polySurface1); 1 too much (Renders_LOD1) |
| Couch | all still standing: built<br>save loaded again: built | 1 missing (polySurface1); 1 too much (Renders_LOD1) |
| Couch | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 807 too much (default x494, Half_Log_03_low x156, Half_Log_02_low x130, ...); 5 moved (default x3, Half_Log_02_low x2); 3 size (default x3); 2 missing (, polySurface1); 1 turned (default) |
| Crane | all still standing: blueprint<br>save loaded again: blueprint | 64 too much (default_LOD1 x63, rope_lever1); 32 layer (default_LOD1 x10, rope_lever1 x7, rope x5, ...); 15 moved (default_LOD1 x4, Half_Log_02_low x4, Half_Log_01_low x4, ...); 5 size (rope x5); 4 missing (rope, rope_lever1, ParticleLeaves, ...) |
| Crane | all still standing: built<br>all still standing: after<br>save loaded again: built<br>save loaded again: after | 83 layer (default_LOD1 x73, Half_Log_01_low x4, Half_Log_02_low x4, ...); 77 material (default_LOD1 x67, Half_Log_01_low x4, Half_Log_02_low x4, ...); 2 missing (rope, polySurface1) |
| Crane | all still standing: used<br>save loaded again: used | 83 layer (default_LOD1 x73, Half_Log_01_low x4, Half_Log_02_low x4, ...); 77 material (default_LOD1 x67, Half_Log_01_low x4, Half_Log_02_low x4, ...); 3 missing (rope, ParticleLeaves, polySurface1) |
| Cross | all still standing: blueprint<br>save loaded again: blueprint | 108 layer (default x66, Log_Main_low x26, Half_Log_02_low x10, ...); 1 too much (Cross_LOD1) |
| Cross | all still standing: built<br>save loaded again: built | 1 too much (Cross_LOD1) |
| Cross | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 5075 too much (default x3069, Log_Main_low x1220, Half_Log_02_low x462, ...); 61 moved (default x37, Half_Log_02_low x10, Log_Main_low x8, ...); 38 size (default x24, Log_Main_low x14); 2 turned (default x2); 1 material (default); 1 layer (default) |
| Decoration_BoneChandelier | all still standing: blueprint<br>save loaded again: blueprint | 44 material (Humerus_Wall_Deco x26, default x18); 44 layer (Humerus_Wall_Deco x26, default x18); 1 too much (Chandelier_LOD2) |
| Decoration_BoneChandelier | all still standing: built<br>save loaded again: built | 1 missing (Light); 1 too much (Chandelier_LOD2) |
| Decoration_BoneChandelier | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 too much (Chandelier_LOD2) |
| Decoration_deerSkin | all still standing: blueprint | 1 material (default); 1 layer (default); 1 too much (default) |
| Decoration_deerSkin | all still standing: built<br>all still standing: used<br>all still standing: after<br>all still standing: before | 1 too much (default) |
| Decoration_deerSkin | save loaded again: blueprint | 1 material (default); 1 layer (default) |
| DefensiveSpikes | all still standing: blueprint<br>save loaded again: blueprint | 9 layer (LogMid_Spike x9); 1 too much (SpikeDefenseBuilt_LOD1) |
| DefensiveSpikes | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 too much (SpikeDefenseBuilt_LOD1) |
| Dogeffigy | all still standing: blueprint | 22 layer (Mom_Sticks17 x5, Mom_Sticks34 x4, Mom_Sticks27 x4, ...); 22 too much (Mom_Sticks17 x5, Mom_Sticks34 x4, Mom_Sticks27 x4, ...) |
| Dogeffigy | all still standing: built<br>all still standing: before | 22 too much (Mom_Sticks17 x5, Mom_Sticks34 x4, Mom_Sticks27 x4, ...) |
| Dogeffigy | all still standing: used<br>all still standing: after | 462 too much (Mom_Sticks17 x105, Mom_Sticks34 x84, Mom_Sticks27 x84, ...) |
| Dogeffigy | save loaded again: blueprint | 22 layer (Mom_Sticks17 x5, Mom_Sticks34 x4, Mom_Sticks27 x4, ...) |
| Dogeffigy | save loaded again: used<br>save loaded again: after | 440 too much (Mom_Sticks17 x100, Mom_Sticks34 x80, Mom_Sticks27 x80, ...); 17 moved (Mom_Sticks17 x4, Mom_Sticks34 x3, Mom_Sticks29, ...); 1 size (Mom_Sticks27); 1 turned (Mom_Sticks27) |
| DryingRackLite | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 5 layer (default x5); 1 too much (DryingRack_LOD2) |
| DryingRackLite | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 too much (DryingRack_LOD2) |
| DryingRackLite | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 25 too much (default x20, DryingRack_LOD2 x5) |
| EffigyHead | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 5 layer (default x4, HeadOnly:Mesh) |
| EffigyHead | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 missing (Snow_Constant Sub) |
| EffigyHead | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 6 too much (default x4, FireSmall(Clone), HeadOnly:Mesh); 3 missing (FireSmall, Snow_Constant Sub, Snow_Constant) |
| EffigyLarge | all still standing: blueprint<br>save loaded again: blueprint | 30 layer (default x16, Arm_low x10, Leg_low x4); 1 too much (Renders_LOD3) |
| EffigyLarge | all still standing: built<br>save loaded again: built | 1 too much (Renders_LOD3) |
| EffigyLarge | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1281 too much (default x512, Arm_low x320, HeadOnly:Mesh x288, ...); 2 missing (FireEmbers, Fire) |
| EffigyRain | all still standing: blueprint<br>save loaded again: blueprint | 14 layer (Arm_low x7, default x7); 1 too much (Renders_LOD1) |
| EffigyRain | all still standing: built<br>save loaded again: built | 1 missing (); 1 too much (Renders_LOD1) |
| EffigyRain | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 181 too much (default x84, Arm_low x84, Renders_LOD1 x13); 3 missing (FireEmbers, Fire (2), ) |
| EffigySmall | all still standing: blueprint<br>save loaded again: blueprint | 7 layer (default x7); 1 too much (Renders_LOD2) |
| EffigySmall | all still standing: built<br>save loaded again: built | 1 too much (Renders_LOD2) |
| EffigySmall | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 209 too much (default x91, Arm_low x39, HeadOnly:Mesh x39, ...); 2 missing (FireEmbers, Fire (1)) |
| ExplosiveHolder | all still standing: blueprint<br>save loaded again: blueprint | 10 layer (default x8, Half_Log_02_low x2); 1 too much (ExplosiveHolder_LOD2) |
| ExplosiveHolder | all still standing: built<br>save loaded again: built | 1 too much (ExplosiveHolder_LOD2) |
| ExplosiveHolder | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 89 too much (default x64, Half_Log_02_low x16, ExplosiveHolder_LOD2 x9); 3 size (default x3) |
| Fire | all still standing: blueprint<br>save loaded again: blueprint | 4 missing (polySurface1_002, polySurface1_004, polySurface1_003, ...); 3 too much (default x2, FireBuild_LOD2) |
| Fire | all still standing: built<br>save loaded again: built | 1 too much (FireBuild_LOD2) |
| Fire | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 5 too much (default x3, FireBuild_LOD2 x2); 3 missing (WoodbitsModel, ShelterCollapseDust(Clone), default); 1 moved (default); 1 layer (default) |
| FirePlace | all still standing: blueprint<br>save loaded again: blueprint | 71 layer (StoneWall_1U_r1 x11, StoneWall_2U_r4 x8, StoneWall_1U_r2 x6, ...); 1 too much (Fireplace_LOD2) |
| FirePlace | all still standing: built<br>save loaded again: built | 1 too much (Fireplace_LOD2) |
| FirePlace | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 4175 too much (StoneWall_1U_r1 x637, StoneWall_2U_r4 x463, StoneWall_1U_r2 x348, ...); 1 size (Half_Log_02_low) |
| FireRockPit | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 7 layer (default x7); 4 missing (polySurface1_003, polySurface1_000, polySurface1_004, ...); 3 too much (default x2, RockPit_LOD2) |
| FireRockPit | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 too much (RockPit_LOD2) |
| FireRockPit | all still standing: used<br>save loaded again: used<br>after a jump back: used | 88 too much (default x79, RockPit_LOD2 x9); 7 layer (default x7); 3 moved (default x3); 2 missing (WoodbitsModel, ShelterCollapseDust(Clone)); 1 turned (default) |
| FireRockPit | all still standing: after<br>save loaded again: after<br>after a jump back: after | 89 too much (default x80, RockPit_LOD2 x9); 6 layer (default x6); 3 missing (WoodbitsModel, ShelterCollapseDust(Clone), default) |
| FishTrap | all still standing: blueprint<br>save loaded again: blueprint | 28 material (default x28); 28 layer (default x28) |
| FishTrap | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (Snow_Constant) |
| Garden | all still standing: blueprint<br>save loaded again: blueprint | 5 layer (Half_Log_02_low x4, Cube); 1 missing (ParticleLeaves) |
| Garden | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing (ParticleLeaves, Stick_01) |
| GardenEx | all still standing: blueprint<br>save loaded again: blueprint | 2 moved (Half_Log_01_low x2); 2 layer (Half_Log_01_low x2); 2 missing (Half_Log_01_low x2); 2 too much (Half_Log_01_low x2) |
| GardenEx | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 5 material (Half_Log_01_low x4, Cube); 4 layer (Half_Log_01_low x4) |
| Gazeebo | all still standing: blueprint<br>save loaded again: blueprint | 102 layer (default x60, Half_Log_03_low x20, Half_Log_02_low x13, ...); 43 missing (default_LOD1 x43); 34 too much (Log_Main_low x34) |
| Gazeebo | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 136 layer (default x60, Log_Main_low x43, Half_Log_03_low x20, ...); 33 material (Half_Log_03_low x20, Half_Log_02_low x13) |
| HangGlider | all still standing: blueprint<br>save loaded again: blueprint | 91 layer (default x44, rope_lever x38, Humerus_Wall_Deco x6, ...); 1 too much (glider_LOD) |
| HangGlider | all still standing: built<br>save loaded again: built | 91 moved (default x44, rope_lever x38, Humerus_Wall_Deco x6, ...); 1 too much (glider_LOD) |
| HangGlider | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 91 moved (default x44, rope_lever x38, Humerus_Wall_Deco x6, ...); 1 missing (); 1 too much (glider_LOD) |
| HouseBoat | all still standing: blueprint | 90 too much (Half_Log_02_low x31, Half_Log_03_low x26, Half_Log_01_low x19, ...); 82 material (Half_Log_02_low x31, Half_Log_03_low x27, Half_Log_01_low x19, ...); 82 layer (Half_Log_02_low x31, Half_Log_03_low x27, Half_Log_01_low x19, ...) |
| HouseBoat | all still standing: built | 82 moved (Half_Log_02_low x29, Half_Log_03_low x25, Half_Log_01_low x17, ...); 82 too much (Half_Log_02_low x31, Half_Log_03_low x27, Half_Log_01_low x19, ...); 1 turned (Dandelion_cut04); 1 missing (Ground Sub) |
| HouseBoat | all still standing: used<br>all still standing: after | 82 too much (Half_Log_02_low x31, Half_Log_03_low x27, Half_Log_01_low x19, ...) |
| HouseBoat | all still standing: before | 90 too much (Half_Log_02_low x31, Half_Log_03_low x26, Half_Log_01_low x19, ...) |
| HouseBoat | save loaded again: blueprint | 82 material (Half_Log_02_low x31, Half_Log_03_low x27, Half_Log_01_low x19, ...); 82 layer (Half_Log_02_low x31, Half_Log_03_low x27, Half_Log_01_low x19, ...) |
| HouseBoat | save loaded again: built | 72 missing (Half_Log_02_low x23, Half_Log_03_low x19, Half_Log_01_low x15, ...); 62 too much (Half_Log_02_low x23, Half_Log_03_low x19, Half_Log_01_low x15, ...); 23 moved (Half_Log_03_low x8, Half_Log_02_low x8, Half_Log_01_low x4, ...); 1 turned (Dandelion_cut04) |
| HouseBoat | save loaded again: used<br>save loaded again: after | 82 too much (Half_Log_02_low x31, Half_Log_03_low x27, Half_Log_01_low x19, ...); 9 missing (HouseboatFoamBack, HouseboatSplashesRightRight, HouseboatSplashesRightFront, ...) |
| LeafShelter | all still standing: blueprint<br>after a jump back: blueprint | 19 layer (polySurface1 x14, LeafHut_05, LeafHut_04, ...); 1 material (LeafHut_03); 1 too much (LeafHut_LOD2) |
| LeafShelter | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 moved (polySurface1); 1 too much (LeafHut_LOD2) |
| LeafShelter | all still standing: used<br>save loaded again: used<br>after a jump back: used | 281 too much (polySurface1 x195, LeafHut_LOD2 x15, LeafHut_05 x14, ...); 7 size (polySurface1 x7); 3 missing (Stick_01, ParticleLeaves, PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree); 1 turned (polySurface1); 1 moved (polySurface1); 1 material (polySurface1); 1 layer (polySurface1) |
| LeafShelter | all still standing: after<br>save loaded again: after<br>after a jump back: after | 281 too much (polySurface1 x195, LeafHut_LOD2 x15, LeafHut_05 x14, ...); 7 size (polySurface1 x7); 2 missing (Stick_01, PineTreeVertexTest_afsTREE_xlprl_xlb04_xmw03_xef02_xcst_xao_Tree); 1 turned (polySurface1); 1 moved (polySurface1); 1 material (polySurface1); 1 layer (polySurface1) |
| LeafShelter | save loaded again: blueprint | 19 layer (polySurface1 x14, LeafHut_05, LeafHut_04, ...); 1 material (LeafHut_03); 1 missing (Sapling05_High); 1 too much (LeafHut_LOD2) |
| LogCabin | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 102 layer (Log_Main_low x77, Half_Log_03_low x13, Half_Log_02_low x12); 43 too much (Log_Main_low x30, default x10, Half_Log_03_low x3); 28 missing (default_LOD1 x28) |
| LogCabin | all still standing: built<br>save loaded again: built<br>after a jump back: built | 135 layer (Log_Main_low x107, Half_Log_03_low x16, Half_Log_02_low x12); 10 missing (default x10); 10 too much (default x10); 3 moved (RedBushCut_01, RedBushCut_03, RedBushCut_02); 1 turned (Half_Log_03_low) |
| LogCabin | all still standing: used<br>save loaded again: used<br>after a jump back: used | 135 layer (Log_Main_low x107, Half_Log_03_low x16, Half_Log_02_low x12); 12 missing (default x10, Ground Sub, ParticleLeaves); 10 too much (default x10); 1 turned (Half_Log_03_low); 1 moved (RedBushCut_01) |
| LogCabin | all still standing: after<br>save loaded again: after<br>after a jump back: after | 135 layer (Log_Main_low x107, Half_Log_03_low x16, Half_Log_02_low x12); 11 missing (default x10, Ground Sub); 10 too much (default x10); 1 turned (Half_Log_03_low) |
| LogCabinMed | all still standing: blueprint<br>save loaded again: blueprint | 30 layer (Half_Log_02_low x30); 3 moved (Half_Log_02_low x3); 1 too much (Renderers_LOD1) |
| LogCabinMed | all still standing: built<br>save loaded again: built | 1 too much (Renderers_LOD1) |
| LogCabinMed | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 686 too much (Half_Log_02_low x661, Renderers_LOD1 x25); 4 size (Half_Log_02_low x4) |
| LogHolder | all still standing: blueprint<br>save loaded again: blueprint | 17 too much (default x16, LogHolder_LOD2); 16 missing (polySurface1 x16) |
| LogHolder | all still standing: built<br>save loaded again: built | 1 too much (LogHolder_LOD2) |
| LogHolder | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Log_Main_low); 1 too much (LogHolder_LOD2) |
| LogHolderLarge | all still standing: blueprint | 27 too much (polySurface1 x26, Log_Main_low); 26 layer (polySurface1 x26) |
| LogHolderLarge | all still standing: built<br>all still standing: before | 27 too much (polySurface1 x26, Log_Main_low) |
| LogHolderLarge | all still standing: used<br>all still standing: after | 517 too much (polySurface1 x517); 1 size (polySurface1) |
| LogHolderLarge | save loaded again: blueprint | 26 layer (polySurface1 x26) |
| LogHolderLarge | save loaded again: used<br>save loaded again: after | 491 too much (polySurface1 x491); 1 size (polySurface1); 1 missing (Log_Main_low) |
| LogSled | all still standing: blueprint | 21 missing (default x21); 6 too much (default x3, logSled_geo1 x2, Log_Main_low) |
| LogSled | all still standing: built | 4 too much (default x2, logSled_geo1, Log_Main_low); 2 missing (Quad, ) |
| LogSled | all still standing: used<br>all still standing: after | 5 missing ( x3, Quad, polySurface1); 2 too much (default, logSled_geo1) |
| LogSled | all still standing: before | 4 too much (default x2, Log_Main_low, logSled_geo1) |
| LogSled | save loaded again: blueprint | 22 missing (default x21, Sapling05_High); 2 too much (default, logSled_geo1) |
| LogSled | save loaded again: built | 2 moved (default, logSled_geo1); 2 missing (Quad, ) |
| LogSled | save loaded again: used<br>save loaded again: after | 7 missing ( x3, polySurface1, Quad, ...); 2 moved (default, logSled_geo1) |
| MedicineCabinet | all still standing: blueprint<br>save loaded again: blueprint | 7 layer (Half_Log_02_low x7); 1 too much (FoodHolderSmall_LOD2) |
| MedicineCabinet | all still standing: built<br>save loaded again: built | 1 too much (FoodHolderSmall_LOD2) |
| MedicineCabinet | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 33 too much (Half_Log_02_low x28, FoodHolderSmall_LOD2 x5); 2 size (Half_Log_02_low x2); 2 moved (Half_Log_02_low x2); 1 missing (Ground Sub 3) |
| MomEffigy | all still standing: blueprint<br>save loaded again: blueprint | 39 material (Mom_Sticks38, Mom_Sticks37, Mom_Sticks36, ...); 39 layer (Mom_Sticks38, Mom_Sticks37, Mom_Sticks36, ...) |
| Platform | all still standing: blueprint<br>save loaded again: blueprint | 5 missing (default_LOD1 x5); 5 too much (Log_Main_low x5); 3 layer (Half_Log_02_low x2, Half_Log_03_low) |
| Platform | all still standing: built<br>save loaded again: built | 8 layer (Log_Main_low x5, Half_Log_02_low x2, Half_Log_03_low) |
| Platform | all still standing: used<br>save loaded again: used | 8 layer (Log_Main_low x5, Half_Log_02_low x2, Half_Log_03_low); 2 missing (, Leaves 3 PS 4x4 Collider Spawn) |
| Platform | all still standing: after<br>save loaded again: after | 8 layer (Log_Main_low x5, Half_Log_02_low x2, Half_Log_03_low); 1 missing () |
| RabbitTrap | all still standing: blueprint<br>save loaded again: blueprint | 31 missing (default x31); 2 too much (stick, cage) |
| RabbitTrap | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 too much (stick, cage) |
| Raft | all still standing: blueprint | 19 material (Half_Log_02_low x15, polySurface1 x4); 19 layer (Half_Log_02_low x15, polySurface1 x4); 18 too much (Half_Log_02_low x14, polySurface1 x4) |
| Raft | all still standing: built | 19 too much (Half_Log_02_low x15, polySurface1 x4) |
| Raft | all still standing: used<br>all still standing: after | 19 too much (Half_Log_02_low x15, polySurface1 x4); 1 missing () |
| Raft | all still standing: before | 18 too much (Half_Log_02_low x14, polySurface1 x4) |
| Raft | save loaded again: blueprint | 19 material (Half_Log_02_low x15, polySurface1 x4); 19 layer (Half_Log_02_low x15, polySurface1 x4) |
| Raft | save loaded again: built | 18 moved (Half_Log_02_low x14, polySurface1 x4); 1 too much (Half_Log_02_low) |
| Raft | save loaded again: used<br>save loaded again: after | 1 missing () |
| RaftEx | all still standing: blueprint<br>save loaded again: blueprint | 147 material (Half_Log_02_low x115, default x32); 147 layer (Half_Log_02_low x115, default x32); 10 too much (polySurface1 x8, HalfLog:HalfLog x2) |
| RaftEx | all still standing: built<br>save loaded again: built | 157 missing (Half_Log_02_low x115, default x32, polySurface1 x8, ...); 157 too much (Half_Log_02_low x115, default x32, polySurface1 x8, ...) |
| RaftEx | all still standing: used<br>save loaded again: used | 158 too much (Half_Log_02_low x116, default x32, polySurface1 x8, ...); 156 moved (Half_Log_02_low x114, default x32, polySurface1 x8, ...); 1 missing (Half_Log_02_low) |
| RaftEx | all still standing: after<br>save loaded again: after | 159 too much (Half_Log_02_low x117, default x32, polySurface1 x8, ...); 155 moved (Half_Log_02_low x113, default x32, polySurface1 x8, ...); 2 missing (Half_Log_02_low x2) |
| RaftOarEx | all still standing: blueprint<br>save loaded again: blueprint | 5 too much (polySurface1 x4, HalfLog:HalfLog) |
| RockHolder | all still standing: blueprint<br>save loaded again: blueprint | 9 too much (default x8, RockHolder_LOD2); 8 missing (polySurface1 x8) |
| RockHolder | all still standing: built<br>save loaded again: built | 1 too much (RockHolder_LOD2) |
| RockHolder | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (default); 1 too much (RockHolder_LOD2) |
| RockHolderLarge | all still standing: blueprint<br>save loaded again: blueprint | 20 layer (polySurface1 x20); 6 missing (snowSpray, snowhit, SnowRabbitRun(Clone)004, ...) |
| RockHolderLarge | all still standing: built<br>save loaded again: built | 5 missing (SnowRabbitRun(Clone)004, SnowRabbitRun(Clone)003, SnowRabbitRun(Clone)002, ...) |
| RockHolderLarge | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 300 too much (polySurface1 x300); 2 size (polySurface1 x2); 1 missing (Snow_Constant) |
| RockSidePlatform | all still standing: blueprint<br>save loaded again: blueprint | 8 layer (Half_Log_02_low x3, Log_Full_low x3, Half_Log_03_low x2); 1 too much (RockSidePlatform_LOD2) |
| RockSidePlatform | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 too much (RockSidePlatform_LOD2) |
| RockThrower | all still standing: blueprint<br>save loaded again: blueprint | 17 missing (stickHandle, stick9, stick8, ...); 15 layer (Half_Log_02_low x6, Log_Main_low x4, ropeRight, ...); 11 too much (default x8, Log_Main_low x2, basket) |
| RockThrower | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 moved (ropeLeft, ropeRight) |
| Shelter | all still standing: blueprint<br>save loaded again: blueprint | 21 layer (Log_Main_low x8, polySurface1 x7, default x6); 2 turned (Log_Main_low x2); 1 too much (Shelter_LOD2) |
| Shelter | all still standing: built<br>save loaded again: built | 1 too much (Shelter_LOD2) |
| Shelter | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 441 too much (Log_Main_low x160, polySurface1 x140, default x120, ...) |
| Signal | all still standing: blueprint<br>save loaded again: blueprint | 32 layer (StoneWall_1U_r1 x13, StoneWall_3U_r4 x11, StoneWall_4U_r8 x4, ...) |
| SkinRack | all still standing: blueprint<br>save loaded again: blueprint | 20 layer (default x20); 1 too much (SkinRack_LOD2) |
| SkinRack | all still standing: built<br>save loaded again: built | 1 too much (SkinRack_LOD2) |
| SkinRack | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 309 too much (default x294, SkinRack_LOD2 x15); 2 size (default x2); 2 missing (, Stick_01) |
| SkullLight | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 5 layer (polySurface1_002 x3, polySurface1, default); 3 too much (Quad, default, SkullLight_LOD2) |
| SkullLight | all still standing: built<br>save loaded again: built<br>after a jump back: built | 2 too much (Quad, SkullLight_LOD2); 1 missing (Light) |
| SkullLight | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 2 too much (Quad, SkullLight_LOD2) |
| SnackHolder | all still standing: blueprint<br>save loaded again: blueprint | 8 layer (Half_Log_02_low x8); 1 too much (FoodHolderLarge_LOD2) |
| SnackHolder | all still standing: built<br>save loaded again: built | 1 too much (FoodHolderLarge_LOD2) |
| SnackHolder | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 55 too much (Half_Log_02_low x48, FoodHolderLarge_LOD2 x7); 1 size (Half_Log_02_low) |
| Staircase | all still standing: blueprint<br>save loaded again: blueprint | 10 layer (Half_Log_02_low x10); 1 too much (StairCase_LOD2) |
| Staircase | all still standing: built<br>save loaded again: built | 1 too much (StairCase_LOD2) |
| Staircase | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 78 too much (Half_Log_02_low x70, StairCase_LOD2 x8); 1 size (Half_Log_02_low) |
| StickHolder | all still standing: blueprint<br>save loaded again: blueprint | 7 too much (default x6, StickHolder_LOD2); 6 missing (polySurface1 x6) |
| StickHolder | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 6 too much (default x6) |
| StickHolderLarge | all still standing: blueprint<br>save loaded again: blueprint | 24 layer (polySurface1 x24); 2 missing (Stick_03, default); 1 too much (LargeStickHolder_LOD2) |
| StickHolderLarge | all still standing: built<br>save loaded again: built | 2 missing (Stick_03, default); 1 too much (LargeStickHolder_LOD2) |
| StickHolderLarge | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 26 too much (polySurface1 x24, LargeStickHolder_LOD2 x2); 18 missing (default x16, Stick_03, ) |
| TVeffigy | all still standing: blueprint<br>save loaded again: blueprint | 13 material (polySurface1 x8, Half_Log_03_low x4, Half_Log_02_low); 13 layer (polySurface1 x8, Half_Log_03_low x4, Half_Log_02_low) |
| TVeffigy | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 143 too much (polySurface1 x88, Half_Log_03_low x44, Half_Log_02_low x11); 2 size (polySurface1, Half_Log_03_low) |
| Table | all still standing: blueprint<br>save loaded again: blueprint | 8 layer (Half_Log_03_low x4, Half_Log_02_low x4); 1 too much (Table_LOD2) |
| Table | all still standing: built<br>all still standing: used<br>save loaded again: built<br>save loaded again: used | 2 missing (char_newGeo, Quad); 1 too much (Table_LOD2) |
| Table | all still standing: after<br>save loaded again: after | 1 missing (Quad); 1 too much (Table_LOD2) |
| TableSmall | all still standing: blueprint<br>save loaded again: blueprint | 7 layer (Half_Log_03_low x4, Half_Log_02_low x3); 1 missing (Stick_02); 1 too much (SmallTable_LOD2) |
| TableSmall | all still standing: built<br>save loaded again: built | 2 missing (Stick_02, Ground Sub); 1 too much (SmallTable_LOD2) |
| TableSmall | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 41 too much (Half_Log_03_low x20, Half_Log_02_low x15, SmallTable_LOD2 x6); 2 missing (Stick_02, Ground Sub); 1 moved (Half_Log_03_low) |
| Target | all still standing: blueprint<br>save loaded again: blueprint | 6 layer (default x4, Half_Log_02_low x2); 2 too much (Target_LOD2, Plane) |
| Target | all still standing: built<br>save loaded again: built | 1 too much (Target_LOD2) |
| Target | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 49 too much (default x24, Half_Log_02_low x12, Target_LOD2 x7, ...) |
| TimmyEffigy | all still standing: blueprint<br>save loaded again: blueprint | 39 layer (Timmy_Sticks38, Timmy_Sticks37, Timmy_Sticks36, ...) |
| TimmyEffigySitting | all still standing: blueprint<br>save loaded again: blueprint | 40 layer (Log_Full_low, Timmy_Sticks38, Timmy_Sticks37, ...) |
| Tower | all still standing: blueprint | 471 layer (Log_Main_low x227, Half_Log_01_low x222, default x22); 60 size (Half_Log_01_low x25, Log_Main_low x21, default x14); 21 missing (default_LOD1 x19, Quad, char_tortoise_GEO); 1 too much (Tower_LOD1) |
| Tower | all still standing: built<br>save loaded again: built | 23 missing (Log_Main_low x19, Quad x2, char_tortoise_GEO x2); 1 too much (Tower_LOD1) |
| Tower | all still standing: used<br>save loaded again: used | 27 missing (Log_Main_low x19, Half_Log_02_low x3, Quad x2, ...); 3 moved (RedBushCut_03, RedBushCut_01, RedBushCut_02); 2 too much (RedBushCut_01, Tower_LOD1) |
| Tower | all still standing: after<br>save loaded again: after | 27 missing (Log_Main_low x19, Half_Log_02_low x3, Quad x2, ...); 1 too much (Tower_LOD1) |
| Tower | save loaded again: blueprint | 471 layer (Log_Main_low x227, Half_Log_01_low x222, default x22); 60 size (Half_Log_01_low x25, Log_Main_low x21, default x14); 22 missing (default_LOD1 x19, Quad, char_tortoise_GEO, ...); 1 too much (Tower_LOD1) |
| TrapDeadfall | all still standing: blueprint<br>save loaded again: blueprint | 9 layer (default x6, Log_Main_low x3); 3 missing (char_stick_geo_temp4, char_stick_geo_temp3, char_stick_geo_temp2); 3 too much (char_stick_geo_temp4, char_stick_geo_temp3, char_stick_geo_temp2) |
| TrapDeadfall | all still standing: built<br>save loaded again: built | 5 moved (RedBushCut_03, RedBushCut_01, RedBushCut_02, ...); 1 too much (Chicory_Cut01) |
| TrapDeadfall | all still standing: used<br>save loaded again: used | 23 too much (default x11, Log_Main_low x6, char_stick_geo_temp4 x2, ...); 7 moved (Chicory_Cut01, Chicory_Cut03, Chicory_Cut04, ...); 1 missing () |
| TrapDeadfall | all still standing: after<br>save loaded again: after | 23 too much (default x11, Log_Main_low x6, char_stick_geo_temp4 x2, ...); 1 missing () |
| TrapLeafPile | all still standing: blueprint<br>save loaded again: blueprint | 36 missing (Quad (896), Quad (886), Quad (885), ...); 1 too much (LeafPile) |
| TrapLeafPile | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 3 missing (FireEmbers, FlamesParticleEffect, ParticleLeaves) |
| TrapSpikedWall | all still standing: blueprint<br>save loaded again: blueprint | 20 missing (stick20, stick19, stick18, ...); 11 layer (Log_Main_low x4, default x2, pCylinder2, ...); 2 too much (wall1, wall) |
| TrapSpikedWall | all still standing: built<br>save loaded again: built | 1 moved (char_stick_geo_temp12); 1 missing () |
| TrapSpikedWall | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 91 too much (Log_Main_low x30, default x13, pCylinder2 x8, ...); 3 missing (, Stick_02, Stick_03) |
| TrapSwingingRock | all still standing: blueprint<br>save loaded again: blueprint | 28 material (Log_Main_low x6, Half_Log_02_low x4, rope_loose, ...); 28 layer (Log_Main_low x6, Half_Log_02_low x4, rope_loose, ...); 12 too much (Stick_Low1, sideBits, Stick_Low10, ...) |
| TrapSwingingRock | all still standing: built<br>save loaded again: built | 2 moved (Stick_Low1, sideBits) |
| TrapSwingingRock | all still standing: used<br>save loaded again: used | 79 too much (Log_Main_low x12, Half_Log_02_low x8, rope_loose x3, ...); 1 turned (Stick_Low6); 1 missing (rope_straight) |
| TrapSwingingRock | all still standing: after<br>save loaded again: after | 79 too much (Log_Main_low x12, Half_Log_02_low x8, rope_loose x3, ...); 1 missing (rope_straight) |
| TrapTripWireExplosive | all still standing: blueprint<br>save loaded again: blueprint | 10 layer (default, char_stick_geo_temp8, DuctTape, ...); 1 too much (TripWireExplosive_LOD2) |
| TrapTripWireExplosive | all still standing: built<br>save loaded again: built | 1 missing (Point light); 1 too much (TripWireExplosive_LOD2) |
| TrapTripWireExplosive | all still standing: used<br>save loaded again: used | 12 too much (TripWireExplosive_LOD2, DuctTape, Coins, ...); 1 missing (Explosion) |
| TrapTripWireExplosive | all still standing: after<br>save loaded again: after | 12 too much (TripWireExplosive_LOD2, DuctTape, Coins, ...) |
| TrapTripWireMolotov | all still standing: blueprint | 6 layer (char_stick_geo_temp9, default, char_stick_geo_temp8, ...); 5 too much (TripWireMolotov_LOD2, ZBrush_defualt_group_cell_060, ZBrush_defualt_group_cell_033, ...); 3 turned (Molotov:Cloth_Low, Molotov:Sticker, Molotov:Bottle_Low) |
| TrapTripWireMolotov | all still standing: built | 5 too much (TripWireMolotov_LOD2, ZBrush_defualt_group_cell_060, ZBrush_defualt_group_cell_033, ...) |
| TrapTripWireMolotov | all still standing: used | 9 missing (SmokeEffect x2, FireEmbers x2, Light x2, ...); 7 too much (TripWireMolotov_LOD2, default, Molotov:Sticker, ...) |
| TrapTripWireMolotov | all still standing: after | 17 missing (SmokeEffect x4, FireEmbers x4, Light x4, ...); 7 too much (TripWireMolotov_LOD2, default, Molotov:Sticker, ...) |
| TrapTripWireMolotov | all still standing: before | 4 too much (ZBrush_defualt_group_cell_060, ZBrush_defualt_group_cell_033, ZBrush_defualt_group_cell_022, ...) |
| TrapTripWireMolotov | save loaded again: blueprint | 6 layer (char_stick_geo_temp9, default, char_stick_geo_temp8, ...); 3 turned (Molotov:Cloth_Low, Molotov:Sticker, Molotov:Bottle_Low); 1 too much (TripWireMolotov_LOD2) |
| TrapTripWireMolotov | save loaded again: built | 1 too much (TripWireMolotov_LOD2) |
| TrapTripWireMolotov | save loaded again: used | 13 missing (SmokeEffect x2, FireEmbers x2, Light x2, ...); 7 too much (TripWireMolotov_LOD2, default, Molotov:Sticker, ...) |
| TrapTripWireMolotov | save loaded again: after | 21 missing (SmokeEffect x4, FireEmbers x4, Light x4, ...); 7 too much (TripWireMolotov_LOD2, default, Molotov:Sticker, ...) |
| TreeHouse | all still standing: blueprint<br>save loaded again: blueprint | 66 material (Half_Log_02_low x38, Half_Log_03_low x27, rope); 66 layer (Half_Log_02_low x38, Half_Log_03_low x27, rope); 4 too much (Lod0_LOD2, TreeHouse_Built_ProxyMesh_LOD3, Stick, ...); 1 turned (rope) |
| TreeHouse | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 too much (Lod0_LOD2, TreeHouse_Built_ProxyMesh_LOD3) |
| TreeHouseAnchor | all still standing: blueprint<br>save loaded again: blueprint | 65 material (Half_Log_02_low x38, Half_Log_03_low x27); 65 layer (Half_Log_02_low x38, Half_Log_03_low x27); 2 too much (TreeHouse_Built_ProxyMesh_LOD3, Lod0_LOD2) |
| TreeHouseAnchor | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 too much (TreeHouse_Built_ProxyMesh_LOD3, Lod0_LOD2) |
| TreeHouseChatel | all still standing: blueprint<br>save loaded again: blueprint | 76 material (Half_Log_03_low x33, Half_Log_02_low x24, default x18, ...); 76 layer (Half_Log_03_low x33, Half_Log_02_low x24, default x18, ...); 3 too much (LOD_part1, Stick, Rope_Connect); 1 turned (rope) |
| TreeHouseChatel | all still standing: built<br>save loaded again: built | 1 too much (LOD_part1) |
| TreeHouseChatel | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 5 missing (ParticleLeaves x2, , MapleBig_afsTREE_xlprl_xlb01_xmw02_xef02_xcst_xao_Tree, ...); 2 too much (LOD_part1, MapleBig_LOD1_afsTREE_xlprl_xlb01_xmw02_xef02_xcst_xao_Tree) |
| TreeHouseChatelAnchor | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 75 material (Half_Log_03_low x33, Half_Log_02_low x24, default x18); 75 layer (Half_Log_03_low x33, Half_Log_02_low x24, default x18); 1 too much (LOD_part1) |
| TreeHouseChatelAnchor | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after<br>after a jump back: built<br>after a jump back: used<br>after a jump back: after | 1 too much (LOD_part1) |
| TreePlatform | all still standing: blueprint<br>save loaded again: blueprint | 14 material (Half_Log_02_low x7, Half_Log_03_low x6, rope); 14 layer (Half_Log_02_low x7, Half_Log_03_low x6, rope); 2 too much (Stick, Rope_Connect); 1 moved (rope) |
| TreePlatform | all still standing: built<br>save loaded again: built | 16 too much (default x16) |
| TreePlatform | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Log_Main_low); 1 too much (LogHolder_LOD2) |
| TreePlatformAnchor | all still standing: blueprint<br>save loaded again: blueprint | 13 material (Half_Log_02_low x7, Half_Log_03_low x6); 13 layer (Half_Log_02_low x7, Half_Log_03_low x6) |
| UndergroundGardenEx | all still standing: blueprint<br>save loaded again: blueprint | 3 missing (Half_Log_01_low x2, ParticleLeaves); 2 moved (Half_Log_01_low x2); 2 layer (Half_Log_01_low x2); 2 too much (Half_Log_01_low x2) |
| UndergroundGardenEx | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 5 material (Half_Log_01_low x4, Cube); 4 layer (Half_Log_01_low x4); 1 missing (ParticleLeaves) |
| Walkway | all still standing: blueprint<br>save loaded again: blueprint | 6 layer (Half_Log_02_low x3, Half_Log_03_low x3) |
| Wall | all still standing: blueprint<br>save loaded again: blueprint | 5 layer (Log_Main_low x5); 1 too much (BasicWall_LOD2) |
| Wall | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 too much (BasicWall_LOD2) |
| WallDoorway | all still standing: blueprint<br>save loaded again: blueprint | 12 layer (Log_Main_low x9, Half_Log_02_low x3); 1 too much (DoorwayWall_LOD2) |
| WallDoorway | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 too much (DoorwayWall_LOD2) |
| WallWindow | all still standing: blueprint<br>save loaded again: blueprint | 7 layer (Log_Main_low x7); 1 too much (WindowWall_LOD2) |
| WallWindow | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 too much (WindowWall_LOD2) |
| Wardrobe | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 44 moved (Humerus_Wall_Deco x18, default x15, Half_Log_02_low x10, ...); 1 too much (LOD0_part2) |
| Wardrobe | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after<br>after a jump back: built<br>after a jump back: used<br>after a jump back: after | 1 too much (LOD0_part2) |
| WaterCollector | all still standing: blueprint<br>save loaded again: blueprint | 5 layer (polySurface1 x4, TurtleShell); 2 too much (TurtleShell, WatterCollector_LOD2) |
| WaterCollector | all still standing: built<br>save loaded again: built | 1 too much (WatterCollector_LOD2) |
| WaterCollector | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 8 too much (polySurface1 x4, WatterCollector_LOD2 x2, TurtleShell x2) |
| WeaponRack | all still standing: blueprint<br>save loaded again: blueprint | 10 layer (default x10); 1 too much (WeaponRack_LOD2) |
| WeaponRack | all still standing: built<br>save loaded again: built | 1 too much (WeaponRack_LOD2) |
| WeaponRack | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 78 too much (default x70, WeaponRack_LOD2 x8); 1 size (default) |
| WorkBench | all still standing: blueprint<br>save loaded again: blueprint | 3 layer (Half_Log_02_low x3); 1 too much (WorkBench_LOD2) |
| WorkBench | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (); 1 too much (WorkBench_LOD2) |
| Zipline | all still standing: blueprint<br>save loaded again: blueprint | 10 too much (Log_Main_low x8, rope, rope_lever1); 3 moved (Log_Main_low x2, rope_lever1); 3 layer (Log_Main_low x2, rope_lever1); 2 missing (Log_Main_low x2) |
| Zipline | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 11 layer (Log_Main_low x10, rope) |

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

The same: none.

Nothing on it changed when it was used (try by hand): ArmorMannequin, Coffin, Cross, Decoration_deerSkin, DryingRackLite, ExplosiveHolder, FirePlace, GardenEx, LogCabinMed, MomEffigy, RaftOarEx, RockSidePlatform, RockThrower, Shelter, Signal, SkullLight, SnackHolder, Staircase, TVeffigy, TableSmall, TimmyEffigy, TimmyEffigySitting, TreeHouse, TreeHouseAnchor, TreeHouseChatelAnchor, TreePlatformAnchor, UndergroundGardenEx, Walkway, Wall, WallDoorway, WallWindow, Wardrobe, WeaponRack, WorkBench, Zipline.
