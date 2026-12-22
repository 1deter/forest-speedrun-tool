# The stat dial and held pictures: IL answers for T-1219 and T-1218

Read on 2026-12-22 with `tools/ILScan` from the installed `Assembly-CSharp.dll`;
no game was started and **nothing here was proved live**. "Read" = in the IL.
"Inferred" = my conclusion from it. "Data" = it sits in a prefab or scene, so
IL can't say it.

## Q1. What writes the dial

**Read.** `PlayerStats.Update()` (private, instance) writes it itself, **every
frame**, straight into the pieces; there is no drawing method apart from the
armour marks. It also runs while `timeScale` is 0 (it tests only that
`Scene.Atmosphere` exists and that this is no dedicated server).
It reaches the pieces by its private field `Hud` or by the static `Scene.HudGui`
(the same object: `Awake` copies one to the other).

All pieces are public instance fields of `HudGui`. `UISprite` fills are set by
the `fillAmount` property (`UIBasicSprite`, clamped to 0..1).

| Piece | Field (type) | What is set |
|---|---|---|
| Health | `HealthBar` (`UISprite`) | `fillAmount` |
| Health it is healing to | `HealthBarTarget` (`UISprite`) | `fillAmount`; `enabled` only while `Health < HealthTarget` |
| Stamina, energy | `StaminaBar`, `EnergyBar` (`UISprite`) | `fillAmount` |
| Stomach | `Stomach` (`UISprite`) | `fillAmount` |
| Starving timer | `StomachStarvation` (`UISprite`) | its object `SetActive`, `fillAmount` |
| Water | `Hydration` (`UISprite`) | `fillAmount` |
| Thirst damage timer | `ThirstDamageTimer` (`UISprite`) | its object `SetActive`, `fillAmount` |
| Armour rings | `ArmorBar`, `ColdArmorBar` (`UISprite`) | `fillAmount` |
| Armour marks | `ArmorNibbles` (`UISprite[]`) | `enabled` and `color`, **on change only** |
| Air | `AirReserve` (`UISprite`) | its object `SetActive`, `fillAmount` |
| "Low" marks | `HealthBarOutline`, `StaminaBarOutline`, `EnergyBarOutline`, `StomachOutline`, `ThirstOutline`, `AirReserveOutline` (`GameObject`) | `SetActive` |
| Damage flash | `StomachStarvationTween`, `ThirstDamageTimerTween` (`TweenColor`) | `ResetToBeginning()`, `PlayForward()` at each hit |
| Energy flash | `EnergyFlash` (`GameObject`) | `SetActive`, from two coroutines, not `Update` |

- The low marks are only switched on and off by the code. **Data:** whether they
  blink by a tween of their own.
- `ArmorNibbles` are written by `PlayerStats.UpdateArmorNibbles()` (private,
  instance, no arguments), called from `Awake`, the `OnDeserialized` routine,
  `AddArmorVisible` and `HitArmor`.
- `EnergyFlash` is on during `PlayerStats.AdrenalineRush` and during
  `WalkmanControler.RegenerationRoutine` (music playing, `Energy < 100`).
- Four places outside `Update` also write `StomachStarvation` (on) and
  `Hydration`: `setupFirstDayConditions`, `KillPlayer`, the `WakeFromKnockOut`
  and `OnDeserialized` routines.
- Not `PlayerStats`: the stealth eye (`EyeIcon`, `EyeIconFill1`, `EyeIconFill2`)
  is written by `playerStealthMeter.Update`; `FuelReserve` by
  `chainSawAttackSetup.Update` and `flameThrowerController.Update`.

**When to write over it.** Read: NGUI builds the picture for all panels in one
go, in the first `UIPanel.LateUpdate` of the frame. Inferred: values written in a
plugin's own `LateUpdate` may come after that and never show, because the game's
next `Update` puts the watcher's back first. A Harmony postfix on
`PlayerStats.Update` is always in time.

## Q2. What it reads, and the scaling

