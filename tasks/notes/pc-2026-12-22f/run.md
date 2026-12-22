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

## B. PR 106 (fl7u0t): SKIPPED, not tested
Merging main conflicts in `src/Modules/PracticeRunModule.Site.cs` (besides docs / tasks). Needs main merged in by its author.

## Left, in order (stopped at the 250k context cap)
1. PR 101 (dcydgl): main merges with docs / tasks conflicts only. Steps in the PR body. Then e2e without runmode.
2. PR 108 (mdd9px, holds 103's commits): docs / tasks conflicts only. Steps in the PR body; 1024x768 is tester-1's; its runmode journey too.
3. T-0974, T-0975, T-0979, T-0980: nothing read yet. T-1055 is not in main's task file: look on the open branches.
4. The console question. IL read again, not tried live: `Awake` destroys the component when `Cheats.DebugConsole` is off; `_checkDay` reads only the
   static `Clock.Day`; `_caveLight` ("on" / "off") uses only `LocalPlayer.Transform` and its own `_caveLightGo`. Over the bridge: a new GameObject,
   `SetActive false`, `AddComponent` DebugConsole, call both, look at the log and the picture, destroy both objects.

## How to drive it
- `tools/` (copy to the scratchpad): as in ../pc-2026-12-22e/run.md; new `blk.py`, `proof.py` (arguments in their first lines).
- The session's `forest` MCP tools drive tester-1's game: never use them. `f.py` (8qobng's tools) uses `--call`.
- `powershell -File scripts/deploy.ps1` is refused (script policy) from the Bash tool; the PowerShell tool was not tried.
- Handles age out after a listing of thousands: address by path, or use `RenderProbe.MainCamDraws root=<root> 200` (logs paths).
- STOP SOON was not met.

## State left
- e2e on main c5e0959d (without runmode): PASS, 6 of 6 journeys.
- Game 2 closed, lock `game-2` free, `game-copy.py off` run in goofy-ishizaka-abba03. All 43 save files equal their hashes from the start.
- Config as found; my capture `t2-lab` and the runs folder of the Labskip spot removed. The copy still holds main's Dev build.
- Backups made here: C:\ForestCopies\saves-backup-t4-start, C:\ForestCopies\t2\config-before-t4.
