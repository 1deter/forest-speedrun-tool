# Every blueprint, run against replay

2026-12-23 20:13, 0.24.497. 23 kinds, 8 the same in every look, 15 differ, 0 not built.

Run of 03:07.092 s, file 57 KB (20261223_201329_187.092.run.fpk). Reading every building's meshes: 25 buildings, 4976 meshes; find 0.222 ms (worst 0.265), read 0.259 ms (worst 0.284) = 0.052 us a mesh, 100 meshes 0.005 ms; garbage 81 bytes a round (0)

The recorder in the run: 32 buildings, 754 meshes; 5226 readings, 0.080 ms each, worst 0.437 ms, 0 over 0.5 ms; sweep 50 m

| Line | How many | KB as text | KB packed by itself |
|---|---|---|---|
| nk | 1446 | 98 | 11.8 |
| af | 1090 | 36 | 4.9 |
| us | 463 | 22 | 4.4 |
| s | 5234 | 202 | 4.0 |
| ak | 947 | 62 | 3.6 |
| l | 5233 | 125 | 3.2 |
| wk | 359 | 22 | 2.6 |
| xp | 246 | 13 | 2.0 |
| u | 1168 | 17 | 1.7 |
| i | 1 | 2 | 1.6 |
| v | 876 | 532 | 1.5 |
| xk | 167 | 11 | 1.4 |
| nt | 60 | 5 | 1.2 |
| uw | 153 | 3 | 1.1 |

| Blueprint | Seen | Differences |
|---|---|---|
| Bed | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Stick_02) |
| CeilingSkullLight | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (Light) |
| Decoration_BoneChandelier | all still standing: built<br>save loaded again: built<br>after a jump back: built | 1 missing (Light) |
| Decoration_StickFrame | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Ground Sub 3) |
| Decoration_Trophy | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 missing (, Ground Sub) |
| Decoration_deerSkin | all still standing: blueprint<br>save loaded again: blueprint | 2 missing (Ground Sub 2, Leaves 3 PS 4x4 Collider Spawn) |
| Decoration_deerSkin | all still standing: built<br>all still standing: after<br>save loaded again: built<br>save loaded again: after | 1 missing (Ground Sub) |
| Decoration_deerSkin | all still standing: used<br>save loaded again: used | 2 missing (Leaves 3 PS 4x4 Collider Spawn, Ground Sub) |
| Decoration_rabbitSkin | all still standing: built<br>save loaded again: built | 1 missing (ParticleLeaves) |
| Garden | all still standing: built<br>save loaded again: built | 1 moved (RedBushCut_01) |
| Garden | all still standing: used<br>save loaded again: used | 1 moved (RedBushCut_02) |
| Garden | save loaded again: blueprint | 1 missing (RedBushHigh) |
| GardenEx | all still standing: built<br>all still standing: used<br>save loaded again: built<br>save loaded again: used | 1 missing (Ground Sub 2) |
| GardenEx | all still standing: after<br>save loaded again: after | 2 missing (Ground Sub 2, Ground Sub) |
| HangGlider | all still standing: built<br>save loaded again: built | 2 moved (RedBushCut_03, RedBushCut_02); 1 missing () |
| HangGlider | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| HangGlider | save loaded again: blueprint | 1 missing (RedBushHigh) |
| LogSled | all still standing: built<br>save loaded again: built | 1 moved (RedBushCut_01); 1 missing () |
| LogSled | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| LogSled | save loaded again: blueprint | 1 missing (RedBushHigh) |
| RaftEx | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 14 turned (default x14) |
| RaftEx | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 14 turned (default x14); 1 missing () |
| RockPathEx | all still standing: blueprint<br>save loaded again: blueprint<br>after a jump back: blueprint | 1 missing (Leaves 3 PS 4x4 Collider Spawn) |
| RockPathEx | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 2 missing (, Ground Sub 2) |
| Zipline | all still standing: built<br>save loaded again: built | 1 missing (char_crow) |
| ZiplineTree | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing () |

| The replay left it otherwise | |
|---|---|
| Garden | 1 too much (charBird_redBird) |
| HangGlider | 2 moved (char_tortoise_GEO, Quad) |

The same: Decoration_BoneFrame, Decoration_GroundWeaponHolder, Decoration_WallPlantPot, Decoration_WallWeaponHolder, Decoration_skull, Swap_WeaponHolderDecoration, UndergroundGardenEx, WeaponRack.

Nothing on it changed when it was used (try by hand): CeilingSkullLight, Decoration_BoneFrame, Decoration_GroundWeaponHolder, Decoration_Trophy, Decoration_WallPlantPot, GardenEx, UndergroundGardenEx, WeaponRack, ZiplineTree.
