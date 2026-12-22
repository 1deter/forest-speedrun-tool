# PC tester-2, 2026-12-22 02:24 UTC on

Game copy 2 (C:\ForestCopies\2), slot 4, Dev build of PR 103 + 108 with main merged (local merge, not pushed). Bridge only, no real input.
Live tests used a throwaway probe DLL loaded into the running game (`tools/`), no plugin code changed.

## T-0979 the ghost as the player's own model: possible, all of it proven live

`ArmsReplica` already builds the right body. Three things hide the rest:

| What | Cause (live) | What showed it |
|---|---|---|
| Head | The live player HAS a head (`player_BASE/clothingParent/char_head1_geo`, 1,827 vertices, enabled). It is on layer 27, which the view camera's mask leaves out (mask -134218017: layers 5, 8 and 27 off) | the copy's 9 renderers on masked layers moved to layer 18: head there (`figure-head.jpg`) |
| Hair, beard | `char_HairStyle1`, `char_Beard` are `ShadowsOnly` on the live player | `shadowCastingMode = On` on the copy (`figure-tints.jpg`, second picture) |
| Keep hidden | `char_head1_geoShadowOnly` is a second head for the shadow | leave it `ShadowsOnly`. `Plane_Axe` was `ShadowsOnly` too: only touch hair / beard by name or from `CoopPlayerVariations.Variations[n].Head / Hair`, not everything |

- game-notes *A copy of the player's body* says "headless": true for what the camera draws, not for the model. To correct there.
- **First person must not get this:** its camera sits 5 cm from the head joint. Head / hair shown only for the outside views.
- **Runs without the animation track:** a fresh copy with `Anim.speed = 1` and nothing played stands idle; with `overallSpeed` and `vSpeed` set it
  walks (1.1) and runs (2.2). Live values: `overallSpeed` = horizontal speed / 5.71 (6.4 m/s = 1.12, 12.8 = 2.24); `vSpeed` / `hSpeed` = forward /
  sideways, smoothed, negative backwards. So old runs can have a moving figure from path + yaw. Jump, crouch and swing without the track: not tried.
- **Tint** (`figure-tints.jpg`: as copied, with hair, running, tinted, see-through, lit see-through):
  - the game's own materials with `_Color`: works on all, after `SetPropertyBlock(null)` (the skin's colour comes from a property block); follows the light, so dark in a cave
  - `Sprites/Default` with the texture and alpha 0.45: unlit, visible in the dark, washed out
  - `Transparent/Diffuse`: works, nearly invisible in the dark
- **Cost:** 15-16 ms once (118 ms the very first time in a session), 0.22-0.23 ms a frame posed from the live animator, 10 renderers shown. No exceptions, live player unchanged.
- **Whose look:** the copy wears what the watching player wears. A run file holds no variation / clothes, so another runner's ghost has the viewer's face and clothes.
- The multiplayer prefab `player_net` (`PrefabDatabase.Instance.Prefabs[581]`) also has head, hair and 4 faces and is loaded in single player. Not needed.
- Whole body to the feet, standing and running, in daylight: `buildings-and-figure-day.jpg`.
- **See-through fails against the sky:** with `Sprites/Default` the part of the head above the horizon is not drawn, and buildings lose the part under water. The game's own materials with `_Color` do not have this.
- NOT CHECKED: the figure inside a real replay, two ghosts at once.

## T-0980 buildings as the game's own models: works for 106 of 129 kinds

- `Prefabs.Instance.Constructions._blueprints`: 129 kinds. `_builtPrefab` copied under an inactive holder, stripped with `ArmsReplica.Strip`, then shown: 0 components left on
  every one; the 14 kinds put in view had nothing on a layer the camera skips. 0.2-3.4 ms each (Church, 369 meshes: 2.3-3.4). All kinds: `blueprints.txt`.
- Pictures: `buildings-and-figure-day.jpg` (as built, see-through, tinted with `_Color`), `buildings-more.jpg` (gazebo and bed tinted, church as built).
- The model hangs from the prefab's own origin, which the game sets to the blueprint's place and rotation (`Craft_Structure.Build`): the `b|` line has both.
- **No model, 23 kinds** (keep the box for these):
  - 10 without a built prefab: Foundation, PlatformBridge, Roof, RoofOLD, FloorHole, WallDefensiveReinforcement, 4 Swap_ kinds
  - 13 whose prefab holds no mesh, most with an Architect script that draws them from placed points: WallEx, WallExH, WallSmall, WallDefensive, WallDefensiveGate, Floor, Stairs,
    Dock, Coaster, RockPathEx, StickFence, RockFence, BoneFence. The recording holds their box, not the points.
