# T-1210 block 4 (IL): fires, traps, buildings (T-1213)

From the readable listing of `Assembly-CSharp.dll`; nothing proved live.
**Part done:** Q1 but for one method, the frame of Q2 and Q3, part of Q5. See
*Still open*.

## Q1. `Fire2`, the built fire

- State: private `_lit`, `_fuel`, `_putOutChance` (saved), properties `Lit`,
  `Fuel`. Public `CurrentLit`, `CurrentFuel` copy them but **only while the
  component is enabled** (lit, or the player near), so read the properties.
- Lighting: private `On()`: `SetFlames(true)`, `ModelLit` on with
  `MaterialAlight`, `ModelUnlit` off, `FireDamage` on 2 s later. It is reached
  through public `Action_LightFire()`, which plays a sound.
- Going out: private `Off()`: `SetFlames(false)`, `FireDamage` off, `ModelLit`
  stays with `MaterialBurnt`.
- So three looks: new (`ModelUnlit`), alight (`ModelLit` + `MaterialAlight` +
  flames), burnt (`ModelLit` + `MaterialBurnt`).
- Size while lit, every `Update`: share = `Fuel` / (half of `FuelMax`, default
  120), at most 1. Light intensity = its first intensity x share, through
  `LightFadeIn.TargetIntensity` where there is one. Flames: `ParticleScaler`
  on `FlamesScale`, `particleScale` = share, at least 0.01, at most its first
  scale. Leaves or cash thrown in add a flare on both for 2 s
  (`AddFuel_Complete()`), which plays a sound.
- For a picture: component off, set the three objects, the material, the light
  and `particleScale`; `FireDamage` and `FearTrigger` stay off, they act on
  the world.
- Fuel runs down by `DrainRate`, or `DrainRateRaining` in rain, per second. At
  0 it goes out; after `_putOutChance` (2) times it is destroyed.
- Food on it: `Cook` objects made as children of the fire's parent, at a random
  place within 0.2 m and a random turn, so record their pose.
- `FireStand` replaces itself by another blueprint's prefab at once, on
  building and on loading: a leftover. `Fire` is the older camp fire with its
  own private `Lit` and `Fuel`; whether a prefab still has it is data.

## Q2. Other things that burn

| Type | What | Says lit | Shows |
|---|---|---|---|
| `FireDamage` (base; `FireDamageTree` and others) | anything the fire spreads to | property `isBurning`, `usedFuelSeconds` of `FuelSeconds` | flames from pool "Particles", one per `FirePoints[]` entry with `isBurning`; at the end `MyBurnt` made in its place and `DestroyTarget` or itself destroyed when `DestroyWhenComplete` |
| `BurnDummy` | a dead body set on fire | public `_isBurning` | `_fire` on, then bones and a skull as pickups, the body destroyed |
| `BurnableCloth`, `BurnableItem` | burning weapon, thrown item | `_state` | see `lights.md` |

## Q3. Traps: one type for all

- `trapTrigger` runs the noose, deadfall, spike, swinging rock, rabbit and
  fish trap; which one: its public bools `largeNoose`, `largeDeadfall`,
  `largeSpike`, `largeSwingingRock`, `rabbitTrap`, `fishTrap`.
- **Sprung:** public bool `sprung`.
- Springing: private `TriggerRabbitTrap(bool)` for rabbit and fish, public
  `TriggerLargeTrap(Collider)` for the rest; the `bool` versions with true
  are for a load or the network, without the movement.
- What moves, by a legacy `Animation` on public `anim`: deadfall clip
  `trapFall` (speed 1.5), spike `trapSpring` (4.8; `trapSet` backwards when
  set up), rabbit and fish `trapFall`. A legacy clip can be posed by its
  `normalizedTime`. The noose has an `Animator`, off until it springs. The
  swinging rock: `swingingRock`, not read yet.
- A caught animal or enemy: `trappedGo`, `trappedMutants`. They are taken
  away and **made anew by distance to the live player**
  (`OptimizeForTrappedAnimals` / `...Enemies`), so in a replay a caught one
  may be missing where the camera is.

## Q5. What is in or on a building (part)

| Building | Member | Shown |
|---|---|---|
| `ItemHolder` (sticks, rocks, bones ...) | public `Items` | `ItemsRender[]`, the first `Items` on |
| `LogHolder` | private `Logs` | `LogRender[]`, the same |
| `MultiItemHolder` | private `_itemsAmount[]`, one per kind | `_acceptedItems[k]._renderers[]`, the first n on |
| `MultiItemRack` (kinds in `RackTypes`: consumable, armour, skin, weapon, explosive) | private `_storedItemIds[]`, 0 empty | the slot's own `_items[]._renderers`, or a copy made under `_slotTr` when it has none |
| `WeaponRackSlot` | property `StoredItemId`, -1 empty | a copy of the held item's model under the slot |
| Drying rack `DryingRack` | nothing: the food are `Cook` objects of their own | those objects |
| Water collector `RainCollector` | `_source` (`WaterSource._amount`) | `_waterGO` on, its scale between `_waterZeroTr` and `_waterFullTr` |
| Garden `Garden` | children of `GrowSpots[]`: `GardenDirtPile`, `_plantedTime`, `_usedPickups` | `_plantRenderer`'s scale by age, `_pickups[]` on when grown |
| Rock thrower | `ammoCount`, `_items[]` | see `world-5-rides.md` |

## Still open (IL)

- Q1: `Fire2.SetFlames` (which of `FlamesAll`, `FireLight`, `FearTrigger`).
- Q2: standing torches and skull lights, candles, the plane's fires, the
  effigies' member (`enableEffigy`, `BurnEffigy`), arrows in a fire
  (`CoopWeaponArrowFire`), a wall on fire (does it have a `FireDamage`?).
- Q3: the body of `trapTrigger.TriggerLargeTrap(Collider)` and `SprungTrap`,
  `swingingRock` / `swingingRockSetup`, `releaseNooseTrap`, `enableTrapReset`
  and `ResetTraps`; tripwire traps, bird house, leaf pile, wall spikes.
- Q4: all of it. Start at `Craft_Structure` (`AddIngredient`), then
  `BuildingHealth`, `BuildingHealthChunk`, `FoundationHealth`,
  `CollapseStructure`, `BuildingRepair`.
- Q5: `ItemStash`, `ItemCupboard`, `TreesapSource`.
