# F. Sound (IL)

## 1. Is there one place every sound goes through?

**Yes: `FMOD.Studio.EventInstance.start()`** (public instance method, in
`Assembly-CSharp-firstpass.dll`, returns `FMOD.RESULT`). Every FMOD sound in
C#, one-shot or loop, starts there.

- Its body is one native call, so Mono may inline it into callers and a
  Harmony patch could then miss some. **Not proved**: check live that a patch
  sees footsteps, a swing and an emitter.
- At that call the event path is `getDescription(out d)` then
  `d.getPath(out s)`. That makes a string each time, so cache by event
  (`EventDescription` is a new object on each `getDescription`).
- The place is `get3DAttributes(out a)`. The one-shot helper, footsteps,
  landings, animation events and emitters all set it before `start()`. Not
  checked for each of the other callers.
- Whether it loops: `d.isOneshot(out b)`.
- Music and mixer snapshots (`event:/music/...`, `snapshot:/...`) also pass
  here and must be left out by path.

The next level up is several ways, not one:

| Way in | Call sites | Sees |
|---|---|---|
| `FMODCommon.PlayOneshot` / `PlayOneshotNetworked` (static) | 119 lines in 53 files, 49 of them the networked one | path, place, parameters |
| `FMOD_StudioSystem.instance.PlayOneShot(string, Vector3, delegate)` | 22 lines in 14 files, incl. `FMODCommon` and `PlayerSfx.PlayEvent` | path, place |
| `FMOD_StudioSystem.instance.GetEvent(string)`, started by the caller | 44 lines in 22 files, incl. footsteps, landings, splash, fire loops | path only |
| `FMOD_AnimationEventHandler.playFMODEvent(string)` | animation clips (not countable in IL) | path; place = `eventTransform` |
| `enemyAnimEvents` (own `createInstance`) | animation clips | path, place, `type`, `actor` |
| `FMOD_StudioEventEmitter.StartEvent` / `Play` | components on prefabs (not countable in IL) | `path`, its own transform |

The first two rows meet in one private method,
`FMOD_StudioSystem.PlayOneShot(string, Vector3, float, delegate)`. Patching
that one gives path and place as plain arguments, with no FMOD queries, but
misses the other four rows: **the player's footsteps and landings, the
animation-event sounds, the cannibals', and every emitter** (blast, fuse,
fires).

**Culling:** `PlayOneShot` returns null without playing when the event is 3D
and the place is further from the listener than its maximum distance + 20 m
(`ShouldBeCulled`, public). A recording at `start()` only holds what was in
earshot of the runner. Playing back through `PlayOneShot` applies the same
test for the viewer.

**Playing one back:** `FMODCommon.PlayOneshot(string path, Vector3 position,
params object[] nameValuePairs)` is public and static, sets the `time`
parameter itself, starts and releases. In single player nothing is sent.

Some third-party code uses Unity's `AudioSource` (175 lines, 38 files; not
looked through), which never reaches FMOD.

## 2. Loops: start, stop, parameters

| Sound | Where | Parameters |
|---|---|---|
| Emitters (fires, fuse, water, anything on a prefab) | `FMOD_StudioEventEmitter`: starts on enable (`startEventOnAwake`), stops in `OnDisable`; follows its transform | `time`, `wind` each frame; `SetVolume` |
| Burning weapon | emitter on `_weaponFire` (see `lights.md`) | `SetVolume` = the flame's scale |
| Burning cannibal / animal | `EnemyHealth` / `animalHealth` `StartOnFireEvent`, `StopOnFireEvent` | `HealthPercentage`; enemies: only a doused creepy starts it (`enemies.md` A12) |
| Dying (low health) | `PlayerStats.DyingEventInstance`, started once at set-up and left running | `Health` |
| Rebreather, drowning | `PlayerStats` instances | depth |
| Under water | `WaterViz.UnderwaterInstance` | depth; `stop` = 1 ends it |
| Sliding things | `PhysicsSfx.slideEventInstance` | `speed`; `stop` = 1 |
| Zip line, glider, turtle sled, crane, camcorder | `PlayerSfx.Set...Loop` / `PlayCamcorderLoop` | zip line and glider: speed squared / 2500; sled: speed, air, snow |
| Worm | `wormSingleController.wormLoopInstance` | not read |

Not found in code by name: a chainsaw loop (expect an emitter or an
animation event).

## 3. The events asked for

A path in quotes is in code or a constructor default. The rest are public
string fields on `PlayerSfx` (`LocalPlayer.Sfx`); read the values live.

| Sound | Where |
|---|---|
| Fuse, blast | emitters on the prefabs, path is data |
| Skinning | no call by path in the skinning code found so far; part B will settle it |
| Book opens | no `PlayerSfx` method for it; expect an animation event |
| Page turned | `PageTurnEvent`, by `PlayTurnPage()` (from `SelectPageNumber`, `StoryCluesFolder`) |
| Inventory opens / closes | `OpenInventoryEvent` / `CloseInventoryEvent`, by `PlayOpenInventory()` / `PlayCloseInventory()`; also the loop `snapshot:/inventory` (`CraftingCog`) |
| Footstep | `FirstPersonHeadBob.FixedUpdate`: `event:/player/foots/foot_<surface>` with `depth`, `speed`, `gore`. Never passes `PlayOneShot` |
| Landing | same method, `event:/player/foots/foot_jump_<surface>` |
| Swing | `animEventsManager`, from animation events: `fireStickSwooshEvent` when the weapon burns, else the item's entry in `eventsByItemIdCache` |
| Hit | `weaponInfo` fields: `treeHitEvent`, `fleshHitEvent`, `animalHitEvent`, `rockHitEvent`, `dirtHitEvent`, `planeHitEvent`, ... |
| Throw | `PlayerSfx.ThrowEvent`, by `PlayThrow()` |

`PlayerSfx.PlayEvent` plays nothing when `LocalPlayer.CurrentView` is 0 or
less.
