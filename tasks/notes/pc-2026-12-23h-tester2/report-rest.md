# Every blueprint, run against replay

2026-12-23 18:44, 0.24.496. 50 kinds, 16 the same in every look, 30 differ, 4 not built.

Run of 06:49.742 s, file 197 KB (20261223_184431_409.742.run.fpk). Reading every building's meshes: 41 buildings, 5340 meshes; find 0.312 ms (worst 0.432), read 0.287 ms (worst 0.426) = 0.054 us a mesh, 100 meshes 0.005 ms; garbage 0 bytes a round (-1)

The recorder in the run: 55 buildings, 1167 meshes; 11374 readings, 0.121 ms each, worst 0.436 ms, 0 over 0.5 ms; sweep 50 m

| Blueprint | Seen | Differences |
|---|---|---|
| ArrowBasket | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing ( x2) |
| ArrowBasket | save loaded again: blueprint | 1 missing (RedBushHigh) |
| BoneChair | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| CeilingSkullLight | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 missing (Ground Sub, Light); 1 too much (SkullLamp_LOD2) |
| Chair | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| ClimbingRope | all still standing: built<br>save loaded again: built | 1 missing () |
| ClimbingRope | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing ( x2) |
| Decoration_BoneChandelier | all still standing: built<br>save loaded again: built | 1 missing (Light) |
| Decoration_BoneFrame | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Ground Sub 3) |
| Decoration_StickFrame | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing (Ground Sub 2) |
| Decoration_Trophy | all still standing: built<br>save loaded again: built | 1 missing () |
| Decoration_Trophy | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 3 missing (Stick_02 x2, ) |
| Decoration_WallPlantPot | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after<br>after a jump back: blueprint<br>after a jump back: built<br>after a jump back: used<br>after a jump back: after | 2 missing (Quad, char_female_mutant_mesh) |
| Decoration_WallWeaponHolder | all still standing: built<br>save loaded again: built<br>after a jump back: built | 2 missing (Leaves 3 PS 4x4 Collider Spawn, Ground Sub) |
| Decoration_WallWeaponHolder | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after<br>after a jump back: used<br>after a jump back: after | 3 missing (Ground Sub 2, Leaves 3 PS 4x4 Collider Spawn, Ground Sub) |
| Decoration_skull | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 too much (DecorationSkull_LOD2) |
| Dock | all still standing: blueprint<br>save loaded again: blueprint | 5 missing (props2, char_male_mutant_mesh1, char_beltHat_buckles_LOD1, ...) |
| Dock | all still standing: built<br>all still standing: used<br>save loaded again: built<br>save loaded again: used | 1 moved (RedBushCut_03) |
| DryingRackLite | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 3 missing (default x2, ) |
| FireStand | all still standing: used<br>save loaded again: used | 15 layer (default x10, Stick_01 x4, polySurface1_002); 5 turned (default x4, Stick_01); 5 missing (default x2, WoodbitsModel, ShelterCollapseDust(Clone), ...); 2 size (Stick_01, default); 2 moved (default x2); 2 too much (FireStandBuilt_ProxyMesh_LOD2, polySurface1) |
| FireStand | all still standing: after<br>save loaded again: after | 14 layer (default x9, Stick_01 x4, polySurface1_002); 4 missing (WoodbitsModel, ShelterCollapseDust(Clone), default, ...); 2 size (Stick_01, default); 2 turned (default x2); 2 too much (FireStandBuilt_ProxyMesh_LOD2, polySurface1); 1 moved (default) |
| Foundation | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| LogSled | all still standing: built<br>save loaded again: built | 2 too much (default, logSled_geo1); 1 moved (logSled_geo1) |
| LogSled | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 2 missing ( x2); 2 too much (default, logSled_geo1); 1 moved (logSled_geo1) |
| RockFence | all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 2 missing (Ground Sub x2) |
| RockPathEx | all still standing: built<br>save loaded again: built<br>after a jump back: built | 8 missing (default x8); 8 too much (default x8) |
| RockPathEx | all still standing: used<br>save loaded again: used<br>after a jump back: used | 9 missing (default x8, ); 8 too much (default x8) |
| RockPathEx | all still standing: after<br>save loaded again: after<br>after a jump back: after | 10 missing (default x8, , Ground Sub 2); 8 too much (default x8) |
| RoofOLD | all still standing: blueprint<br>save loaded again: blueprint | 1 missing (ParticleLeaves) |
| RoofOLD | all still standing: built<br>save loaded again: built | 4 missing ( x2, Ground Sub, ParticleLeaves); 1 turned (polySurface1); 1 moved (polySurface1) |
| RoofOLD | all still standing: used<br>save loaded again: used | 5 missing ( x3, Stick_02, Ground Sub); 1 turned (polySurface1) |
| RoofOLD | all still standing: after<br>save loaded again: after | 6 missing ( x3, Stick_02, Ground Sub, ...); 1 turned (polySurface1) |
| StickFence | all still standing: blueprint<br>all still standing: built<br>save loaded again: blueprint<br>save loaded again: built | 1 missing (charBird_redBird) |
| StickFence | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (polySurface1) |
| Swap_AnimalTrap | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (polySurface1) |
| TrapRope | all still standing: blueprint<br>after a jump back: blueprint | 2 missing (Quad, char_tortoise_GEO) |
| TrapRope | all still standing: built<br>save loaded again: built<br>after a jump back: built | 3 missing (rope, Quad, char_tortoise_GEO); 1 moved (rope); 1 too much (rope) |
| TrapRope | all still standing: used<br>save loaded again: used<br>after a jump back: used | 4 moved (RedBushCut_03, RedBushCut_01, noose_tight2, ...); 4 missing (rope, , Quad, ...); 1 too much (rope) |
| TrapRope | all still standing: after<br>save loaded again: after<br>after a jump back: after | 4 missing (rope, , Quad, ...); 2 moved (noose_tight2, rope); 1 too much (rope) |
| TrapRope | save loaded again: blueprint | 3 missing (Quad, char_tortoise_GEO, RedBushHigh) |
| TreeSapCollector | all still standing: blueprint<br>all still standing: built<br>all still standing: used<br>all still standing: after<br>save loaded again: blueprint<br>save loaded again: built<br>save loaded again: used<br>save loaded again: after | 8 missing (Quad, char_leaderProp_Limbs_Holder, props3, ...) |
| WallDefensive | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| WallDefensiveGate | all still standing: blueprint<br>save loaded again: blueprint | 1 missing (Leaves 3 PS 4x4 Collider Spawn) |
| WallDefensiveGate | all still standing: used<br>save loaded again: used | 3 missing ( x2, Leaves 3 PS 4x4 Collider Spawn) |
| WallDefensiveGate | all still standing: after<br>save loaded again: after | 4 missing ( x2, Ground Sub 3, Leaves 3 PS 4x4 Collider Spawn) |
| WallEx | all still standing: built<br>save loaded again: built | 5 moved (BushEightCut4, BushEightCut5, BushEightCut2, ...); 1 missing (Ground Sub) |
| WallEx | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing (Ground Sub) |
| WallExH | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 1 missing () |
| WallSmall | all still standing: blueprint<br>save loaded again: blueprint | 5 missing (props2, char_male_mutant_mesh1, char_beltHat_buckles_LOD1, ...) |
| WallSmall | all still standing: built<br>all still standing: after<br>save loaded again: built<br>save loaded again: after | 7 missing (Ground Sub 2, Quad, props2, ...) |
| WallSmall | all still standing: used<br>save loaded again: used | 8 missing (WoodHitPSPooled(Clone)001, Ground Sub 2, Quad, ...) |
| ZiplineTree | all still standing: blueprint<br>save loaded again: blueprint | 4 too much (polySurface1 x2, rope, rope_lever1); 1 moved (rope_lever1); 1 layer (rope_lever1); 1 missing (polySurface1) |
| ZiplineTree | all still standing: built<br>save loaded again: built | 1 missing () |
| ZiplineTree | all still standing: used<br>all still standing: after<br>save loaded again: used<br>save loaded again: after | 3 missing ( x2, Stick_02) |

