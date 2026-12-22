# T-1210 block 3 (IL): clock, weather, sway, clouds, birds' time

From the readable listing of `Assembly-CSharp.dll`; the clock lines were
checked with `tools/ILScan`. Nothing proved live. "Shader" = what a compiled
shader does with a value, which the code can't show.

## Short answer: what stops each thing

denis saw the time of day, the birds and the leaves move in a paused replay.
All three run on `Time.deltaTime`, each in its own script.

| Thing | Held by | Exact value can be put back? |
|---|---|---|
| Time of day | `TheForestAtmosphere.GameTimeScale = 0` (public static float, normally 1) | yes, write `TimeOfDay` |
| Trees, bushes | three private floats of `SetupAdvancedFoliageShader` written back each fixed step | yes: they are the whole phase |
| Terrain grass | four private `Vector2` of `AdvancedTerrainGrass.Wind`, but its jitter reads `Time.time` | yes, only by writing the shader values ourselves |
| Birds | the game's own `lb_BirdController.AllPause()` / `AllUnPause()` | place and pose have to be recorded (`animals.md` A3) |
| Volumetric clouds | material `_TimeMult`, `_TimeMultSecondLayer` | yes, see *Clouds* |
| Everything at once | `Time.timeScale = 0` | no, only holds |

`Time.timeScale = 0` also stops the physics, all Animators in normal mode,
particles and the shaders' own `_Time`. The one shader value found that
runs on unscaled time is `_SheenTime` (the shine on pickups,
`SheenTimeManager`). So for a **pause** it is the one switch that misses
nothing, if the replay camera and the replay's own clock use unscaled time.

**Setting the time of day does not bring the sway back.** The sway knows
nothing of the clock; it has its own counters (below).

## Q3. The clock: one place, and its switch

- `TheForestAtmosphere.Update` is the only thing that turns it:
  `step = Time.deltaTime * RotationSpeed * GameTimeScale`; x 600 while
  `Sleeping`, x 2 while `Moon.enabled`. Then `TimeOfDay += step`,
  `DeltaTimeOfDay = step / 360` (public double, days), `TimeOfDay %= 360`,
  and `FMOD_StudioEventEmitter.HoursSinceMidnight` from it.
- `RotationSpeed` is a public instance float, in degrees of `TimeOfDay` per
  second of scaled time (`deltaTime`) by day; at night the step is doubled. The
  constructor's 45 is surely overridden by the scene: read it live.
- **Hold with `GameTimeScale = 0`.** Only the console writes it
  (`_gametimescale`). `DeltaTimeOfDay` becomes 0 too.
- **Do not hold with `Animate = false` alone:** that skips the block, so
  `DeltaTimeOfDay` keeps its last value, and `Clock`, hunger, thirst and days
  survived go on counting from it. If used, also write `DeltaTimeOfDay = 0`.
- Writing `TimeOfDay` every frame **without** a hold has the same leak:
  `ElapsedGameTime` adds `DeltaTimeOfDay`, it never looks at `TimeOfDay`.
- The rest of that `Update` must go on: sun and moon rotation, colours,
  ambient, fog colour, cave fade, visible distance (`Visibility` 1 a frame
  towards `ForCurrentScaled`), shadow distance, cloud shadow alpha, wind.
  Not in `Update`: fog roll `ChangeFogAmount` (Invoke, every 600 s: random 700
  to 2000) and moon brightness `ChangeMoonLight` (Invoke, every 10 s: random
  0.65 to 1, then followed at 0.01 a second). Both go on during a hold.
- **The sun lags behind on purpose** (`DelayedTimeOfDay`, game-notes). Set
  `ForceSunRotationUpdate = true` **every frame**: `Update` clears it after
  one use. In the dark (`Clock.Dark`) it snaps anyway. The moon always
  follows `TimeOfDay` directly.
- **Light only:** `OverrideLightingTimeOfDay` (public bool) with
  `LightingTimeOfDayOverrideValue` (public float) puts the **sun** (its light,
  sky colour and day / night) at a value and snaps each frame, while
  `TimeOfDay` and all game logic stay as they are. The moon's direction still
  comes from `TimeOfDay`, so night shadows would be off. The game uses it in
  the plane crash scene; the aerial map capture uses it too. For a replay
  this avoids every side effect in Q1.

