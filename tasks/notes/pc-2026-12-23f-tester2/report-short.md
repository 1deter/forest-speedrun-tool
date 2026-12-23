# Every blueprint, run against replay

2026-12-23 16:05, 0.24.495. 9 kinds, 0 the same in every look, 7 differ, 2 not built.

Run of 01:13.818 s, file ?. Reading every building's meshes: 17 buildings, 4263 meshes; find 0.224 ms (worst 0.287), read 0.274 ms (worst 0.368) = 0.064 us a mesh, 100 meshes 0.006 ms; garbage 0 bytes a round (-6)

| Blueprint | Seen | Differences |
|---|---|---|
| Bed | all still standing: blueprint<br>save loaded again: blueprint | 21 layer (default x21); 1 too much (BedBuild_LOD2) |
| Bed | all still standing: built<br>save loaded again: built | 1 too much (BedBuild_LOD2) |
| Bed | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 3 missing (default x2, ); 1 too much (BedBuild_LOD2) |
| FireStand | all still standing: blueprint<br>save loaded again: blueprint | 26 too much (default x19, Stick_01 x5, FireStandBuilt_ProxyMesh_LOD3, ...); 7 layer (polySurface1_002 x3, default x3, polySurface1) |
| FireStand | all still standing: built<br>save loaded again: built | 2 too much (FireStandBuilt_ProxyMesh_LOD3, FireStandBuilt_ProxyMesh_LOD2) |
| FireStand | all still standing: used<br>save loaded again: used | 884 too much (default x586, Stick_01 x134, polySurface1_002 x81, ...); 22 layer (default x16, Stick_01 x5, polySurface1_002); 5 moved (default x4, Stick_01); 3 size (default x2, Stick_01); 3 missing (WoodbitsModel, ShelterCollapseDust(Clone), polySurface1); 1 turned (default) |
| FireStand | all still standing: after<br>save loaded again: after | 883 too much (default x585, Stick_01 x134, polySurface1_002 x81, ...); 21 layer (default x15, Stick_01 x5, polySurface1_002); 5 size (default x4, Stick_01); 3 moved (default x2, Stick_01); 3 missing (WoodbitsModel, ShelterCollapseDust(Clone), polySurface1) |
| Floor | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 7 material (Half_Log_01_low x3, Half_Log_02_low x2, Half_Log_03_low x2); 7 layer (Half_Log_01_low x3, Half_Log_02_low x2, Half_Log_03_low x2) |
| LogHolder | all still standing: blueprint<br>save loaded again: blueprint | 17 too much (default x16, LogHolder_LOD2); 16 missing (polySurface1 x16) |
| LogHolder | all still standing: built<br>save loaded again: built | 1 too much (LogHolder_LOD2) |
| LogHolder | all still standing: used<br>all still standing: after | 3 missing ( x2, Log_Main_low); 1 moved (default); 1 too much (LogHolder_LOD2) |
| LogHolder | save loaded again: used<br>save loaded again: after | 3 missing ( x2, Log_Main_low); 1 too much (LogHolder_LOD2) |
| LogHolderLarge | all still standing: blueprint<br>after a jump back: blueprint | 27 too much (polySurface1 x26, Log_Main_low); 26 layer (polySurface1 x26) |
| LogHolderLarge | all still standing: built<br>all still standing: before<br>after a jump back: built<br>after a jump back: before | 27 too much (polySurface1 x26, Log_Main_low) |
| LogHolderLarge | all still standing: used<br>all still standing: after<br>after a jump back: used<br>after a jump back: after | 489 too much (polySurface1 x489) |
| LogHolderLarge | save loaded again: blueprint | 26 layer (polySurface1 x26) |
| LogHolderLarge | save loaded again: used<br>save loaded again: after | 463 too much (polySurface1 x463); 1 missing (Log_Main_low) |
| Swap_Floor | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 7 material (Half_Log_01_low x3, Half_Log_03_low x3, Half_Log_02_low); 7 layer (Half_Log_01_low x3, Half_Log_03_low x3, Half_Log_02_low) |
| Swap_Floor | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 7 material (Half_Log_03_low x3, Half_Log_01_low x3, Half_Log_02_low); 7 layer (Half_Log_03_low x3, Half_Log_01_low x3, Half_Log_02_low) |
| WallExH | all still standing: blueprint<br>save loaded again: blueprint | 5 moved (Log_Main_low x5); 5 layer (Log_Main_low x5) |
| WallExH | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 5 layer (Log_Main_low x5) |

| Not built or not looked at | Why |
|---|---|
| FloorHole | nothing stands there: nothing left to finish |
| WallEx | nothing stands there: nothing left to finish |

The same: none.

Nothing on it changed when it was used (try by hand): Floor, Swap_Floor, WallExH.
