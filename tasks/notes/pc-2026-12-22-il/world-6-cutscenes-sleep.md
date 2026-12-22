# T-1210 block 6 (IL): cutscenes, sleep, notes (T-1215)

From the readable listing of `Assembly-CSharp.dll`; nothing proved live.
**Done (IL)**, but for what is data: see *Left for the game* at the end.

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

## Q3. Notes, pictures, tapes, map pieces, toys

**No screen of its own for any of them.** The thing looked at is the item's
held model (`InventoryItemView._held`) switched on in the runner's hands, plus
the bools in the item's `_equipedAnimVars` on the runner's Animator (enum
`Item.AnimatorVariables`; which item has which is data). The candidates here
are `lookAtPhoto`, `lookAtItemRight`, `mapHeld`, `camCorderHeld`. A replay that
shows held items and the runner's pose has all but the points below.

- **Story pickups** (`StoryPickUp`: which objects have it is data). Taking one
  equips it, plays `event:/music/toy_pickup` once and starts
  `PlayerStats.CheckItem(RightHand)`. No key closes it: after **6 s** the bools
  `lookAtItemRight`, `lookAtItem`, `lookAtPhoto` go false, **0.7 s** later it is
  stashed and the earlier item comes back. A second one taken in that time
  starts the 6 s again. Building, a keypad door and `cancelAnimatorActions`
  end the look early.
- **Timmy's drawings** (`DrawingPickUp`, a story pickup with `_id`): one held
  model for all; the picture is its Renderer's `sharedMaterial`, from
  `Prefabs.Instance.TimmyDrawingsMats[last id]`. Record that index
  (`DrawingsInventoryItemView._ids`, last entry), or every drawing looks alike.
- **Clues in the book**: `StoryCluesFolder` switches the page's objects on when
  the item is added, with the page-turn sound (`d-book.md` for the book).
- **The map** (`MapControler`, key `Map`; right hand): opens by equipping,
  closes by stashing, both on the key. What shows on it:
  - Four pieces: `MapInventoryItemView._piecesRendersHeld[0..3]` on or off
    (`_revealedPieces`, saved). Joining a piece on the mat calls `AddPiece`,
    which also **moves the held model's `localPosition`** by the pieces owned.
  - The drawn part: `CaveMapDrawer._targetMeshFilter` (cave or world material),
    and the pin `_playerPositionPin`, on only while the map is out. The drawer
    follows `LocalPlayer`, so in a replay the pin would show the watcher:
    write its `localPosition` from the recorded place, on a copy.
  - Going in or out of a cave with the map out stashes it by itself, then swaps
    the material 0.5 s later.
- **Camcorder and tapes** (`CamCorderControler`, right hand):
  - Load a tape: on the mat (`LoadTape(itemId)`); the old one goes back to the
    bag. Private `_loadedTapeIndex` (saved) into public `_tapesInfo`
    (`_itemId`, `_trackNum`, `_path`, `_sfxEvent`).
  - Open: equip, left hand stashed, film starts **1.3 s** later. Close:
    `camCorderHeld` false, 0.9 s later the player's object off, which stops and
    clears the film. `Rotate` rewinds: `_rewindClipName` plays, then the tape
    from its start. A tape that ends just stops.
  - Picture: `VideoStreaming` loads a `MovieTexture` from `Resources` at
    `_path` and puts it in `_targetMaterial`'s `_EmissionMap`. Sound: a separate
    FMOD event (`_sfxEvent`), `PlayerSfx.CamcorderLoopInstance`.
  - **The film cannot be set to a time**: Unity 5.6's `MovieTexture` has only
    play, pause and stop. A replay can start it at the recorded moment; after
    a drag of the bar it can only start again or stand on a still. The FMOD
    event can be moved (`setTimelinePosition`).
  - `_targetMaterial` is shared: give a copy its own material, or the
    watcher's camcorder shows the film too.
  - The flap: `camCorderAnimSetup` on the model copies the time of the
    runner's layer 1 (`toCamCorderIdle`, `toCamCorderIdle 0`) each frame. It
    takes `LocalPlayer.Animator` when its public `_playerAnimator` is empty, so
    on a copy set that field or pose it like the props of Q1.
- **Cassettes** (`WalkmanControler`): sound only,
  `PlayerSfx.PlayMusicTrack(_trackNum)` / `StopMusic()`.

## Q1, the rest: the opening in the plane

Site, skip and start values: game-notes *A new game*. Here: what is seen.