## Q1. Who does something at a time of day

Nothing compares old and new time: each reader looks at the value now. So a
**jump over** a window fires nothing, and **going back into** one fires again.

| Reader | At | Effect | Jump / backwards |
|---|---|---|---|
| `Clock.Update` | inside 266 to 270 (both excluded), private `DaySwitch` false | private `ChangeDay()`: `Clock.Day + 1`, plane moss | jump over: no new day. `DaySwitch` clears above 270 only, so 271 -> 268 **counts another day**; 268 -> 200 -> 268 does not. Crossing 0 does nothing |
| `Clock.Update` | above 88 and below 270 = dark | `GoDark()` / `GoLight()`, once per change | fires on every change, in both directions |
| `MoonPhaseSystem.Update` | above 270 or below 88 | new moon phase if `Clock.Day` changed | follows the day |
| `mutantController` | day 0, between 270 and 359 | holds spawning on the first morning | reads only |
| `visRangeSetup`, `torchLightDetector` | 50 to 90, 270 to 310; 85 and 272 | how well enemies see the player | reads only |
| `snowDustController.spawnLightningBugs` | 74 to 220 | no caller found in the class: seems dead | |

- `GoDark` / `GoLight`: `Clock.Dark`, `Clock.Temp` rolled, the objects
  `NightTimeSfx` / `DayTimeSfx` switched, and **4 s later**
  `sceneTracker.WentDark` (night animal numbers, spawners updated) or
  `WentLight` (day numbers, **every active cannibal sent `switchToSleep`**,
  spawn amounts, next spawn; with the no-enemies-by-day cheat all enemies
  removed). `GoLight` also wakes a sleeper (`SleepUntilMorning`).
- **Food spoiling** uses `Time.time`, not the clock.
- **Plants** (`GardenDirtPile`), water collectors, greeble regrowth, fish
  coming back, `NextSleepTime`, frost start day use `Clock.ElapsedGameTime`,
  so writing `TimeOfDay` does not touch them.
- **Hunger, thirst, `DaySurvived`** add `DeltaTimeOfDay`; a whole day survived
  publishes the event `SurvivedDay`. All stop with `GameTimeScale = 0`.
- The stats page's day is `Clock.Day`.

## Q2. `Clock.Dark`, `ElapsedGameTime`

- `Dark` (public static): `GoDark` / `GoLight` from `TimeOfDay`, each frame.
  `IsCave()` flips it on entering a cave, but the next `Update` sets it back
  from the time.
- `ElapsedGameTime` (public float, days) = `ElapsedGameTimePrecise` (public
  double) `+= DeltaTimeOfDay` each `Clock.Update`. To set it, write the
  **precise** one, or the next frame undoes it.

## Sway: what drives it

### Trees and bushes: `SetupAdvancedFoliageShader`

One object, tag `Afs`, also `TheForestAtmosphere.afs` (public).

- Private `afsUpdateWind()` runs in **`FixedUpdate`** and sets the global
  shader values. The phase is three private floats, 0 at `Awake`, only added
  to:

  | Field | Adds per fixed step | Goes to |
  |---|---|---|
  | `domainTime_Wind` | `2 * temp_WindFrequency * dt` | `_AfsTimeFrequency.x`; also the swing in `_AfsGrassWind` |
  | `domainTime_2ndBending` | `dt` | `_AfsTimeFrequency.y` |
  | `domainTime_Grass` | `temp_WindJitterFrequency * dt` | `_AfsWaveAndDistance.x` (x 0.1) |

- Strength and direction: `_Wind` (`Wind`, w doubled), `_WindStrengthTrees`,
  `_AfsGrassWind`, `_AfsWaveAndDistance.z`. Direction = the object's
  `forward` if `SyncWindDir` (data). `Wind.w = WindIntensity^2 * 1.5`, written
  each frame by `TheForestAtmosphere.UpdateFoliageShaderWind`.
- No code changes `WindFrequency` after the constructor / prefab, so the first
  and third counters are straight lines in game time.
- **Hold:** write the three floats back to the same values in every
  `FixedUpdate` of ours. The game then adds one step each time, so the result
  stands still. Written once per frame instead, it would tremble by a step.
  Don't switch the component off: its `Update` gives the foliage its sun
  direction and colour.
