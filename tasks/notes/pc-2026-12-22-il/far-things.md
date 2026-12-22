# Far things: which position the game uses (IL)

For replays: the camera stands at the runner, the watcher's body elsewhere.
Read from the installed `Assembly-CSharp.dll` (SHA-256 `3FCB3958...`, the
same file in `C:\ForestCopies\2`). No game started, nothing proved live.
**Read** = in the method bodies. **Inferred** = my conclusion, marked.

## Short answers

- **Two positions decide.** `LocalPlayer.Transform` (the body) decides
  *whether* an object is looked at; `PlayerCamLocation.PlayerLoc` (the
  camera) decides *how near it counts as*. `Camera.main` is in none of these
  classes.
- The scheduler looks at **5 x 5 cells around the body**. With the cells
  main scene seems to have (250 m, see 2b), everything within **375 m of
  the body** is always looked at, and nothing beyond 875 m on one axis.
- No reader of `PlayerLoc` spawns enemies or animals, or saves. Two do more
  than choose a view: `GreebleZone` (regrowth, taken marks that are saved,
  the global random seed) and the sound emitters. The toggles can also
  switch colliders, scripts and rigidbodies.
- **Cave or surface follows the body, not the camera** (2d, 3d).

## 1. Who touches `PlayerLoc`

Only `Assembly-CSharp.dll` names the class. **One writer:**
`PlayerCamLocation.Update` (`Awake` calls it). **13 classes read it:**

| Reader | Distance | What it does with it |
|---|---|---|
| `LOD_Settings.GetLOD` (only caller `LOD_Base.GetLOD`) | 3D, or flat with `Use2dDistance` | view: which prefab stands there |
| `LOD_V2.GetLOD` | 3D, or flat by a setting | view |
| `LOD_GroupToggle.ThreadedRefresh`, `LOD_GroupToggleMultiPoint` and its `LodPoint` | flat | **view and more**: `LodLevel.RefreshComponents` switches GameObjects, scripts, lights, colliders, particles, and `Rigidbody.isKinematic` |
| `LOD_SimpleToggle.ThreadedRefresh` | flat, default 75 m | **the same**, plus `AudioSource`; sends `OnSpawned` to renderers it shows |
| `LOD_SimpleToggleGO.ThreadedRefresh` | flat, default 75 m | `GO.SetActive`: whatever that object holds |
| `WallChunkLods.RefreshVisibility` | flat, defaults 50 / 100 / 200 m | view of built walls (`SetLod` / quad methods not read) |
| `GreeblePlugin.GetCameraPosition` (caller `GreebleZone.ThreadedRefresh`) | 3D | **more**: section 3 |
| `GreeblePlugin_Networked.GetCameraPosition` | - | no caller |
| `FMOD_StudioEventEmitter.ThreadedRefresh` | 3D | **sound**: enables the emitter under 2.1 x its trigger radius, disables over 2.2 x. Enabling runs `Activate`, which can start the event; disabling runs `Stop` |
| `SheenBillboard.ThreadedRefresh`, `LateUpdate` | flat x 3, then 3D; default 10 m | pick-up icons: show at the camera |
| `CaveEnter.FixedUpdate` | 3D | **nothing**: stores `distance`; both `if (distance > or <= 6)` bodies are empty |

- With `MpSync` / `_mpCheckAllPlayers` / `MpCheckAllPlayers` set, the greeble
  zone and the toggles use `SceneTracker.GetClosestPlayerDistanceFromPos`
  instead of `PlayerLoc`. Which objects set it is data.
- The toggles skip the check while `LocalPlayer.Transform` is null.
- **Inferred:** what a toggle or a shown prefab switches on is data, so a
  script on it could still act. Animals and enemies have no reader here;
  `AnimalSpawnZone` and `animalController` are scheduler tasks, but their
  refresh only gives spawn counts back on a timer, with no position.
- **Inferred risk:** with `PlayerLoc` far away, things near the **body** are
  judged far: rocks, cliffs and cave walls there can lose their view, and
  the colliders that come with it. The body needs holding still.

## 2. What gets refreshed, and from where

### a. The scheduler picks the cells: the body

`WorkScheduler.Update` (main thread) and `ThreadedUpdate` (worker):

```
01d3 LocalPlayer.Transform.position -> localPlayerPosition
02c7 ProcessArea(LocalPlayer.Transform.position, ticks, false, false)
     worker: ProcessArea(localPlayerPosition, 1e9, false, threadSafeOnly: true)
```

(A co-op host loops over all players instead.) `ProcessArea`:

