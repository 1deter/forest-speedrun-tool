# T-1210 block 6 (IL): cutscenes, sleep, notes (T-1215)

From the readable listing of `Assembly-CSharp.dll`; nothing proved live.
**Part done:** Q1 but for the opening in the plane, Q2, Q4 by reference. Q3 is
not started. See *Still open*.

## Q1. Props and people of each cutscene

**One rule for nearly all of them: the prop has no clock of its own.** Each
frame, or at a few set points, the routine puts the prop's Animator at the
**runner's own `normalizedTime`** (`GetCurrentAnimatorStateInfo`; layer 2,
`fullBodyActions`, but layer 0 for the keypad door and the goodbye). So a replay
that has the runner's state and time can pose the props with
`Play(state, 0, sameTime)` and speed 0. Nothing else need be recorded but where
the prop stands.

| Cutscene | Runner's state | Props: who holds them | Prop's state |
|---|---|---|---|
| Vault door, gold door, red elevator | bool `openKeypadDoor`, float `keypadFloat` 1 for the short one | the door: `activateKeypadDoor.doorAnimator` (public, scene object); the keycard: the held item's `_held` object, on for the scene | `Base Layer.open` at the runner's time, then `Base Layer.openStatic`; shut is `Base Layer.closed`. The door may have no Animator (null checked) |
| Timmy | bool `pickupTimmy`, `putTimmyOnMachine` (clip loaded for the scene) | `timmyGo`, public `cablesAnimator`, `machineAnimator` of `PlayerPickupTimmyAction` (scene objects) | Timmy `Base Layer.pickupToMachine`, set again past 0.2; cables set again past 0.585; the machine's Animator is only switched on |
| Megan changes | bool `girlTransform`, `girlTransformReaction` | `girlAnimator` of `PlayerGirlTransformAction`: the real Megan (`girlMutant(Clone)`) | `Base Layer.transform`, one 0.2 s cross fade at the runner's time, then on its own |
| Megan picked up | bool `girlPickup` | `girlGo`: a copy of `Resources` `CutScene/girl_Pickup`, at `PlayerBase`'s place; at the end destroyed and `girlHeld` (public, on the player) on under `spine3` | `Base Layer.girlPickup`, every frame |
| Megan into the machine | bool `toMachine` | `girlHeld` off; a copy of `CutScene/girl_NoPickup` at the runner's Animator; past 0.328 `doEnableGo` is sent to it (`enableGoReceiver`) | `Base Layer.girlToMachine` |
| End, crash | bool `operatePanel` | `planeAnimator`, `artifactGo`, `endCrash.activateScreen` | plane `Base Layer.endSequence`; artifact on past 0.453, its flash past 0.537; the screen object off past 0.7 |
| End, shut down | bool `operatePanelExit` | `endCrash.shutdownActivatedGo`, `activateGo`, `RedLight`, `artifactGo`, `ElevatorDoorGo` | swapped past 0.487; artifact off past 0.61; the lift door's `AutomatedDoorSystem` on past 0.919; red light off at the end |
| Goodbye Timmy | bool and state `goodbyeTimmy`, layer 0 | on the player: `heldTimmyPhotoGo` (past 0.4), `heldLighterGo` (0.57 to 0.87), `lighterFlameGo` (past 0.635), the photo burns past 0.64 (`burnPhotoRoutine`); `planeGo` copied past 0.115 | the plane flies straight, 1.4 m a physics step |
| Raft out of the world | bool `lookAtPhoto`, by seconds, not by clip | `AnimControl.heldTimmyPhotoGo` on after 2.5 s for about 5.5 s; the oar `oarHeld` hangs on the player for that time | none |
| Dragged away | bool `dragAwayBool`, `fullBodyActions.dragAway` | copies of `CutScene/player_ANIM_dragAway_MUTANT1` and `..2` (`PlayerStats.mutant1`, `mutant2`) at the nearest drag marker | `Base Layer.mutantDragLeft` / `mutantDragRight`, all three started at 0.1 together, not set again |
| Hanging in the cave | bool `hangingBool`, int `hangingInt` | copy of `CutScene/hangingPlayerRopeGo` under `hipsJnt`; copy of `CutScene/axeCutScenePickup` at `SceneTracker.timmyCaveMarkers[0]` | none |
| Waking in the endgame | bool `wakeUp`, state `wakeUp`, layer 2 | none; the runner is put on the object named `RespawnBed` | none |
| Red man | none | a copy of `CutScene/redman_cutscene_prefab` made by `redmanSpawner` when the player comes near | bools `yachtScene` + `yachtSceneLeave`, `caveWalk1`, `caveWalk2` + `toWalk`; it has its own clock, so record its state and place |

