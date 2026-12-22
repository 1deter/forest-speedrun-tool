# PC tester-2, 2026-12-22 01:38 UTC on

Game copy 2 (C:\ForestCopies\2), slot 4, Dev build of main c5e0959d (v0.24.487).

## A. Underground view (reads; no code changed)

**Getting there:** Labskip spot s-82bcc808d1c3 has no start state in the copy (sends off), so `go` drops the player through the floor: its floor
is in `endgame_streaming`. Way in: `tp 53.92 -386 1319.06 289`, `EndgameLoader.EnsureLoaded "caves no, endgame yes | scenes: ForestMain_v08,
endgame_streaming"`, wait 6 s, `go`. The lab's areas are then not "entered" (its walls and lamps not drawn), so the picture differs from a runner's.

### Colliders (within 60 m, Triggers off, Skip bigger than off): 63, of them 21 over 20 m (`a-colliders-60m.txt`)
| What | Path (scene endgame_streaming) | Layer, type | Count |
|---|---|---|---|
| Cave rock | `Sections/EndgameCaves/Cave_Final_Collision/Collision` | 17 Cave (7) and 13 (28), MeshCollider, mesh `default`, not convex | 35 |
| Invisible lab part | `Sections/HellCorridor/Collision/Collision`, `Collision (1)`, `Collision (2)` | 25 Blocker, BoxCollider | 13 |
| Cave ground | `.../Cave_Final_Streaming/CaveFinal_Ground/CF_Ground` | 13, MeshCollider, 481 m | 1 |

- They are **many colliders with the same name, "Collision"**, on different paths and layers. LARGEST DRAWN has one row per name, `Collision 197 m`,
  and its HIDE hides every name containing it: 63 -> 13, rock and lab part together. That is the author's finding.
- `Cave_Final_Collision/` in HIDDEN (a path needs the `/`) hides the rock and keeps the lab: 63 -> 28 (`a-filter.jpg`: all, by name, by path).
  Without the slash it matches nothing.
- `EndCollision` (ForestMain_v08) is not what is drawn here. It holds 12 rooms (children): ArtifactRoom 78, BabyRoom 46, LabCorridor 11,
  MeetingRooms 110, Observation1 55, Observation2 64, OfficeA 75, OfficeB 68, BossRoom 120, kidsCorridor 16, StairCase 1, StorageRoom 1.
  None of its colliders is within 60 m of the spot.

### The black boxes: two groups of light-blocking meshes, no collider
| Group | Scene | Meshes | Look |
|---|---|---|---|
| `Cave_Blockers/*` (root) | CaveProps_Streaming | 12, one per cave: Cave1..7_Blocking, Cave_HC_, CaveSnow_, CaveJunk_Blocking, CaveWest_, CaveEast_Blocker | layer 17, material `black`, Legacy Shaders/Diffuse, (0,0,0), shadows TwoSided, always on; 67-1520 m |
| `Sections/EndGame_Blocking/*` | endgame_streaming | 6: EndGameCave Entrance / Artifact / BabyRoom / Office / Boss `Cosy_01`, `EndGameCaveCrawlspaceCosy` | layer 17; read: Crawlspace `black`, TwoSided; Office `CaveGroundAltWet`, shadows On, 151 m |

- Components: MeshFilter + MeshRenderer only, parent only a Transform. Exception: `Cave5_Blocking` also has `CaveBlockingMask`.
- A second, inactive `Caves/Cave_Blockers` is in ForestMain_v08.
- **Who toggles them (IL):** `CaveBlockingMask.Update` sets its own renderer's `enabled` = `LocalPlayer.IsInCaves` every frame (Cave 5 only).
  Nothing in Assembly-CSharp names the others; they come with `StreamCaveIn` loading `CaveProps_Streaming`.
  The cave-mouth walls (`caveEntranceManager`, game-notes *The black walls*) are another thing.
- **Proof, same pose, time frozen** (picture noise 0.05-0.47): lab from outside, mean change 58.7 hidden, 59.5 ShadowsOnly; Cave 6 from outside 81.4
  and 85.1. The black slabs go and the cave rock is visible (`a-lab-outside.jpg`, `a-cave6.jpg`).
- `enabled = false` leaves Cave 5's box (the class above turns it on again). **`shadowCastingMode = ShadowsOnly` hides that one too.**
- **Light inside Cave 6** (player's view, daylight, sun 36 deg): change 0.44 hidden, 0.45 ShadowsOnly, noise 0.43: none seen. One place, one
  quality level (Ultra Low, shadows 60 m); other caves and higher shadow settings not checked. ShadowsOnly keeps the shadow in any case.
- After the change put each mesh's own mode back: they are not all TwoSided.
- Not proved: that these are the exact boxes the author saw. They are the only large black meshes found at both places.