```
001f xPlayer = RoundToInt((x - xOffset) / GridWorldSize)     same for z
003d xMin = -2 - Min(xPlayer - 2, 0)
006b xMax =  2 - Max(xPlayer + 2 - (GridSize - 1), 0)
0147 -2 < i < 1 and -2 < j < 1 -> "near" budget, else "far"
```

So cells r-2 to r+2, where objects are filed by `FloorToInt`. Round against
floor makes it lopsided: 1.5 to 2.5 cells towards -x / -z, 2.5 to 3.5
towards +x / +z.

Worker: `ThreadedRefresh` on every task in those cells. A task whose answer
changed goes on a list; the main thread runs its `MainThreadRefresh` within
a time budget (per cell `t*3/20` near, `t/48` far, where
`t = MaxMilliseconds * currentQuality`; changed tasks get three times that).

### b. Cell size

Constructor defaults: `GridSize` 9, `GridWorldSize` 100 m, 1 ms. The scene
overrides them. In `level2` (ForestMain_v08) exactly one place in all level
files fits the field layout, at 0x11be1a0, behind a valid MonoBehaviour
header: **15 x 15 cells of 250 m**, `MaxMilliseconds` 0.65, `TargetFPS` 60,
`CaveScene` false. **Inferred** to be the WorkScheduler (its script id was
not resolved). Check live: `Scene.WorkScheduler.GridWorldSize` / `GridSize`.
With 250 m, the reach is 375 to 625 m towards -x / -z and 625 to 875 m
towards +x / +z.

### c. The whole map once: `ShouldDoFullCycle`

```
Update  01f8 Distance(previousPosition, localPlayerPosition) > GridWorldSize / 2
             -> static WorkScheduler.ShouldDoFullCycle = true
worker  0084 if set: clear it, ProcessArea(.., swipe: true) = every cell,
             then FullCycle = true
Update  0219 FullCycle: ProcessArea over every cell, time budget ignored
```

- So a body jump over half a cell (125 m) between two frames refreshes the
  whole map once, still judged against `PlayerLoc`.
- The static is also set by `LoadSave.Activation` and
  `TriggerCutScene.disablePlaneCrash`.
- **Inferred:** setting it when the camera has moved far from the body would
  bring the far things in without moving the body. Cost: one frame with all
  changes at once (a hitch), and nothing out there changes again until the
  next one. The other way is a prefix that hands `ProcessArea` the camera's
  position, or a second call with it; every task in those cells then runs
  too (rain collectors, traps, pick-up ownership). Neither was tried.
- `WorkScheduler.Paused` stops `Update`; nothing in the DLL sets it.

### d. `LOD_Base`

- **Registers** in `OnEnable` by its own position (`_position`, read once),
  unregisters in `OnDisable`. It is never re-filed if it moves.
- **Skipped** when its cell is not in the 5 x 5, when the component is
  disabled, and shown as nothing when `DontSpawn` is set or
  `maxDrawDistanceSetting < UserSettings.DrawDistance`.
- `ThreadedRefresh`: `nextLod = LodSettings.GetLOD(_position, currentLOD)`;
  asks for the main thread when it differs, or when `isSpawned` and
  `CurrentLodTransform` is gone.
- `GetLOD`: distance to `PlayerLoc` against `currentRanges`, with half of
  `LOD_Manager.Padding` as hysteresis.
- **How far:** `LOD_Manager` ranges. Constructor values (m) for bush and
  small bush 20 / 40, plant and pick-ups 20 / 80; the scene's differ
  (game-notes *LOD ranges*: pick-ups 10 / 80, trees to 212).
- `SetLOD`: `DespawnCurrent()`, then spawns `High` / `Mid` / `Low` from the
  pool at `_position`, sends it `SetLodBase`, and sends itself `LodChanged`.
  A view that was pushed away is therefore back in its place next time.
- **Cave gate** (`LOD_Settings.Update`, each frame): all ranges are set to 0
  for a `CaveOnly` setting while the **body** is outside, and for an
  `OutsideOnly` one while it is in a cave (the overlook counts as outside);
  `Always` has no gate. **Inferred:** this is why a cave run watched from the
  surface lacks cave walls, and `PlayerLoc` can't fix it. Which setting has
  which mode is data.

### e. `LOD_PickUps`

**Yes, it is a `LOD_Base`** and overrides only three getters: `LodSettings`
(`LOD_Manager.Instance.PickUps`), `Pool` (`"PickUps"`) and
`DestroyInsteadOfDisable` (**true**). It uses `CurrentLodTransform` through
the base class. When the view is gone (`RefreshLODs`):

```
00cf isSpawned && (!CurrentLodTransform || !its gameObject.activeSelf)
00f1 CurrentLodTransform = null; enabled = false
0108 if DestroyInsteadOfDisable: Destroy(gameObject)
```

