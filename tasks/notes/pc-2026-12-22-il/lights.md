# Lighter, flashlight, burning items (IL)

No wind anywhere: none of these scripts reads the wind.

## Lighter: `TheForest.Items.Special.LighterControler`

Instance: `LocalPlayer.Inventory.DefaultLight`.

| Question | Answer |
|---|---|
| In the hand | `IsReallyActive` (public property) |
| **Lit** | `_lighterFlame.activeSelf` (public `GameObject`). There is no lit flag |
| Striking | in the hand and the flame off. Animator bool `lighterIgnite` goes true on a strike and **false when it lights** |
| Busy (lighting something, put away) | `LighterControler.IsBusy` (public static) |

- **Strikes:** `ToggleSpecial(true)` starts `SparkLighter` every 0.5 s, first
  after 0.5 s, flame off. Each strike plays the spark sound, then has a
  **1 in 2** chance to light; the 10th failed one lights anyway
  (`_maxSparksBeforeLight`, default 10).
- **Goes out by itself** a random whole 10 to 34 s after lighting. The strike
  timer keeps running, so it strikes again within 0.5 s.
- **A hit on the player** puts it out 1 time in 4 (`PlayerStats.Hit` sends
  `TurnLighterOff`); it strikes again the same way.
- **Put away** (`StashLighterRoutine`): flame off at once, item leaves the
  slot 0.5 s later.
- **Rain and water:** no rule for them in this class.
- Strikes are random, so a replay must record the flame's on / off, not work
  it out.

**Brightness:** `TheForest.Player.LightFlicker`, on a `Light`:
`intensity = Lerp(_minIntensity, _maxIntensity, PerlinNoise(random,
Time.time * _flickerSpeed))`, defaults 0.2, 0.3 and 8; `random` is new on
each enable. That it is the script on the lighter's light is **likely, not
proved** (a prefab matter). `FlickerLight` is the same idea with defaults
0.45 to 1.25. Either gives a copy a flicker of the right kind with nothing
recorded.

**Sounds:** `PlayerSfx.LighterSparkEvent` on each strike; `WhooshEvent` when
put away. Both at `PlayerSfx.SfxPlayer`. No sound call for lighting or
going out.

## Flashlight: `FlashLightControler` + `TheForest.Items.World.BatteryBasedLight`

| Question | Answer |
|---|---|
| **Lit** | `BatteryBasedLight._mainLight.enabled` (public `Light`); `_fillLight` (may be null) follows it |
| Brightness | `_mainLight.intensity`; the fill is half of it (a third below 0.3), at most 0.5 |
| Colour | `_torchBaseColor`, or `_torchBloodyColor` after `GotBloody` until `GotClean` |
| Battery | `LocalPlayer.Stats.BatteryCharge` (public float, 0 to 100) |

- Turns on `_delayBeforeLight` (default 0.5 s) after the object is enabled;
  off at once on disable.
- Uses `_batterieCostPerSecond` (default 0.2) charge a second.

| Charge | Light (defaults) |
|---|---|
| over 50 | steady 0.45 |
| 20 to 50 | not touched: keeps its last value |
| 10 to 20 | a new random value **each frame**, 0.3 to 0.4 |
| 5 to 10 | the same, 0.2 to 0.35 |
| 0 to 5 | not touched: frozen at the last random value |
| below 3 | also the shake: animator bool `noBattery` for 1.5 s, every 30 to 59 s |
| 0 | random 0.3 to 0.5 fading to 0 over 2 s, then put away |

With an empty battery, taking it out again sets the charge to 0.5
(`_batteryUpsurgeValue`), about 2.5 s of light. Its delay
(`_nextBatteryUpsurge`) is never set, so it works every time.

**Sounds:** `PlayerSfx.TorchLightOnEvent` / `TorchLightOffEvent` through
`PlayTorchOn` / `PlayTorchOff`, sent by name from the item's `_equipedSFX` /
`_stashSFX` (which item has which is data).

## Burning weapon (cloth): `TheForest.Items.World.BurnableCloth`

- **Lit:** `State` (public property) is `Burning` (5). Also
  `LocalPlayer.Inventory.IsWeaponBurning`.
- States: 0 Disabled, 1 PutOutIdle, 2 Idle, 3 PutOutLighting, 4 Lighting,
  5 Burning, 6 Burnt, 7 Dissolving, 8 Dissolved.
- **Objects:** `_weaponFire` (private) is instantiated from
  `_weaponFirePrefab` under `_weaponFireSpawn` (or the cloth). Its children
  hold the `ParticleScaler` and the `Light`; the emitter is on its root.
  `_customFireEffect` is an extra object switched on. **The flame particles
  leave the hand:** `weaponFireParticleController.Start` unparents itself and
  follows the weapon each `LateUpdate`, so a copy of the hand's tree misses
  them.
- **Timing:** hold Lighter 0.5 s, burns 1.5 s later (`_lightingDuration`).
  Fuel 60 s (`_burnDuration`), three times that with the extra cloth
  (`ActiveBonus` 22).
- **Fuel used a second:** 1; 20 while swinging; in rain 5, and 25 while
  swinging.
- **Brightness does not fade with the fuel:** the easing is called with a
  range of 0, so it always returns 1. Scale = `_fireParticleSize` (1.2),
  x 0.75 while swinging, x 1.2 with the extra cloth. Light intensity =
  scale x 3/7 x `_firelightIntensityRatio`, and x 0.8 more while swinging.
  No flicker in this script. In the last 1.5 s the particles are told to stop.
- **Put away while burning:** goes to PutOutIdle, keeps its fuel, and plays
  `event:/player/actions/molotov_quench`. Rain and `GotClean` don't put it
  out directly.
- **Sounds:** `event:/fire/fire_built_start` when it lights, at the flame;
  the emitter's loop with volume = scale; swings use `fireStickSwooshEvent`.

## Burning item: `TheForest.Items.World.BurnableItem`

Same idea, `_state` is private: 0 Idle, 1 Lighting, **2 Burning**, 3 Burnt,
4 Dissolving, 5 Dissolved. Light intensity = scale x 6/7 (no extra swing
factor). Needs the lighter already in the hand. When thrown while burning,
`_weaponFire` moves to the thrown object, which is destroyed when the fuel
would have run out. When it burns out, the item leaves the hand.
Which item (torch, stick) has which of the two scripts is data.

## Lit throwables and flares

- `LightableItemController` (it names the molotov's id; others are data):
  **lit** = `fire.activeSelf` (public `GameObject`). `isLit` (public) turns
  true earlier, when lighting starts, about 2.35 s before `fire`. Loop
  `event:/combat/molotov_held` (default of `fmodEvent`) on `fire`, handed to
  the thrown object by `TransplantEventInstance`.
- `flareHeldAnimSetup`: **lit** = `_flareLight.activeSelf`; the flare turns on
  63% into the strike animation. `flareIsLit` turns true at the button.
- `LightableFlareController`: the same shape as the molotov's; `GotClean`
  puts it out.