| Not built or not looked at | Why |
|---|---|
| DryingRack | nothing stands there: nothing to aim; placed Ghost_DryingRack(Clone) at 373.86,-985.67; nothing left to finish |
| FloorHole | nothing stands there: nothing to aim; placed Ghost_Ex_FloorHoleCutter(Clone) at 608.01,-567.36; nothing left to finish |
| PlatformBridge | FAIL Ghost_Ex_Bridge(Clone) NullReferenceException Object reference not set to an instance of an object; built |
| WallDefensiveReinforcement | FAIL Ghost_Ex_WallDefensiveChunkReinforcement(Clone) NullReferenceException Object reference not set to an instance of an object; built |

| The replay left it otherwise | |
|---|---|
| Floor | 1 missing (char_female_mutant_mesh_low) |
| TrapRope | 4 too much (, Feather1, charBird_birdLow, ...); 3 moved (polySurface3, rope, noose_tight2) |

The same: BoneBasket, BoneFence, Coaster, Decoration_GroundWeaponHolder, Decoration_deerSkin, Decoration_rabbitSkin, EffigyEx, Floor, MomEffigySitting, Roof, Stairs, StickMarker, Swap_Floor, Swap_Platform, Swap_WeaponHolderDecoration, TimmyEffigySitting.

Nothing on it changed when it was used (try by hand): BoneFence, CeilingSkullLight, Coaster, Decoration_BoneChandelier, Decoration_GroundWeaponHolder, Decoration_StickFrame, Decoration_deerSkin, Decoration_rabbitSkin, Decoration_skull, EffigyEx, Floor, Foundation, Roof, Stairs, StickMarker, Swap_Floor, Swap_Platform, Swap_WeaponHolderDecoration, TimmyEffigySitting.
