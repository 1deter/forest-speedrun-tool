# T-1210 block 5 (IL): sled, raft, glider and other rides (T-1214)

From the readable listing of `Assembly-CSharp.dll`; nothing proved live.
**Done (IL)**, apart from what is data. How each ride starts and ends is in
`docs/game-notes.md`, *Rides*, and is not repeated.

**In short:** every ride is one object whose world place and rotation, plus one
or two numbers, are the whole picture. None can be worked out from the player
alone except the glider in the hands.

## Q1. The raft

- What moves is the Rigidbody `RaftPush._rb`, by default the one on
  `RaftPush`'s **parent**; public `_raft` is the object the player is parented
  to. `RaftPush` sits on an oar's trigger, so a large raft has one per oar
  (`_oarId`; `BuildingTypes.RaftOarEx` adds oars).
- **The runner:** on grabbing the oar (private `onRaft()`) his transform
  becomes a child of `_raft` and every `Update` is set to `_driverPos`, place
  and rotation; his body is kinematic. Someone only standing on it is not
  parented: `DynamicFloor` carries him by the raft's movement.
- **Who drives:** public `_state`: 0 Idle, 1 Auto, 2 DriverStanding (near
  enough), 3 DriverLocked (rowing). Also `LocalPlayer.AnimControl.currRaft`.
- **Steering:** `Horizontal` turns (public `TurnRaft(float)`, torque), Fire1 /
  AltFire push forward / back (public `PushRaft(MoveDirection)`, force, only
  in the water, at most `_maxVelocity`, default 10). All physics plus buoyancy
  on the waves: **record the pose, it cannot be worked out.**
- **Shown:** while rowed the raft's own oar `_oar` is off and the player's
  `AnimControl.oarHeld` on; back on letting go. FSM bool `paddleBool` for the
  arms. The foam (`raftFoamController`) does nothing any more: its update
  only switches the buoyancy component on, and `turnOnFoam` is empty.
- **Traps for a picture:** `RaftPush` and `DynamicFloor` react to the live
  player's colliders, and `raftFoamController` switches `Buoyancy` back on
  each frame. A raft to be posed needs all of them and the Rigidbody asleep,
  or a stripped copy.
- **The houseboat:** `houseboatOnLand` on its root changes mass and drag by
  water and holds it at 3 m/s at most. It uses the same `DynamicFloor` (flag
  `houseBoat`); no other steering type exists, whether its prefab has a
  `RaftPush` is data.
- **In the save:** the built raft's shape is (`RaftArchitect`: `_wasBuilt`,
  the points, the holes). `RaftPush` and `raftOnLand` save nothing, so who
  rows is lost. That its place is saved hangs on the prefab's
  `StoreInformation` (data, **live**).

## Q2. The sled

- The runner pushes the sled's **root** (`PlayerPushSledAction`, public
  `currentSledRoot`; `currentSled` is its trigger, null when none).
- Grabbed, the first second: the root stays in the world, kinematic, turned to
  the player's heading and the ground. Then the Rigidbody is destroyed and
  the root is a child of the `lookAtTerrain` object under the player's hinge,
  at local (-1.32, -1.3, 3.155), angles (-26.5, -0.29, -0.51). That object
  eases its pitch to the ground ahead every `FixedUpdate` (a sphere cast), so
  **the sled's tilt comes from the ground, not from the player's pose**:
  record the root's world pose.
- Let go: the root is unparented, put 0.3 m over the ground and given a new
  Rigidbody (110 kg), so it can slide on afterwards.
- Also switched while pushed: `logTrigger`, `flagTrigger` off (triggers, the
  second maybe with a flag on it: **live**). The runners' `lookAtDir` parts
  are off unless `enableSuspension()` is called, and nothing was seen to.
- The load: `MultiHolder`, see `world-1-trees-pickups.md`, Q6.

## Q3. The glider

- **Carried and flown are the same object:** `PlayerHangGliderAction.gliderHeld`
  (public), a child of the player, switched on by private `pickupGlider()`,
  off by `DropGlider`. Off also while the inventory is open (view 3).
- Its only movement of its own: `localEulerAngles` eases to z 35 while
  flying, 0 while carried (about 1 s, `Lerp` by `deltaTime`).
- States: `LocalPlayer.AnimControl.holdingGlider`, `flyingGlider`; the player
  Animator's bools `hangGliderHeld`, `hangGliderFlying`, and `clampSpine`.
- **In the world:** prefab `gliderSpawnPickup` (public), put down 3 m in front
  of the player on the ground, or at the hands in the air with his speed
  as a push; its flight after that is physics. Taking one destroys the
  world object (`activateHangGlider.destroyTarget`), so each drop is a new
  object. A glider as built is another prefab.

## Q4. Anything else ridden

| Ride | Type | What moves | Whole state |
|---|---|---|---|
| Zipline, the runner | `playerZipLineAction` | only the player; the handle is `_planeAxeHeld` (public, the axe in his hands), on from the moment the grab animation passes to letting go | public `_onZipLine`, `_currentZipLine` |
| Zipline, a log | `ZiplineTransportation`, pool "misc", prefab `Prefabs.Instance.ZiplineLog` | itself, along the line, speeding up; at the end or a hit private `Replace()` despawns it and drops a real log with half its speed | place on the line |
| Crane | `CraneTrigger` (`playerCraneClimbAction` for the player) | public `_platformTr`, only its local y, 0 down to -`_maxHeight` (default 50), 1 m/s while the axis is held | `_platformTr.localPosition.y`; the ropes follow: `_ropes[].localScale.y` = \|y\| + 6 (private `ScaleRopes()`). Not in its own saved fields |
| Rock thrower (the game's catapult; there is no other) | `playerEnterRockThrowerAction`, `rockThrowerAnimEvents`, `MultiThrowerItemHolder` | its own Animator, bools `load` and `release`; **in the loading part it is played at the player's own share** (`Play(load, 0, share)`). The lever is turned by script too | Animator state and time; `ammoCount` of 3 (`rockAmmo[]` on); rack `_items[]` |
| Climbing rope | `PlayerClimbRopeAction` | only the player | - |
| Bench, chair, bed | `PlayerSitAction`, `activateBench` | only the player | `AnimControl.sitting` |
| Coaster | `CoasterArchitect` | nothing: a track to build, no cart type exists | - |
| Plane seat | the opening | see `world-6-cutscenes.md` | |

- A throw (`throwRocks()`, an animation event by its place on the Animator's
  object) makes `ammoCount` objects from `projectilePrefab` with **random**
  place, spin and flight time (2.4 to 2.6 s) toward public `landTarget`:
  record their flight. Posing the thrower's Animator from outside may fire
  that event, so a posed copy needs `fireEvents` off or the script gone.
- There is no canoe and no other vehicle type.

## Left for live

Q5 and Q6 of the block; whether the raft's root has `StoreInformation`; the
houseboat's own steering; what `flagTrigger` shows.
