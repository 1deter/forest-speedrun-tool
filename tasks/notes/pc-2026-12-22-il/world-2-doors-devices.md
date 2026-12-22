# T-1210 block 2 (IL): doors, elevators, crates, endgame devices

From the readable listing of `Assembly-CSharp.dll` and
`Assembly-UnityScript.dll`; order not re-checked with `tools/ILScan`, nothing
proved live. **Done (IL)**. What `docs/game-notes.md` already says is not repeated.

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
| `WallDefensiveGate` (built gate, a `WallDoor`) | one or two leaves `_target1`, `_target2` (public Transforms), turned by script, no physics: see below | the gate architect's `Addition`: 1 or 2 = open, 3 or 4 = shut |
| `CaveDoor` | no door: a trigger that tells the player he is in a cave and switches `Ocean` off | - |
| `YachtDoor` | no door: a trigger that swaps the water's clip mask and flow map and calls `setInYacht` | private `_insideCheck` |
| `DoorGeneric` (UnityScript) | a sliding pair, `OpenDoor()` | `ShouldOpen` only while it moves; use unknown |
| `OpenDoor`, `HellDoorWeight` | leftovers, no use | - |

- **The built gate:** the leaves' `localRotation` goes by Slerp, eased in and
  out (quad), in exactly 1 s, between yaw -90 (open, both leaves) and shut:
  yaw 0 for `_target1` and -180 for `_target2` with `Addition` 1 or 3, the
  other way round with 2 or 4. `Take` toggles through public
  `ToggleDoorStatusAction(bool)`, which changes `Addition` at once and plays
  the sound; the turning follows. Protected `_alpha` is the second's share.
  The end (`FinalizeDoorStatus`) also flashes the `go` of a child
  `enableOnLoad` on for 1 s. For a picture: write the two rotations, call
  nothing. A gate just built opens itself once (static `AutoOpenDoor`).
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
| The artifact put down | `artifactBallPlacedController` | public int `currentState` (saved): 0 idle, 1 attract, 2 repel. **Not `artifactState`: nothing reads or writes that field** | see *The artifact* |
| Card readers | `KeycardDoorSystem`, `activateKeypadDoor` | Q1, Q3 | |

`activateMachine` is empty.

**The artifact.** The same numbers everywhere: 0 idle, 1 attract (`Fire1`),
2 repel (`AltFire`); the same button again goes back to 0.

- *In the hands:* `artifactBallController`, public int `currentStateIndex`.
  The press sets the player Animator's int `artifactState` to 1 for 0.5 s (the
  hand's movement), then private `setArtifactState(int)` sets targets, and
  `Update` eases public `emission` (0 idle, 1.8 on), `baseColor`, public
  `spin` (1 idle, -10 attract, 10 repel) toward them, slowly (about 5 s and
  2 s). Shown by: `_EmissionColor` in `ballRenderer`'s property block,
  `artifactLight` colour and intensity (`emission` / 5), its Animator's float
  `spinSpeed`, the player Animator's float `artifactWobble` (|spin| / 2, at
  least 1), and `effigyEffectGo`, on only at 2.
- *Putting it down* (`Craft`, grounded, looking down): SpecialActions'
  `placeArtifactRoutine` in `playerPlaceArtifactAction`. Player Animator int
  `artifactState` = 2, full body state `artifactPutDown`; the ball's Animator
  bool `open`. When that state is past 0.615, `placedPrefab` is instantiated
  1.65 m over the ground under the ball (`LookRotation(down)`), kept in
  public `spawnedArtifactInWorld`; one frame later it gets the spin and state
  and the item leaves the inventory. No second one can be put down while that
  field is set.
- *Lying in the world:* no easing. Every 5 s, or at once after public
  `setArtifactState(int)`, it writes the colour at full 1.8 emission, light
  intensity 0.4 and `effigyEffectGo` (on only at 2), **and in the same step
  tells the enemies** (`sendEnemyState`) and starts the sound. So a picture
  must not have this component running: colour, light, effect object and
  `spinSpeed` are to be written by hand. Its Animator starts in state
  `idleTransformed` with bool `transform` on. `TriggerGo` (taking it back)
  comes on after 4 s.