**Read**, all from `PlayerStats.Update` and instance fields of `PlayerStats`
unless said. "Recorded" = `src/Game/PlayerStateReader.cs` keeps it: every float,
int and bool field of `PlayerStats`, private ones too, but no arrays, no nested
objects and no property backing fields.

| Piece | Value | Recorded |
|---|---|---|
| `HealthBar` | `HealthResult` = 0.5 + `Health` / 200 (so 0.5 is empty, 1 is full) | yes, both |
| `HealthBarTarget` | `HealthTargetResult`: the same sum on `HealthTarget`; goes up by at most `fixedDeltaTime` a frame, down at once | yes, both |
| `StaminaBar` | `StaminaResult` = 0.5 + `Stamina` / 200 | yes, both |
| `EnergyBar` | `EnergyResult` = 0.5 + `Energy` / 200 | yes, both |
| `ColdArmorBar` | `ColdArmorResult` = 0.5 + cold pieces / 20 | yes |
| `ArmorBar` | `ArmorResult` = `ColdArmorResult` + other pieces / 20 | yes |
| `Stomach` | from 0.21 to 0.81 as `Fullness` goes from 0.2 to 1 | yes |
| `StomachStarvation` | from 0.21 to 0.81 as `Starvation` goes from 0 to 1 | yes |
| `Hydration` | 1 - `Thirst` | yes |
| `ThirstDamageTimer` | 1 - `ThirstCurrentDuration` / `ThirstSettings.DamageDelay` | the first; the delay is a setting (data) |
| `AirReserve`, rebreather | `AirBreathing.CurrentRebreatherAir` / `.MaxRebreatherAirCapacity` | **no** |
| `AirReserve`, lungs | `AirBreathing.CurrentAirPercent`, smoothed | **no** |

- Always out of 100. The strength's "most" plays no part: `Update` clamps
  `Health` to 0..100 and `Energy` to 10..100.
- Pieces are counted in `CurrentArmorTypes` (public `ArmorTypes[]`, ten used):
  cold = `DeerSkin` (2) and `Warmsuit` (16); other = `LizardSkin` (1),
  `Leaves` (4), `Bone` (8), `Creepy` (9).
- `private` are the six `...Result` fields; the stats themselves are public.

When the parts are on:

| Part | On while | From recorded values? |
|---|---|---|
| `HealthBarTarget.enabled` | `Health < HealthTarget` | yes |
| `HealthBarOutline` | `Health < 20` | yes |
| `StaminaBarOutline` | `Stamina < 30` | yes |
| `EnergyBarOutline` | `Energy < 40` **or `IsCold`** | the energy half only |
| `StomachOutline` | `Fullness < 0.6` | yes |
| `ThirstOutline` | `Thirst` above `ThirstSettings.TutorialThreshold`; left as it was from 1 up | yes, with that setting |
| `StomachStarvation` | on at `Fullness < 0.2`, from day `StarvationSettings.StartDay`, not dead or asleep; off from 0.2 up | yes, with that setting |
| `ThirstDamageTimer` | on at `Thirst >= 1`, from day `ThirstSettings.StartDay`, not dead; off below 1 | yes, with that setting |
| `AirReserve` | `WaterViz.ScreenCoverage` above `AirBreathing.ScreenCoverageThreshold` | **no** |
| `AirReserveOutline` | lungs: always; rebreather: below `AirBreathing.OutOfAirWarningThreshold` | **no** |

**Armour marks.** With N = `ArmorNibbles.Length`, mark `i` shows
`CurrentArmorTypes[(N - 1 - i + ArmorVis) mod N]`: off when `None`, else in the
colour from `GetArmorSetColor(type)` (public, only reads
`ArmorSets[...].NibbleColor`). With the warm suit (`CurrentArmorTypes[0]` = 16)
every mark is on in its colour.

**Missing from today's runs:**

1. `CurrentArmorTypes`. `ArmorVis` is recorded, and the two armour results give
   how many cold and how many other pieces there are, but not which slot or
   which of the four other types. An old run can show the rings right, and the
   marks only by number.