So a taken pick-up destroys its placeholder and never comes back in that
scene. Bushes and trees (false) only disable theirs. Hiding by distance goes
through `DespawnCurrent`, which clears `isSpawned`, so it is not mistaken
for a taken one.

### f. `GreebleZone` and `GreebleZonesManager`

- **Registers** in `OnEnable` by its position. `position` is read there, and
  `MainThreadRefresh` calls `OnEnable` again before each show.
- Shown when
  `|PlayerLoc - position| - edge < ToggleDistance * ratio * (shown ? 1.1 : 1)`.
  `edge` is `Radius`, or `|(Size.x, Size.z)|` for a box; `ToggleDistance`
  defaults to 50; `DrawDistanceGreebleRatio` is 2 / 1.5 / 1 (first, second,
  every other draw distance). 3D: height counts.
- One instance a frame for each zone (`ScheduledSpawn`, a one-shot task).
- **The manager uses no distance.** `CheckInCave` (a global task, always
  run) unloads the scene `MainSceneGreebles` when `LocalPlayer.IsInCaves`
  or a forced unload, and loads it otherwise.
- `GreebleLayer` (loose sticks and rocks on open ground) reads no
  `PlayerLoc`: it uses its own transform, on the player. They stay with the
  body.

## 3. A greeble zone hidden and shown again

**a. The same instances? Yes, by the seed; the GameObjects are not the same
ones.** `SpawnIndex(i)` sets `Random.seed = GetRandomSeed() + i`, then draws
type, place, ray and rotation. The count is fixed: `get_MinInstancesModified`
returns `MaxInstances` too. The objects come from the `Greebles` pool.
It differs when:

- the ray down hits something else or nothing (a collider not there yet):
  no instance, and it is **not** marked taken;
- a regrowing one was taken: the type is drawn from the definitions of the
  right age only;
- the zone sits on a pooled tree: it keeps its first tree's seed and marks
  (game-notes *Why sticks move*);
- `RandomSelection` 1: `Start` rolls the type chances once per scene load.

A moved instance is back at its seeded place.

**b. A taken or broken one.** The zone only looks when it hides:

```
Despawn: currentlyVisible && i < scheduledSpawnIndex
         && (!instances[i] || !instances[i].activeSelf) && Spawned
  -> Destroyed = true, _instancesState[i] = 255
     (AllowRegrowth: CreationTime = Clock.ElapsedGameTime)
```

- `AllowRegrowth` false: `SpawnIndex` returns at once, so it **stays gone**,
  also through a save and a scene unload (the byte lives in the manager's
  `GZData`; a zone on a pooled tree has its own, not saved by it).
- `AllowRegrowth` true: **it comes back** at the first show after
  `max(MinAgeMinutes, GreebleRegrowthMinDelay)`; none before that. After a
  scene reload `CreationTime` is 0, so the wait is counted from game time 0
  and it can come back at once.
- Something broken whose root stays active is not noticed (game-notes,
  stalagmites).
- State bytes: 255 taken, 254 unused, 253 there, 252 or less a custom value
  (suitcases, crates), which a show keeps.

**c. Saving.** `OnSerializing` (a save, and `Unload` on entering a cave)
writes 255 for **every** null instance of a visible zone, also ones not
spawned yet or whose ray missed.

**d. What this means for a replay (inferred).** Zones shown at the runner:

- can regrow things in the watcher's world, and restart their timers;
- can mark things taken if a save falls while a zone is still filling;
- set the global `Random.seed` on every instance, so anything random after
  it differs from the same moment without the replay;
- never show for a surface run while the watcher's body is in a cave.

## 4. `PlayerCamLocation` in full

A `MonoBehaviour` with one field, `public static Vector3 PlayerLoc`.

```
.ctor   base constructor only
Awake   0001 call PlayerCamLocation::Update
Update  0001 call Component::get_transform
        0006 callvirt Transform::get_position
        000b stsfld PlayerCamLocation::PlayerLoc
```

It writes its own transform's position every frame, with no condition. That
it sits on the main camera is from game-notes, not from IL.

## Seen on the way

- `LOD_GroupToggle`'s hysteresis subtracts 5 from the **squared** distance
  (`0077` -5, compared with `VisibleDistance * VisibleDistance`), so it is
  about 2 cm at 150 m. Game-notes says 5 m.
- `LOD_SimpleToggle` / `GO` multiply the squared distance by 0.9 when shown:
  about 5 % further out before hiding.

## To check live

`GridWorldSize` / `GridSize` and the scheduler's position; `CaveMode` of each
`LOD_Manager` setting; whether `ShouldDoFullCycle = true` with a far camera
shows the runner's surroundings, and the hitch it costs.