- **Copy, don't borrow.** Load the same `Resources` prefabs for the replay; for
  the scene objects pose the Animator with speed 0 and put it back. Never call
  the routines or `sequence.BeginStage`: `AnimationSequence` stages run events
  and `CompleteStage` writes to the save (`GlobalDataSaver`).
- Goodbye Timmy also sets the world once: clock 320, `Visibility` 1500, rain
  type 3, clouds. The recorded clock and weather cover that.

**What cuts to black.** Not a fade: a camera object of `Scene.Cams`
(`CamController`) switched on, which draws over the game. `SleepCam` for sleep,
knock-outs, before and after the dragging; `DeadCam` with the player's
`PlayerDeadCam` for death; `CaveDeadCam` for waking in the cave and endgame.
Reading `activeSelf` of the three says whether the screen is black. The crash
ending puts `HudGui.EndgameScreen` on past 0.83 instead.

- Dragged away: black, 3 s and a little more, then about 9.5 s of picture, then
  black until waking. During it the main camera's `cullingMask` is
  `dragAwayCullingMask`: some layers are not drawn.

## Q2. Sleeping

- `PlayerStats.GoToSleep()` (public, returns bool; false if refused) publishes
  `Slept`, hides the HUD, puts `SleepCam` on and calls
  `TheForestAtmosphere.TimeLapse()`: public `Sleeping` = true, so the clock runs
  600 times faster (`world-3-clock-weather.md` Q3).
- **Black for 3 s** always: `Invoke("TurnOffSleepCam", 3)`. It is not tied to
  waking.
- Waking comes from `Clock`: asleep by day when `ElapsedGameTime` is more than
  0.3 days past the start (`Clock.NextSleepTime` is set to it); asleep in the
  dark (`SleepUntilMorning`) 0.15 s after morning comes. `ClockWakeUp()` sends
  `Wake` to the player: `NoTimeLapse()`, `Sleeping` = false.
- **Woken by enemies** is another path, `GoToSleepFake()`: black for about 3.6
  to 4 s, the clock does **not** run fast.
- So a replay needs no clock of its own for sleep: the recorded `TimeOfDay`
  does it, and black = `SleepCam` on.

## Q4. Messages at the lower left

Known already, in game-notes *The bottom-left HUD messages*:
`HudGui.ShowTodoListMessage(string)` takes any text,
`HudGui.ToggleGotItemHud(itemId, amount)` is the pickup line.

## Still open (IL)

- Q1: the opening in the plane (`TriggerCutScene`; game-notes *The skip* and
  around has much of it), and the cliff red man (`doCliffSpawn`).
- Q3, all of it. Start at `playerAnimatorControl` (`lookAtItem`, `checkItem`,
  `lookAtPhoto`, `heldTimmyPhotoGo`), `PlayerStats.cancelCheckItem`,
  `SurvivalBook`, `survivalBookController`. Tapes: static
  `CamCorderControler.LoadTape(int)`, `PlayTape()`, `Rewind()`, `CurrentTrack`,
  with `VideoStreaming` / `RewindVideoStreaming` (`TheForest.Utils`,
  `TheForest.Items.World`).
