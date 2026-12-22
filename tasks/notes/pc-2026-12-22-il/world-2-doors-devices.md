# T-1210 block 2 (IL): doors, elevators, crates, endgame devices

From the readable listing of `Assembly-CSharp.dll` and
`Assembly-UnityScript.dll`; order not re-checked with `tools/ILScan`, nothing
proved live. **Part done:** Q1 to Q5 answered, Q6 and Q7 in part (see *Still
open*). What `docs/game-notes.md` already says is not repeated.

## Q1. `AutomatedDoorSystem`

- Starts: public `StartOpening()`, `StartClosing()`. Each sets the state,
  switches the component on and plays the slide sound at the door
  (`slide_door_open` / `slide_door_close`).
- `Update` moves private float `_alpha` **linearly** by `deltaTime /
  _duration` (public, default 0.75 s), 0 shut, 1 open. At an end it sets the
  state and switches itself off. Public `_state`: 0 Closed, 1 Closing,
  2 Opened, 3 Opening. With public `_locked` an active door moves to shut.
- Private `UpdateDoors()` only reads `_alpha` and `_doors[]` (`_door`,
  `_openedPosition`, `_closedPosition`, all Transforms) and writes the leaf's
  world position (Lerp) and rotation (Slerp). **No sound, no event, no
  state.** So for a picture: component off, write `_alpha`, call it.
- The events (`_stateEvents[]`) run in private `SetState`, never from there.
- `Awake` calls `UpdateDoors()` and switches the component off.
- Triggers also start it: enter opens when neither `_manual` nor `_locked`,
  exit shuts unless `_manual`. A picture must expect the live player's own
  collider to do so while the component is off (Unity still sends triggers).
- `ButtonDoorSystem.ActivateButton()` (public) and `KeycardDoorSystem`
  (private `EndScanCheck()`, after `_scanDuration`, default 3 s) work such a
  door through its field `_door`; their `_lockedGos`, `_unlockedGos` and
  `_scanAnimGos` are the panel's lamps.
  `KeycardDoorSystem` shuts by writing `_state` and `enabled` itself, so **a
  patch on `StartClosing` misses that one**. Recording `_alpha` misses none.

## Q2. `ElevatorSystem.Goto`

- `_movingGos` are on only while `_moving`, `_idleGos` only while not, both
  switched by private `ToggleGoArray`. What they are is data
  (`MovingDummy`, whose switch locks the door, is known from game-notes).
- The car does jump in one step: `_rb.transform` is set to the target once.
  `_duration` (default 10 s, 25 on the red one) is only the wait after it;
  `_movementSmoothTime` is not used by `Goto`.
- In the wait the runner sees a standing car. What he hears and any shake hang
  on `_onStartMoving` / `_onFinishMoving` (with a keycard also
  `_onStartKeycard` / `_onFinishKeycard`): UnityEvents, data.
- For a replay: the car's place plus `_moving` is the whole state.

## Q3. `activateKeypadDoor`

- `DoLateCompletion()`: public bool `doorOpen` = true, `onDoorOpen`, then on
  `doorAnimator` the bools `close` = false, `open` = true, Animator switched
  on. `Awake` cross-fades to state `Base Layer.closed` at its end; `Start`
  switches the Animator off again.
- `CloseDoor()` is the reverse, with `onDoorClose`. The name of the opening
  **state** is in the controller (**live**).
- It touches no collider and no light itself: both come from the animation or
  `onDoorOpen`. The class never reads the Animator back, so posing it from
  outside cannot change `doorOpen`.

## Q4. Other doors

| Type | What it is | Says open |
|---|---|---|
| `DoorWeightOpener` | the cave door opened by weights in `WeaponRackSlot`s: `_doorTr`, `_doorFlippedTr`, `_weightTr` ease (smooth damp, `_openSmoothTime`) to a share | public int `_weight` of `_maxWeight` (5); the leaves' own rotation for the picture. `OnWeightAdded()` / `OnWeightRemoved()` / `OpenFull()` public, all play sounds |
| `WallDoor` (built door) | **only the lock bar** `_target`: turns between 0 and -85 degrees and drops 0.61 m, in about 0.7 s. The door is `_targetRb`, a Rigidbody pushed open by the player; kinematic at rest when locked | the lock: `WallChunkArchitect.Addition` 3 or 4 = locked, 1 or 2 = not. Open: only the Rigidbody's local rotation |
| `WallDefensiveGate` | built gate | not read yet |
| `CaveDoor` | no door: a trigger that tells the player he is in a cave and switches `Ocean` off | - |
| `YachtDoor` | no door: a trigger that swaps the water's clip mask and flow map and calls `setInYacht` | private `_insideCheck` |
| `DoorGeneric` (UnityScript) | a sliding pair, `OpenDoor()` | `ShouldOpen` only while it moves; use unknown |
| `OpenDoor`, `HellDoorWeight` | leftovers, no use | - |

- **Watch out:** `YachtDoor` and `CaveDoor` change the water from the live
  player's place, so in a replay the water follows the live player, not the
  camera.

## Q5. Things that break or open