2. `IsCold` (public property over a backing field). **The recorded `Cold` is not
   it:** `Cold` is a separate field that no method in `Assembly-CSharp` reads or
   writes. Inferred: the replay bar's "Cold" value never changes.
3. The air values, and whether the head is under water.
4. `EnergyFlash`. Inferred: a jump in the recorded `NextAdrenalineRush` marks the
   start of the adrenaline one; it lasts about 2 s or less.

## Q3. Does it do more than draw

**Yes, a lot. `PlayerStats.Update` must not be called or fed the runner's
numbers.** Read, all in that one method:

- Changes stats: energy when sitting, stamina coming back, health moving to
  `HealthTarget`, hunger, thirst, starvation, body temperature, frost.
- Damage by `Hit(...)`: starving, thirst (also raises
  `BleedBehavior.BloodAmount`, the red screen), drowning, frost.
- Sounds: `AudioListener.volume` fades to 0.2 at `Health` of
  `GreyZoneThreshold` or less; the breath, drowning, dying, rebreather and
  fire-out events.
- `PlayerTuts`: low health, low energy, hungry, starving, thirsty, thirst damage.
- `EventRegistry.Player` gets `SurvivedDay` at each new day.
- Animator `coldFloat`, two PlayMaker values, `Calories`, `Sanity`.

**The one call that only draws** is `UpdateArmorNibbles()`, and it reads the
watcher's own `CurrentArmorTypes`. For the rest there is none, so a replay sets
the pieces itself with the sums of Q2.

**Three traps when it does** (the reads are read, the advice is inferred):

1. **`AirReserve` must be off again before the next `Update`.** `Update` tests
   whether that object is active: with the watcher's head above water and it on,
   it plays the gasp, resets the watcher's lungs and turns it off. Left to the
   replay alone that is a gasp **every frame**.
2. **`StomachStarvation` too.** Found on with the watcher fed, `Update` resets the
   watcher's `Starvation` and `StarvationCurrentDuration`. Found off with the
   watcher starving at `Starvation` 0, it resets the duration as well.
3. So either draw those two on copies of their own, or remember their state in a
   postfix and put it back in a prefix of the same method.

**Leaving the replay.** The fills and low marks come back by themselves at the
next `Update`. These do not, always:

- `ArmorNibbles`: call `UpdateArmorNibbles()` once.
- `Hydration`, `ThirstOutline`, `ThirstDamageTimer`: not written while the
  watcher is dead, before the thirst start day, or with the inventory component
  disabled (`Hydration` is, with the no-survival cheat on).
- `StomachStarvation`'s fill: written only while it runs.
- `EnergyFlash`: nothing turns it off outside its two coroutines.

Keeping the watcher's values from before and writing them back covers all of it.

## Q4. What switches the dial on and off

**Read.** Two switches, both set in `HudGui.CheckHudState()`:

1. **The camera** `HudGui.GuiCamC` (`Camera.enabled`, set through
   `SetGUICamEnabled`). On only when the player exists, `CurrentView` is not
   `Pause`, `Scene.Atmosphere.Sleeping` is false, and the private counter
   `_hudCameraOffCounter` is 0.
2. **The object** `HudGui.ToggleableHud`: active = `PlayerPreferences.ShowHud`, the
   game's SHOW HUD option.

`CheckHudState` runs **only when called**, not every frame: from `ShowHud`,
`Start`, `TogglePauseMenu`, `PlayerInventory.Open` and `Close`,
`PlayerPreferences.ApplyValues`, a cave door and the end of loading.

`HudGui.ShowHud(bool)` moves the counter: false adds one, true takes one off (not
below 0). Each hide needs its own show. Who calls it:

| When | Hides | Shows again |
|---|---|---|
| Pause menu | `TogglePauseMenu(true)` | `TogglePauseMenu(false)` |
| Survival book | `Create.OpenBookSequence` | `Create.CloseTheBook` |
| Sleep | `GoToSleep`, `GoToSleepFake` (by `ToggleAllHud`) | `TurnOffSleepCam`, `WakeFake` |
| Black screen | `forceBlackScreen` (by `ToggleAllHud`), `BlackScreen` | `forceBlackScreen`; for `BlackScreen` the waking routine |
| Cutscenes that lock the player | `playerAnimatorControl.lockPlayerParams` | `unlockPlayerParams` |
| Death | `KillPlayer`, `KillMeFast` | `WakeFromKnockOut`, unless `doneDragScene` |
| Waking in the cave | object `HudGui.GuiCam` off in `hangingInCaveCutScene` | on in `releaseFromHanging`, with `ShowHud(true)` |
| Plane opening | `TriggerCutScene.beginPlaneCrash` | `CleanUp`, `disablePlaneCrash` |
| Taking Timmy | `PlayerPickupTimmyAction` | the same routine |

- **The bag does not hide it**: `PlayerInventory.Open` only turns off
  `HudGui.Grid` (the messages). Inferred: the dial stays up there.
- That camera draws the lower-left messages as well, so switching it off for a
  replay takes those along.
- `HudGui.HealthHudWidget` (`UIWidget`) looks by its name like the dial's own
  parent. The code touches it once, to disable it in VR.
- **Data:** whether the dial hangs under `ToggleableHud` and under
  `HealthHudWidget`. One look at the parents of `HealthBar` settles it.

**For the replay (inferred):** none of these is recorded, so the runner's dial
going away in the book or a cutscene has to come from what the replay knows of
those moments. Don't use `ShowHud` for it: a missed pair leaves the watcher
without a HUD.

## Q5. Timmy's drawings

**Read** (`DrawingsInventoryItemView`, a kind of `InventoryItemView`):

- `_ids`: public instance `List<int>`, the drawings owned, in the order taken.
  `_usedIds`: the same, those already put up on a wall. Saved with private counts.
- The picture in the hand is the **last** entry of `_ids` (0 when the list is
  empty). `SetLast(int)` (public) adds one, from `DrawingPickUp.MainEffect`;
  `PopLast()` (public) moves the last to `_usedIds`, from `DrawingsPlacer`.
- The renderer is the one **on the held object itself**:
  `_held.GetComponent<Renderer>()`, no child. `RefreshMaterial()` sets its
  **`sharedMaterial`** to `Prefabs.Instance.TimmyDrawingsMats[id]` (public
  `Material[]`, public static `Instance`); it sets the bag's own picture too.

**For a replay (inferred):** record the last entry of `_ids` when it changes, and
set `sharedMaterial` on the copy's own renderer. Don't call `SetLast` or
`RefreshMaterial`: they act on the watcher's bag.

## Q6. The camcorder

`world-6-cutscenes-sleep.md` Q3 (branch `claude/project-thread-biv2ut`) has the
opening, closing and rewinding. New here:

**Which renderer.** None is named in the code. `VideoStreaming` (public field
`CamCorderControler._videoPlayer`) puts the film in the `_EmissionMap` of its
public `Material _targetMaterial`. **Data:** the renderer is the one on the held
model that uses that material; find it by comparing `sharedMaterial`.

**Which members say what:**

| | Member |
|---|---|
| The tape | `_loadedTapeIndex` (private int, -1 = none), into `_tapesInfo[i]` (public: `_itemId`, `_trackNum`, `_path`, `_sfxEvent`); the controller is the private static `_instance` |
| Rewinding | `_rewinding` (private), static `IsRewinding()`; the clip shown is `_rewindClipName` |
| Loading | `_videoPlayer.IsReading` (also true while playing) |
| Playing | `_videoPlayer.IsPlaying` (from `MovieTexture.isPlaying`) |
| How far | **nothing.** `MovieTexture` has `duration`, but no time |

So how far = the time since `IsPlaying` became true. The recorder has to note
that moment. Pausing the game may not pause the film: not settled by IL.

**A film at a given second: there is no such call.** `MovieTexture` in this
Unity has only `Play()`, `Pause()` and `Stop()`. Inferred: play it muted from the
start and pause it when that second is reached. That takes as long as the film
has run, so after a jump on the bar the picture comes late or stays a still.