- Tint: `_Color` on copies of the game's materials. See-through has the sky / water fault above.
- NOT CHECKED: a building recorded in a real run and drawn in its replay at the recorded place (no recording on the copy); kinds with an Architect script and
  meshes too (LogCabin, Platform, Crane, Zipline ...) may show their fixed part only.

## T-0975 the world around the ghost: riding along does NOT load caves by itself

The player was moved along a path (kinematic body, `MovePosition` each physics step), everything that changed was logged (`rides.txt`).

| Ride | Result |
|---|---|
| Through Cave 5's door, in and out, 6.5 m/s | cave state stays False, no cave scene loads, surface scenes stay |
| Down and up the Geese Lake swim entrance, 9 m/s | the same |
| Down and up the sinkhole at (171, 48.7), 15 m/s | the same |
| Cave 5's door with `SendMessage("InACave")` to the player on the way | cave True at once, all 16 cave scenes in within 0.4 s, surface scenes out, then one frame of 421 ms (likely the game's known sweep on a cave entry) |
| Back out with `NotInACave` | cave scenes out, surface back within 0.3 s, no long frame logged |

- The two Cave 5 entrances have `CaveTriggers.IsEntryControlled` True. That fits "the door waits for the player's own entry", but it is not proven as the cause: the sinkhole's is
  False and it did not fire either. A moving, non-kinematic player was not tried.
- **So the replay likely has to switch the cave state itself** at the recorded time. Whether today's recording says when (an event or the state track) was not looked up.
- `SendMessage` alone may not set `ActiveAreaInfo`'s cave number. Not looked at.
- Health 100 before and after every ride, with GodMode on, so damage on the way is NOT CHECKED. Also not checked: the endgame's load trigger, enemies, sounds, a camera flown apart from the player.

## Not started
- T-0974 (WATCH at the title). Known: the pc-2026-12-20e notes reproduced it. T-0975's "reload the spot's start, then play" was not tried either.
- T-1055 sounds. Read from IL only: the calls go through `FMOD_StudioSystem.PlayOneShot(path, position)`; `PlayTaskCompleted` = `TaskCompletedEvent`, `PlayTaskAvailable` = `PencilTickEvent`
  (both at `SfxPlayer`), `PlayTwinkle` = `TwinkleEvent` (at `SfxGUI`). `PlayEvent` reads the current view first, so it may be silent with a menu open: check that live.
- **PRs 103 + 108: no qa step checked and no e2e run on this build** (all journeys but runmode are owed). The build itself loaded and ran for about 10 minutes with no error line.

## For the next tester
- Merge mdd9px + main: conflicts in docs/log-lines.md, docs/tasks.md, tasks/tasks.jsonl only. Take the branch's side for the last two and **main's** docs/log-lines.md, then
  `python scripts/log-catalogue.py`: the commit hook passes (this is the fix for the refusal in the last handover).
- Probe DLLs: `Assembly.LoadFrom` over the bridge works in the running game. Clear `_modules[bridge]._probe._allTypes` and `_typeCache` after it, and give every build a new assembly and class name
  (`tools/ldb.sh`, `ldr.sh`, `ld.sh`; they expect `bprobe/`, `rprobe/`, `probe/` beside `t/`, each with Probe.csproj + build.sh).
- `surf.py x z yaw` puts the player on the surface; (1150, 560) is an open beach. A long bridge reply is cut at 250 characters: write to a file.
- `load.py` and `b.py` drive copy 2 only (`b.py` sets it); `quick.py` alone needs `QGAME=2`, or it drives the main install.

## State left
- Stopped at the 250k context cap. Game 2 closed, lock `game-2` free, `game-copy.py off` run in objective-curran-f22525. The copy holds PR 103 + 108's Dev build. STOP SOON was not met.
- Slot files equal their hashes from the start; the only difference is `Slot1.e2e-backup`, not mine, which went away while I ran. The copy's config file is put back.
- My test shots are still in the copy's bridge folder (a*, c*, e*, f*, g*, gp*, h0, r*.png); some replaced older shots of the same name (those are in config-before-t7).
- Backups made here: C:\ForestCopies\saves-backup-t7-start, C:\ForestCopies\t2\config-before-t7.