| Type | Called once | Hides | Spawns | Stays |
|---|---|---|---|---|
| `SuitCase` (UnityScript) | public `Open_Perform()` (by `Open()` 1 s later, or by a hit) | itself (the trigger object) | one random `WorldItem[]` under `InsidePos` | `Interior` on, `Lid`'s legacy `Animation` played |
| `BreakCrate` (also stalagmites) | private `ExplosionReal()` | itself, destroyed | `Broken`, public prefab, at its place; no push by code | nothing |
| `BreakWoodSimple` | public `CutDown()` | itself, destroyed | nothing new: children `Cut1..3` switched on, let go, pushed at random | the pieces |
| `BreakStoneSimple` | private `DoExplode()` | itself, destroyed | children `Cut1..5` the same way; `WorldItem[]` / `SpawnWhenExplode[]` under `InsidePos` | `InsidePos`; `MyRopeMaker` on when `RopePlace` |
| `BreakWood`, `CutStalactite`, `CutPlant` (UnityScript) | public `CutDown()` | itself, destroyed | `BreakWood`: children `MyCut`, `MyCut2`; the others: `MyCut` prefab | - |
| `glassShatterEvents` | private `enableGlass()`, called by name (an animation event, probably) | `originalGlassGo` off | - | `shatteredGlassGo` on |

- All pushes come from `Random.Range`: the pieces' flight must be recorded or
  left to fall anew, it cannot be worked out.
- `BreakStoneSimple.DoExplodeFinal()` is the version for a load: no pieces, so
  a watcher must not take it for a break.
- A suitcase a hit opens is first turned on its side (its **parent**'s
  rotation), so its place changes too.
- Suitcases from greebles are pooled. `CustomActiveValueGreebleSuitcase` holds
  the state in the zone's `_instancesState[Index]`: 252 shut, 1 open, 2 open
  and cloth taken. On enable it replays that state with the lid's animation.
  `CustomActiveValueGreebleCrate` the same: 252 or 0 shut, else bit 0 = open
  and the bits above = pickups taken.
- **No type for a computer** was found by name.

## Q6. Endgame devices

| Device | Type | Says used | Switches |
|---|---|---|---|
| Timmy's machine | `activateTimmyPickup` | public bool `pickup` | its own object off, `girlTrigger` and `placedToyGo` on; Animators `machineController` (state `Base Layer.endMachineSequence`), `cablesController` (`cableSequence`), Timmy's (`pickupToMachine`). End pose: public `DoLateCompletion()`, which also publishes story progress, so do not call it for a picture |
| The screens there | `MaterialSlideShow` under `screensGo` | private int `_lastMaterialNum` | `_targetRenderer.sharedMaterial` = `_slidesMaterials[n]`; private `CheckNextImage()` steps it with a click sound |
| Megan's trigger | `activateGirlTransform` | public bool `pickup` | its collider off |
| Megan picked up | `activateGirlPickup` | public `startedPickup` | its own object off; after the fight also `ragdollGo` off and `CutScene/girl_Pickup` made from `Resources` at the player |
| Megan to the machine | `activateGirlToMachine` | `startedPickup` | its own object off |
| The two end buttons | `activateEndCrash` (`_altEnding` = shut down) | public `pickup` | `activateScreen`, `activateGo`, `confirmGo` for the prompt; at the press the other button's `otherTriggerGo` off, crash: `bluePulseGo` on |
| Light switch | `SwitchLightGroupTrigger` | private `_state`: 0 off, 1 on, 2 / 3 on the way | in batches: each light's `_rootGo`, `_light`, `_renderer`'s material |
| Vending machine | `VendingMachine` | private `_spawning` | instantiates the item's pickup prefab after `_outputSpawnDelay` |
| Something filled with an item | `ActivateWithItem` | private `_filled` (saved) | `_target` on |
| The artifact put down | `artifactBallPlacedController` | public int `artifactState` | `ballRenderer`'s colour, `artifactLight`; details not read |
| Card readers | `KeycardDoorSystem`, `activateKeypadDoor` | Q1, Q3 | |

`activateMachine` is empty.

## Q7. Other lasting changes

- `hangingRopeTrigger` (the hanging scene): at 0 health private `Hit(int)`
  switches `rope` off, `rope_frayed` on, and lets `rootGo` go.
- `cutRopeTrigger` (noose trap): switches itself off and calls
  `trapTrigger.releaseNooseTrap()`.
- `ragdollExplode` (a body blown up): replaced by `explodedPrefab`.
- `BreakStoneSimple` with `RopePlace` opens a rope place (`MyRopeMaker`).

## Still open (IL)

- Q4: `WallDefensiveGate`.
- Q6: `artifactBallPlacedController` (`updateArtifactState`, what each
  `artifactState` means, the Animator's parameters), `artifactBallController`,
  `playerPlaceArtifactAction` (what is spawned, `spawnedArtifactInWorld`);
  which objects the end routines in `PlayerEndCrashAction` switch.
- Q7: the dive hatch, the sinkhole ropes, the yacht's own parts
  (`yachtAnimSetup`), mannequins. No type is named hatch or mannequin; start
  from `activateClimb`, `activateCave` and a search for `Animator` users.