**Without the sound: yes.** The film and its sound are apart.
`VideoStreaming.Play(path)` shows only the picture; the sound is
`PlayerSfx.PlayCamcorderLoop(...)`, started by `CamCorderControler.OnReadTape`.
Inferred, safest for a copy: load the `MovieTexture` from `Resources` at `_path`,
put it on a material of the copy's own, call `Play()`. Three things to know:

- A copied `VideoStreaming` brings its `UnityEvent`s. `OnStoppedTape` is called by
  no code, so it is probably hooked to `_onStop` in the prefab (data): a copy that
  stops could cut the watcher's sound. Leave the component out.
- `Resources` gives everyone the same `MovieTexture` object: with the same tape in
  the watcher's own camcorder, the two share one playback.
- `RewindVideoStreaming` shows the rewind icon and reads the watcher's key. Leave it
  out of a copy too.

**"Counted as watched" does not exist** in `CamCorderControler`, `VideoStreaming`
or `RewindVideoStreaming`. What is kept is which tape is loaded.

## Q7. The map

**Pieces (read, `MapInventoryItemView`):** public `List<bool> _revealedPieces`,
four entries, saved. The pieces on the held map are the objects
`_piecesRendersHeld[0..3]` (public `GameObject[]`), each `SetActive(true)` by
`AddPiece(int, bool)`; `_piecesRenders` are the ones in the bag.

The held model's `localPosition` depends on which pieces there are, tested in this
order:

| Pieces | `_held.localPosition` |
|---|---|
| 1 and 3 | `_startHeldPosition` (private, read at the first `Init`) |
| 1 | that of `_piecesItemsHeld[1]` |
| 3 | that of `_piecesItemsHeld[3]` |
| neither | halfway between `_piecesItemsHeld[0]` and `[2]` |

**The pin (read, `CaveMapDrawer`):** `_playerPositionPin` (public `Transform`), on
while `_targetMeshFilter`'s object is active. `Update` writes its `localPosition`
each frame from `LocalPlayer.Transform`:

- x = from 0.5 to -0.5 as the world x goes from `_mapXmin` to `_mapXmax`
- y = from -0.5 to 0.5 as the world z goes from `_mapZmin` to `_mapZmax`
- z = 0

`_mapZmin` is -1178.557 in caves and -1708 outside, set each frame; the other three
are public fields (data). So the runner's pin follows from the recorded position
and whether they were in a cave. Nothing extra to record.

**The drawn part (read):** which squares have been walked is in `_visitedAreas`
(caves) and `_worldVisitedAreas` (outside), public `bool[,]` of `_gridSize` + 1 a
side, first index along z, second along x. It is shown as the `alpha` of the mesh's
vertex colours, vertex (`_gridSize` - x) * (`_gridSize` + 1) + z. The paper is
`_caveMap` / `_caveMapBG` in caves, `_worldMap` / `_worldMapBG` outside.
`_compass` is on when the compass is owned and not in the left hand.

**For a replay (inferred):**

- Record `_revealedPieces` (four bits) and, for the drawn part, both grids at the
  start; the squares added later follow from the recorded path.
- A copy must not keep a running `CaveMapDrawer`: it would mark squares, move the
  pin and stash the map **from the watcher's place** (`CheckMaterialToggle` calls
  the watcher's `StashEquipedWeapon`). Read the numbers, then remove it.
- The copy needs its own mesh, or the watcher's map changes with it.

## Left for the game (not in IL)

- Where the dial's pieces hang (under `ToggleableHud`? `HealthHudWidget`?), and
  whether the low marks blink by themselves.
- The settings of `ThirstSettings`, `StarvationSettings` and `AirBreathing`, the
  colours in `ArmorSets`, the length of `ArmorNibbles`.
- Whether the recorded `Cold` really never changes in a run.
- The camcorder's screen renderer, and what its `UnityEvent`s call.
- `_mapXmin`, `_mapXmax`, `_mapZmax`, `_gridSize` as the prefab has them.