**All scene objects**, public fields of `Scene.TriggerCutScene` unless said.
`CleanUp` **destroys** most of them, and a loaded save has no such scene
(`setupCrashedPlane` destroys `Scene.PlaneCrashAnimGO`). They are not loaded
from `Resources` (only `CutScene/PlaneClouds` is), so **a replay watched later
has nothing to copy**, unless copies are taken during the opening.

| Who or what | Object | Animator |
|---|---|---|
| The plane | `planeAnim`; root moved by `planeController` | bool `begin` |
| The runner in the seat (not the player's body) | `playerSeatGo` | `toBook` for 1 s, `crashBegin`, `hitGround`, `crashStop`; floats `normCamX`, `normCamY` from the camera's turn |
| Timmy asleep | `timmySleepGo` | `crashBegin`, `hitGround`, `crashStop` |
| Passengers | children of `Passengers` with `setupPassengers` | `p1` to `p3`; `fallForward` after a **random** 0.1 to 0.4 s, `frontSeats` at 5.2 s, `flyBack` at 11.5 s |
| Loose things | `debrisInterior1`; `debrisInterior2` switched on | `startCrash` |
| The runner on the floor | private `crawl` (`setupPlayerCrawl` in `PlaneReal`) | `begin`, 3 s after the scene with Timmy starts |
| The cannibal who takes Timmy | private `Mutant`, a copy of `MutantOnPlaneReal` made in `ShowEnemies` | its own |
| Clouds | `clouds` (back at 10 m a second), `_stormClouds` | none |
| Switched on or off | `LightsFlight`, `LightsCrash`, `GlassAndStuff`, `Smoke`, `GroundElements`, `FrontOfPlane`, `ScreenFlight*`, `ScreenCrash*`; `PlaneInterior`'s material | none |

- **These have clocks of their own**, unlike the other cutscenes: record state
  and time of each, or the moment of each bool.
- **Order:** the seat; the book is taken (`getBook`, by the player, so no fixed
  time); 9 s later the book goes; 9.8 s later the screens change and the shaking
  starts. The crash, the ground and the stop come from events on the plane's
  clip (`planeEvents`). Then `startTimmyCutscene`, `CleanUp`,
  `startPlayerInPlane`.
- **Camera:** `CamFollowHead.flying` = at the seat (`playerSeatPos`), `aisle` =
  on the floor (`playerAislePosition`); after that the head as always. Recording
  the camera's place covers all three.
- **Standing up** is the runner's own body: `introStandBool`, layer 2, tag
  `getup`, at the plane's `standUpId`. The hull is the wreck, which every game
  has at its own place, so this last part can be shown.
- **Black here is another thing than in Q1:** the FSM `cameraFadeFSM` on
  `CutSceneController` draws it (`camOff` = to black, `camOn` = back), not
  `SleepCam`. The code switches `SleepCam` there only in VR. So "is it black"
  needs that FSM's active state too.
- A skip sets `planeAnim.speed` 60 and turns the lights, the glass and the
  front of the plane off; the scene with Timmy still plays.

## Q1, the rest: the red man

- `redmanSpawner.Start` starts **only the yacht and the cliff** routine. No code
  in the listing starts `doCave1Spawn` or `doCave2Spawn`; a call from scene data
  can't be ruled out. So `caveWalk1` and `caveWalk2` in the table above may
  never be seen.
- **Cliff** (`doCliffSpawn`, `doRedmanOnCliff`): from 20 s after the opening, on
  the day `canSeeRedDay` only. At one of `cliffSpawn[]` when the player is 110
  to 160 m away and within 60 degrees of its front. The same prefab,
  scale **1.15**, bool `caveWalk3`.
- He goes with bool `toRun` when the player is nearer than 90 m, farther than
  250 m, more than 70 degrees off, or after 40 s (looked at once a second);
  destroyed 3 s later (yacht: 10 s). Then `canSeeRedDay` = today + 1 to 3 days
  and he can come again: `doneCliffSpawn` is cleared and not saved. The yacht
  scene is once per save (`doneYacht`).
- **For a copy, remove `redmanSetup`.** It turns his head to
  `LocalPlayer.Transform` (the watcher, not the runner) and puts him on the
  ground each `LateUpdate`, so it would fight a recorded place. The head's turn
  must then be made from the runner's recorded place, or left out.
- Finding him live: public `redmanSpawner.redMan` is the yacht's; the cliff's is
  kept only in the routine. Private `animator` is the latest one's in both.

## Left for the game (not in IL)

- Which bools each story item sets, and which objects are `StoryPickUp`.
- Whether the red man's clips move him (root motion) or he stands in place.
- Whether `cliffSpawn[]` is filled, and whether anything starts the cave ones.
- How long each clip of the opening is; `CutSceneController`'s own FSM.
