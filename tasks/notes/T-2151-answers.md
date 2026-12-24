# T-2151, answers from the IL (questions: `T-2151-questions.md` at 3d09db502)

Read from the readable listing of `Assembly-CSharp.dll`; who writes the fields was checked with `tools/ILScan` on the installed DLL.
**Nothing here is proved live.** What a prefab holds (durations, which objects carry a class) is data and not read.
"Not saved" means: no `SerializeThis`, in a class marked `DoNotSerializePublic`.

**What has to be held** (saved, runs by the engine's time): the rain collector's water, `Fire2._fuel` (and `_lit`, `_putOutChance` when it runs out), food in `Cook`,
meat in the bag, the lit effigy, **the tree sap collector** (new), the enemy counts and offsets of `mutantSpawnManager` (new), and what fire destroys.

## 1. `RainCollector`

- Water comes only from `Update`: `if (Scene.WeatherSystem.Raining) _source.AddWater(_waterPerSecond * Time.deltaTime); else enabled = false;`. Nothing else is in it.
  It is the only caller of `WaterSource.AddWater`. Saved: `WaterSource._amount`.
- `RainCheck` (WorkScheduler) sets `enabled = Raining`, and every 60 s of `Time.time` calls `CheckForWater`: takes `(ElapsedGameTime - _lastUpdateTime) * _waterDryOutPerDay`
  away and stamps `_lastUpdateTime` (saved). That goes by the game's clock, so it stands already.
- **Hold:** skip `Update`. Nothing is caught up afterwards.

## 2. Fires

- **`Fire2`** saves `_lit`, `_fuel`, `_putOutChance`. Fuel is written only through the private `Fuel` setter: `Awake`, `UpdateLit`, `Action_LightFire` (to 10 when under 5), `Action_AddFuel` (+10 to 29).
  The loss is only in `UpdateLit`, called by `Update`: `Fuel -= (Raining ? DrainRateRaining : DrainRate) * Time.deltaTime`.
- At `Fuel <= 0.01`, in the same call: `CancelCook` is broadcast to the food (raw food becomes a pickup again), then `_putOutChance` goes down and `Off()` runs, or `DestroyFire()` when none was left.
- Other times, none saved: `_leafAdded` (flare, 2 s), `_leafDelay` + `LeafDelayTime` (wait before more fuel), Invokes `Action_EnableFireDamage` (2 s) and `BringBackLightFireIcon` (3 s).
- **Skipping `Update` for minutes is safe by the code:** it goes on with one frame's `deltaTime`, no stamp of the fuel exists. Meanwhile the light and flame size stand still,
  `CurrentLit` / `CurrentFuel` are not refreshed, and the player's keys at the fire do nothing. Only the two leaf times run out. The food on it is **not** held by this (question 3).
- **`Fire`** (old): `Lit` and `Fuel` are private without a mark, so not saved. Drains by `InvokeRepeating("Drain", 4, 4)`.
- **`FireStand`**: `Lit` and `Fuel` are saved, drained by `InvokeRepeating("Drain", 4, 4)`. It replaces itself by another prefab when built and when loaded, so none should be left to hold.

## 3. `Cook`

- Saved: `_decayState` and `_doneTime`, no more. Not saved: `_startTime`, `CurrentStatus`, `_cookDuration` (default 25), `_overcookDuration` (60), `_dissolveDelay` (never read).
- **Two Invokes, set in `Start`:** `CookMe` after `_cookDuration` (at once for dried meat, `_decayState >= 4`) and `OverCooked` after `_overcookDuration`. `_startTime = Time.time`, `_doneTime = 0`.
  No `Update`. A drying rack is the same class with long durations.
- `CookMe`: status Cooked, eat trigger on, raw pickup off, `GameStats.CookedFood`. `OverCooked`: status Burnt, `GameStats.BurntFood`, and with a `DissolvedPrefab` or
  `_destroyIfNotDisolve` it makes that prefab and destroys itself **in the same call**. Nothing spoils on a fire: `_decayState` only comes in from the meat.
- `OnSerializing`: `_doneTime += Time.time - _startTime; _startTime = Time.time`.
- `OnDeserialized` (coroutine): cancels both Invokes, calls `OverCooked` or `CookMe` at once if `_doneTime` is past it, waits for `Scene.FinishGameLoad`, sets `_startTime = Time.time`,
  then `Invoke("CookMe", _cookDuration - _doneTime)` and `Invoke("OverCooked", _overcookDuration - _doneTime)`, each only if some time is left.
- **Hold, the game's own way:** at the start `_doneTime += Time.time - _startTime`, note `IsInvoking` of each, cancel both; at the end `_startTime = Time.time` and Invoke again
  with duration minus `_doneTime`, only those that were pending (else `CookMe` counts twice in the stats).
- **The pot of stew** is a `Cook` too, driven by `CookStew` (saves nothing). Every ingredient calls `UpdateCookController()`: `_cookDuration = 30`, both Invokes anew,
  `CookMe` in 30 s and `OverCooked` in 60 s or 600 s, 60 when `_dryCooking`. It touches neither `_startTime`, `_doneTime` nor `_overcookDuration`.
  So for a stew `_doneTime` counts from the pot, not from the last ingredient, and the sum above is wrong: **stamp `Time.time` in a postfix on `UpdateCookController`** and count from there.

## 4. Meat in the bag

- State and time sit in `DecayingItemProperties` (`DecayProperties` is a property of `DecayingInventoryItemView`): `_state` and `_decayDoneTime`, both saved; the bag saves each view's `Properties`
  through `ActiveBonusMassSaver._itemsProperties`.
- The change is a **stamp in a list**: `LocalPlayer.ItemDecayMachine._commands`, sorted, each `_diiv` + `_decayTime` = `Time.time + (_decayDelay - _decayDoneTime) * MeatDecayDurationRatio`.
  `ItemDecayMachine.Update` looks at the first only and lets at most one a frame decay. Fresh to Edible to Spoilt; Spoilt and dried have no command.
- `_decayStartTime` (private, not saved) is the stage's start; `OnSerializing` writes `_decayDoneTime = Time.time - _decayStartTime`.
- **Bag shut:** no difference. `Decay()` changes the state, the materials, `ActiveBonus` and whether it can be dropped; nothing looks at the bag.
- **Hold:** `ItemDecayMachine` off (or skip `Update`), and at the end add N seconds to every `_commands[i]._decayTime` **and** to `_decayStartTime` of its `_diiv`.
  Without the shift all overdue meat turns right after, one a frame. `enabled` is set by the machine itself (on with a new command, off when empty): do not leave it off with commands in it.
- A cook's `DecayingPickUp._state` and a dropped piece's `DecayingItem` have no clock.

## 5. The effigy

`SerializableTimer` in full (`_doneTime` marked; `_startTime` is public in an unmarked class, but every load writes it anew):

```
Start():          if (!LevelSerializer.IsDeserializing) { _startTime = Time.time; _doneTime = 0; }
OnSerializing():  _doneTime += Time.time - _startTime; _startTime = Time.time;
OnDeserialized(): _startTime = Time.time;
```

- Only `enableEffigy` uses it. It saves `lightBool` and `timer`; `duration` is not saved there.
- **The timer starts in `Awake`, not when lit.** So an effigy that stood unlit for 5 minutes and is then lit, saved and loaded has 5 minutes less to burn. The game's own fault, by the code.
- Lighting: `receiveLightFire()` runs `lightEffigy()`, `Invoke("ShutdownFire", duration - 3)`, `Invoke("die", duration)`, `lightBool = true`. `Update` only reads the key.
- Load: `timer.OnDeserialized()`; if lit, `lightEffigy()` and both Invokes with `duration - _doneTime` (minus 3).
- `ShutdownFire` stops particles and sound. `die` runs `dieReal()`: `lightBool` false, pickups of bones, skulls and rocks, the building destroyed.
- **N seconds longer:** the time left cannot be read from an Invoke, and the timer does not give it (see above), so stamp `Time.time` when it is lit (postfix on `receiveLightFire`)
  and when a load sets the Invokes (there the time left is `duration - _doneTime`). Then: cancel both, Invoke both with what was left, and `timer._startTime += N`, for the lit **and the unlit**.
  If `ShutdownFire` had already run (last 3 s), only `die` again.

## 6. `FireDamage`

- The time is in `Update` alone: `usedFuelSeconds += Time.deltaTime` up to `FuelSeconds` (default 10), and `spreadTimer`, which calls `Spread()` every `SpreadInterval` + up to 1 s and sets the
  neighbours alight (also by the message `Burn`). The flames are `FireParticle`, with their own `Update` taking `MyFuel` down by `deltaTime`.
- `isBurning` and `usedFuelSeconds` are private, so not saved: **a burning thing loads unburnt.** Only the end is in a save.
- The end, `FinishedBurning()`: makes `MyBurnt`, sends `Burnt`, and with `DestroyWhenComplete` destroys `DestroyTarget` or itself. For a tree, `TreeHealth.Burnt` counts as
  `CutTree` and destroys its `LodTree`. `FireDamageTree` itself only stops burning.
- **Hold:** skip `Update` of `FireDamage` and of `FireParticle`. No stamps, nothing is caught up.

## 7. Traps and cages

- `RabbitCage` saves `Rabbits`: changed only by the player's keys. No time.
- `trapTrigger` (rabbit, fish and the large ones) saves `TrappedName`, `TrappedMutantNames`, `TrappedMutantPositions`; `sprung` goes by the tag. Its Invokes (`enableTrigger`, `enableTrapReset`,
  `EnableCutTrigger`, `disableHitbox`, `disableAnimator`; 0.2 to 4 s) change nothing saved. **Nothing changes by time alone.**
- But a trap still springs when an animal, fish or enemy walks in, and that is saved: it hangs on whether they are held, not on a clock.

## 8. The rest

From a scan of the whole DLL (`pc-2026-12-24-tester-1cw/saved_by_time.cs.txt`: fields written by a method that reads the time, is invoked, is a waiting coroutine, or by what it calls, two calls deep).

**Runs on, hold it:**

| Type | Field | Method | By |
|---|---|---|---|
| `TreesapSource` | `_amount` | `AddRandomAmount` (+0 to 3, up to `_maxAmount`) | `InvokeRepeating` 300 s from `Awake`, no look at the game's clock |
| `mutantSpawnManager` | `offsetSkinny`, `offsetSkinnyPale`, `offsetRegular`, `offsetPale`, `offsetCreepy`, `offsetPainted`, `offsetSkinned` (up to 0); public `desiredSkinny` and the other six (up to `max...`) | `addToMutantAmounts` | `InvokeRepeating`, first after 1 s, then every 160 s (220 s after a load) |
| `animalController` | `setSpawnDelay` (`addSpawnDelay` + `Time.time`) | `addToSpawnDelay`, on an animal hit or killed | stamp: running time uses the delay up. A load keeps the old number as it is |
| `animalController` | public `totalFish` | `spawnTurtles` | coroutine |
| `redmanSpawner` | `doneYacht`, `doneCave1`, `doneCave2`; public `canSeeRedDay`, `doneCliffSpawn` | its spawn coroutines | `Time.time` (40 to 100 s) and waits, once he was set off |

**Goes by time but stands already:** `Clock.ElapsedGameTime`, `NextSleepTime`; `WeatherSystem.LastRainTime` (stamp of the game's clock, though the rain itself starts and stops by
`InvokeRepeating("RainChance", 150, 60)` and is not saved); `ItemSource._amount` (`InvokeRepeating` 300 s, but does nothing while `DeltaTimeOfDay <= 0`; that tick is lost);
`GardenDirtPile` (`Growth` repeats every 30 or 60 s, reads the game's clock).

**Written shortly after an action, not by waiting:** `Dockable._docked` (1 s after a move), the `...Architect._wasPlaced` flags, `BuildingHealth` / `FoundationHealth` (time is only the
0.5 s gate between hits), `WeaponRackSlot._storedItemId`, `Craft_Structure._presentIngredients`, `LogControler._logs`, `artifactBallPlacedController.currentState` (set by its own `Update`
from where the ball is), `BurnDummy` on a body in a `MultiHolder` (coroutine: a body burning goes on), `CaveMapDrawer`, `WalkmanControler._lastDayUsed`, task and book conditions near a place.

**The player's own:** `PlayerStats` and its data (`AirBreathing`, `CaloriesSystem`, `Fuel`, `Infection`, `PhysicalStrength`, `Sanity`, `Skills`), `PlayerTuts`, `AchievementsManager`, `PlayerClothing`,
`ActiveAreaInfo`, `PassengerManifest`.

**Public fields of unmarked classes:** 321 types in `Assembly-CSharp` hold one that is written by time, nearly all of them the player, enemies, AI and camera. Whether their objects carry
`StoreInformation` is data, so this part is **open**; best asked in a loaded game: every `StoreInformation` object's components against the scan's `p` lines. `UnityScript` types: also only scanned, not read.