- **Bring back a moment:** the three floats + `WindIntensity`. Record the
  floats once at the start (they run with game time from there) and the wind
  strength about once a second.
- No random seed in the code. Any difference from tree to tree must come from
  place or mesh colours in the shader (**live**).

### Wind strength: `TheForestAtmosphere.UpdateWind`, each frame

- `WindIntensity = windBase * h + windGust`; h = 1 to 2.5 by the **player's**
  height (150 to 300 m), so it depends on where the watcher stands.
- Base: random target 0 to 0.4, held 60 to 600 s. Gust: random 0.2 to 0.7
  every 15 to 120 s. Unity `Random`, no seed of its own: can't be computed
  again, only recorded.
- **Put it by hand:** `debugWind = true`, `debugWindIntensity = value` (both
  public; only the console writes them). It also feeds the wind sounds.

### Terrain grass: `AdvancedTerrainGrass.Wind`

- `Update` moves private `uvs`, `uvs1`, `uvs2`, `uvs3` along `forward` by
  `dt * speed * layer speed`, wrapped at 1, sets `_AtgWindUVs` to
  `_AtgWindUVs3`, `_AtgWindDirSize`, `_AtgWindStrengthMultipliers`, `_AtgGust`
  and draws the texture `_AtgWindRT`.
- Jitter `_AtgSinTime` comes from **`Time.time`**, which can't be set.
- Direction wanders: a new random turn of 5 to 20 degrees every 10 to 25 s
  (private `currentEulerAngle`, `targetEulerAngle`, `deltaEulerAngle`,
  `nextChangeWindDirectionCounter`; object's `localEulerAngles`).
- Strength: its `WindZone.windMain` = start value x (`WindIntensity` + 0.8) x
  1.1. It is the only script using a `WindZone`; Unity itself also moves
  Tree Creator / SpeedTree trees by it, if any (**live**).
- **Hold:** switch this component off: nothing else is in its `Update`, and
  the last shader values stay.
- **Bring back a moment:** component off, then set those values ourselves,
  `_AtgSinTime` from the recorded game time, and draw the texture with its
  private `m_material`. Eight wrapped floats + one angle a sample.

### Other writers of the same shader values

`Wind` (sines of `Time.time`, `_Wind` each `Update`, random every 60 s, rain
wetness), `foliageWind` and `AfsWindFake` also set `_Wind`. If one of them is in
the scene it overwrites `_Wind` after the fixed step. **Live: is any of the
three active?**

## Clouds

- **Volumetric** (`RaymarchedClouds` on the main camera,
  `WeatherSystem.vClouds.materialUsed`): the scripts never move them. The
  shader scrolls by its own time; the package's copy of the sum in
  `CloudsEvent` reads: offset = `time * 0.001 * _WindDirection.xz * _TimeMult`,
  second layer `_TimeMultSecondLayer`, with time = `Time.time`.
- So the offset is a product: writing `_TimeMult = original * T / Time.time`
  each frame (both layers) shows the clouds of game time T, held or running.
  Setting it to 0 would hold too, but the clouds jump. **Live check needed:**
  that the shader does what the copy does.
- **The other sky** (`uSky.DistanceCloud`, volumetric clouds setting off / low):
  its script writes colours only; any movement is in the shader.
- Cover and shade are the weather's values below.

## Q4. `WeatherSystem`

| Part | Where |
|---|---|
| Rain roll `RainChance` | Invoke: after 150 s, every 60 s; then `TryRain` 5 s later |
| Clear sky cloud roll `RandomClouds` | Invoke, every 30 s, only in `State` Idle |
| Rainbow off, flash off | Invoke, 60 s / 0.5 s |
| Washing the player in rain | coroutine, every 4 s |
| Cloud easing, rain **start**, snow / rain swap by place, cave filter | `Update` |

- `State` (private enum): 0 Idle, 1 GrowingClouds, 2 ReducingClouds,
  3 Raining. A roll of 2 to 6 sets state 1; rain starts when the growing
  clouds reach their target (`GrowClouds` -> private `DoRain`).
- **`enabled = false` is not enough.** Invokes and the coroutine run on. Rain
  that falls keeps falling and clouds stay, but the next rolls can still
  **end** the rain (`TryRain` -> `AllOff`, state 2, rainbow, sound) or leave
  state 1 behind. Also call `CancelInvoke()` on it (this drops
  a waiting rainbow-off and flash-off too, so do those by hand); to give it back, start
  `RainChance` (150, 60) and `RandomClouds` (30, 30) with `InvokeRepeating`.
- The easing reads the material's present values back each frame while the
  clouds grow, so writing the material by hand carries over to the game.
  `Update` also writes `SkyColorMultiplier` 0.01 each frame.
- Showing a recorded state: `AllOff()` / `TurnOn(type)` (public; type 1 light,
  2 medium, 3 heavy) + the values `Game/WeatherKeeper` already keeps. `TurnOn`
  makes no thunder. It picks rain or snow by the **player's** place.
- Neither one writes `LastRainTime`, starts the rainbow or plays a sound by
  itself (a sound on the rain objects would be data). Those come from `TryRain`
  (rain's end: all three) and `DoRain` (rain's start: `LastRainTime`, thunder).
- **`TurnOn` sets `State` to 3, `AllOff` leaves `State` alone.** `Raining` is a
  property worked out from it (`State == 3`), so after a bare `AllOff()` it still
  says true. Follow it with `Raining = false` (public setter: state 0; true sets
  3), or write the kept private `State` back. `TurnOn` does not switch another
  strength off first: call `AllOff()` before it.
- **Who reads `Raining`:** the player's cold (rain in the dark) and sun warmth,
  the washing above, `Fire`, `Fire2`, `FireStand`, `BurnableCloth`,
  `BurnableItem`, rain collectors, puddles, foliage wetness, some sounds.
  `CloudOvercastCurrentValue` dims the sun (down to x 0.625).

## Q5. Lightning, rainbow, snow

- **Lightning and thunder come once, as rain starts.** Private `Lightning()`
  (from `DoRain`): `ThunderEventPath` one-shot, `Clock.LightningFlashGroup` on
  for 0.5 s; its lights flicker by `LightningFlicker`. No flash in snow, caves
  or menus. No later thunder was found in this class.
- To show it: switch `LightningFlashGroup` on for 0.5 s and play the event.
  The flash alone: public `Scene.Clock.LightningFlashGroup.SetActive(true)`, and
  false 0.5 s later by the replay's own clock; do not call `Lightning()`, it
  plays the thunder in the same go. `LightningFlicker` runs on scaled time, so
  at time scale 0 the light is steady.
- **Rainbow:** `Clock.RainbowA`, on when rain ends and it isn't dark. Fades in
  at 0.1 a second up to `Sun.intensity`, out from 60 s on
  (`TurnRainBowOff`); colour `RainbowIntensity`, material `_TintColor`; off at
  once in the dark. All in `Clock.Update`.
- **Snow is by place:** `PlayerStats.IsInNorthColdArea()`: height over 160 and
  z below -300, not in a cave. There `SnowConstant` always falls, and rain
  becomes snow (`SnowLight` / `Medium` / `Heavy`).

## Other things that move in a held replay

- The sea (`Ceto`): waves and foam from `Ocean.Instance.OceanTime.Now`, which
  returns `Time.time`. The property `OceanTime` (type `IOceanTime`) can be set,
  but needs an object of the game's own interface.
- Ground ripples: `TerrainUpdate`, private `ripplesUpdate` -> `_RipplesMove`.
- Rain, snow and dust particles.

## Birds' own time

- `lb_BirdController.AllPause()` sends every bird `PauseBird`: Animator speed
  0, sounds stopped, its flight loop skips moving; no new bird comes.
  `AllUnPause()` undoes it. Nothing in the game calls either.
- **Never pause twice:** the bird then stores speed 0 as its normal speed and
  stays frozen after the un-pause. Use `AllPause` / `AllUnPause`, not the
  toggle `Pause()`.
- A bird caught while landing snaps to its final heading.
- **Birds removed while paused stay frozen.** The controller goes on removing
  birds far from the player (one checked a second, all in a cave), and the
  un-pause reaches only birds that are switched on. After un-pausing, go
  through `myBirds` and on each switched-off one with private `paused` true
  set it false and its Animator's speed to private `originalAnimSpeed`.