- *The first one in its room* (`artifactSpawn`) is spawned when a player is
  within 100 m; `firstTimePickup` on, always state 2, spin 7, no effect on
  enemies. Taking it is a `PickUp`, which hands its state to the held one.

**The end routines** (`PlayerEndCrashAction`): everything hangs on the share
(normalized time) of the player's own full body state, so a replay that has the
player's animation has the moment too.

| Share | Crash (`operatePanel`) | Shut down (`operatePanelExit`) |
|---|---|---|
| start | `planeGo`'s Animator to `Base Layer.endSequence`, at the player's own share | - |
| 0.453 | second artifact `setArtifactOn` | - |
| 0.487 | - | `shutdownActivatedGo` on, `activateGo` off |
| 0.537 | second artifact's `explodeEffectGo` on | - |
| 0.61 | - | second artifact `setArtifactOff` |
| 0.7 | `activateScreen` off | - |
| 0.83 | the end screen (`HudGui.EndgameScreen`) on | - |
| 0.919 | - | the elevator door (`AutomatedDoorSystem`) unlocked and opened |
| after | 5 s later to the title, the player destroyed | `shutdownActivatedGo` and `RedLight` off |

- The plane's wing blast is an animation event (`endPlaneAnimEvents`,
  `explosion` on), so playing that Animator also sets it off.
- The second artifact (`secondArtifactController`) eases emission and speed
  toward public `emissionTarget`, `speedTarget`, `lightIntensityMult`
  (0.5 / 0.75 / 1 at rest, 1.8 / 2 / 2 on, 0 / 0 / 0 off); those three numbers
  are its whole state. Its light flickers from Perlin noise of `Time.time`
  with a random offset, and is off when the **player** is over 200 m away.

## Q7. Other lasting changes

- `hangingRopeTrigger` (the hanging scene): at 0 health private `Hit(int)`
  switches `rope` off, `rope_frayed` on, and lets `rootGo` go.
- `cutRopeTrigger` (noose trap): switches itself off and calls
  `trapTrigger.releaseNooseTrap()`.
- `ragdollExplode` (a body blown up): replaced by `explodedPrefab`.
- `BreakStoneSimple` with `RopePlace` opens a rope place (`MyRopeMaker`).

- **Armour mannequin** (`BuildingTypes.ArmorMannequin`): a built rack.
  `RackTypes` has a value for armour; the general racks are `MultiItemRack`
  and `WeaponRackSlot`, which of them the mannequin's prefab has is data. What
  they show: `world-5-fires-traps-buildings.md`, Q5.
- **Ropes in a sinkhole or cave:** `activateClimb` (bottom) and
  `activateClimbTop`. Climbing changes nothing on the rope that stays; only
  the prompt objects `Sheen` / `MyPickUp` switch.
- **Yacht:** nothing on it changes by use except its pickups. It sways:
  `yachtWobbleSetup` puts it under `CutScene/yachtWobblePrefab`, whose legacy
  `Animation` clip `yachtWobble` loops at speed 1 (planks:
  `woodenPlankWobble`, speed 2) from when it was switched on. For the same
  sway record or set that clip's `time`.
- **Cave entrances** (`caveEntranceManager`): three black cards (`fadeToDarkGo`,
  `blackBackingGo`, `blackBackingFadeGo`), off while the player is inside, on
  outside. They follow the **live player's** way through the door, so a replay
  that shows a cave from inside has to switch them off itself.
- **The dive hatch:** no name or text in the game's code holds "hatch". If
  one opens it is an Animator
  or a PlayMaker FSM in the scene, or an `activateCave` whose public
  UnityEvent `OnActivated` is wired there (**live**).

## Left for live

- The name of the keypad door's opening state (Q3), which rack type the
  mannequin has, the dive hatch.
