# T-1210 block 4 (IL): fires, traps, buildings (T-1213)

From the readable listing of `Assembly-CSharp.dll`; nothing proved live.
**Done (IL).** What a prefab holds, not the code, is under *Left for the
bridge*.

## Q1. `Fire2`, the built fire

- State: private `_lit`, `_fuel`, `_putOutChance` (saved), properties `Lit`,
  `Fuel`. Public `CurrentLit`, `CurrentFuel` copy them but **only while the
  component is enabled** (lit, or the player near), so read the properties.
- Lighting: private `On()`: `SetFlames(true)`, `ModelLit` on with
  `MaterialAlight`, `ModelUnlit` off, `FireDamage` on 2 s later. It is reached
  through public `Action_LightFire()`, which plays a sound.
- Going out: private `Off()`: `SetFlames(false)`, `FireDamage` off, `ModelLit`
  stays with `MaterialBurnt`.
- `SetFlames(bool)` switches two objects only: `FlamesAll` and `FearTrigger`.
  `FireLight` (a GameObject) is only where `Fire2` finds its `Light`; it is
  not switched here, so the light goes with `FlamesAll` or its `LightFadeIn`.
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
| `enableEffigy` | a built effigy | public bool `lightBool` | every object of public `fires[]` on; `BirdMarkers` off, `effigyRange` on (a trigger, leave it) |
| `CoopWeaponArrowFire` | the lit arrow on the bow | public bool `targetStats.arrowFire`, set by `BowController` | `arrowFireGo` on |

- **Effigy.** Lit through private `receiveLightFire()`, then
  `lightEffigyReal()` (which plays a sound). It burns for `duration` seconds
  (`EffigyArchitect` sets it, parts add to it, at most about 1200). 3 s before
  the end `ShutdownFire()` stops the particles; at the end `dieReal()` makes
  bone, skull and rock pickups at the children of `Renderers` named `Arm*` /
  `Leg*`, `Head*`, `Rock*`, and destroys the effigy. A loaded lit one goes on
  with the time it had left. `BurnEffigy` (UnityScript) is an old test script.
- **A building on fire.** `FireDamage` has a public bool `Structure`: the flames
  and `FirePoints` work as for a bush, but the building's own material is not
  swapped or darkened (`BurnMaterial`, `_BurnAmount` are skipped;
  `AdditionalBurnMaterials` are not). `BuildingHealth` never reads
  `FireDamage` and nothing in `FireDamage` sends `LocalizedHit`, so fire takes
  no building health. A building burns only if its prefab has the component,
  which is data.
- **Skull lights, candles, the plane's fires, standing torches:** no lit state
  in code. `skullLampSetup` only hangs the lamp on another parent at `Start`;
  no class or `BuildingTypes` name has candle, plane fire or standing torch.
  They are always on, or a `Fire2` in a prefab. `torchLightSetup` is not a
  torch but the invisible spot a flashlight beam leaves for enemies to see.

## Q3. Traps: one type for all

- `trapTrigger` runs the noose, deadfall, spike, swinging rock, rabbit and
  fish trap; which one: its public bools `largeNoose`, `largeDeadfall`,
  `largeSpike`, `largeSwingingRock`, `rabbitTrap`, `fishTrap`.
- **Sprung:** public bool `sprung`.
- Springing: private `TriggerRabbitTrap(bool)` for rabbit and fish, public
  `TriggerLargeTrap(Collider)` for the rest; the `bool` versions with true
  are for a load or the network, without the movement.
- The bool is set through the private property `SprungTag`, which also puts the
  tag `trapSprung` on the building's root (the `PrefabIdentifier`'s object).
  **That tag is what the save keeps**, and it is readable without reflection.
- What moves on springing, and the end pose:

| Trap | Moves | Sprung for good |
|---|---|---|
| Deadfall | legacy `Animation` on public `anim`, clip `trapFall`, speed 1.5 | clip at `normalizedTime` 1 |
| Spike | the same, clip `trapSpring`, speed 4.8 (`trapSet` backwards when set up) | clip at 1 |
| Rabbit, fish | the same, clip `trapFall` | clip at 1 |
| Noose | private `animator` (an `Animator` on `anim`, or in the parent), off until sprung; int `direction` 0 or 1 by the side the victim came from, bool `trapSpringBool` true | state `sprungLoop` |
| Swinging rock | **physics**: public `swingingRock` has a `swingingRockSetup`; its private `enableSwingingRock(bool)` lets its Rigidbody and those below it go. No clip | the rock hangs where it came to rest |

- Objects swapped: deadfall and spike put `spikeTrapBlockerGo` on; the swinging
  rock puts `cutRope` off, `looseRope` off, `straightRope` on; the noose puts
  `nooseRope1` off, `nooseRope2` on, and hangs `nooseParent` on the victim's
  left foot (`mutantSetup.leftFoot`), or under the trap for a creepy or the
  player. `hitbox` goes on too: it hurts, keep it off in a picture.
- So a replay needs: sprung or not, the time it sprang, the noose's
  `direction`. **The swinging rock has to be recorded as poses** (the rock and
  the Rigidbodies below it) until it rests.
- Never call the game's trigger methods on a copy: they hit, kill, play a sound
  and count for the trap's reset.
- A noose cut down: `cutRopeTrigger` (hit by something tagged `Weapon`) calls
  public `releaseNooseTrap()`: `cutRope` and `nooseRope2` off, `nooseParent`
  back under the trap, the victim falls.
- **Reset** (`ResetTraps`, hold Take): public `RestoreSafe()` makes its `Built`
  prefab in the trap's place and destroys the old trap. A `quickBuild` on that
  prefab then makes the real one, without a `Craft_Structure`: a reset trap is
  a **new object**, and `BuiltStructure` is not published.
- Tripwire bomb: `TripWireTrigger`, private `tripped`; `OnTripped()` lets go
  and enables public `BombScript` (a `Bomb`, see `a-bombs.md`) and destroys the
  wire at once. The Molotov one, `TripWireMolotov`, only puts `MolotovReal` on
  and `MolotovFake` off, no bool.
- Leaf pile, defensive spikes and bird house: no class of their own does
  anything (`birdHousePerchTargetSetup` is empty). Nothing to record beyond
  the building.
- A caught animal or enemy: `trappedGo`, `trappedMutants`. They are taken
  away and **made anew by distance to the live player**
  (`OptimizeForTrappedAnimals` / `...Enemies`), so in a replay a caught one
  may be missing where the camera is.

## Q4. Blueprints, damage, collapse

**A piece added to a blueprint.** `AddIngredient(int)` on `Craft_Structure`
(private) takes the item and calls public
`AddIngrendient_Actual(int ingredientNum, bool local, BoltConnection from)`
(the game's spelling), which adds 1 and calls public
`UpdateNeededRenderers()`. **Hook `UpdateNeededRenderers`**: it runs after every
piece added.

- Counts: private `_presentIngredients[k]._amount` of public
  `_requiredIngredients[k]._amount`, one entry per kind of item.
- Shown: `_requiredIngredients[k].SetBuilt(int amount)`. It goes through
  `_subIngredients[]._renderers[]` (GameObjects) in order and switches on the
  first round(`amount` / needed x all renderers of that kind), each with the
  finished `_material` and layer 21. The rest stay ghost or off. So one log
  added can show several pieces, and the picture follows from the counts alone.
- It never switches a piece back off: to go back in time, set the ghost
  material and the first state again, or keep a copy per state.
- The last piece runs `Build()` in the same call (see game-notes *A blueprint
  placed / a structure finished*). A cancelled one, `CancelBlueprintSafe()`,
  makes pickups of what was put in (at most 10 a kind) and destroys the ghost.
- `SwapToNextGhost()` (another look of the same blueprint) makes a new ghost,
  moves the counts over and destroys the old one.

**Health.** Three types, all saved, nothing drawn from them directly:

| Type | On | Health |
|---|---|---|
| `BuildingHealth` | most buildings | property `Hp` of public `_maxHP` (default 100) |
| `BuildingHealthChunk` | a part of one, listed in its `_chunks[]` | private `_hp` of public `_maxHP`; each hit also goes to the `BuildingHealth` |
| `FoundationHealth` | log foundations | private `_chunks[c]._tiers[t]._hp`, 3 tiers a chunk, default 300 + 2 a log |

- Hits come in as public `LocalizedHit(LocalizedHitData)` (`_damage`,
  `_position`, `_distortRatio`), at most one per 0.5 s for a building or a
  chunk; weapons, enemies, a falling tree and `BuildingExplosion` (blasts) send
  it. The option "no destruction" (`PlayerPreferences.NoDestruction`) stops all.
- **Hook** public `LocalizedHitReal(LocalizedHitData)` on `BuildingHealth` and
  `BuildingHealthChunk`, and public `LocalizedTierHit(...)` on
  `FoundationHealth`; blast damage passes them too.

**What a hit shows: pieces turned at random.** Private `DistortReal` adds a
random turn to the `localRotation` of each drawn piece near the hit:

| Type | Reach | Turn, each axis |
|---|---|---|
| `BuildingHealth` | 12 m from the piece's middle, less with distance | 0 or minus s degrees; s = 1 up to 2 to 10 by damage and `_maxHP` |
| `BuildingHealthChunk` | 4 m | 0 or minus 1 degree |
| `FoundationHealth` | 12 m, also the floor on it | -0.6 to 0.6 x s, s from 1 to 10 |

- The turns add up and are not worked out from anything saved, so **record the
  pieces' `localRotation` after a hit**; the damage number is not enough.
- A load does not turn them again: `OnDeserialized` only brings the health and
  the repair marker back. So a damaged building should stand straight after a
  load. Theory, see *Left for the bridge*.
- Repair: `Repair()` then `RespawnBuilding()`. In mode `RenderersOnly` it throws
  the drawn children away and takes those of a new prefab, in `FullReplace` the
  whole building is a new object. A foundation: `RespawnFoundation(bool)`.
  Walls and the like lay their logs again (`CreateStructure(true)`), with new
  random turns.

**Collapse: the building's own pieces, no broken prefab.**

- `BuildingHealth.Collapse(Vector3 origin)`, once at 0 health; private
  `_collapsing` guards it. It destroys the far views, sends buildings standing
  on it into their own `Collapse`, then 0.05 s later lets each drawn piece go:
  no parent, layer `_detachedLayer`, a box collider if it has none, a Rigidbody
  (mass 10) pushed away from `origin` and up by 2.5 x
  `_destructionForceMultiplier`. Each is destroyed after 5 s (weapon rack 1.5
  s). `_dustPrefab` once; the emptied building is destroyed 1 s later.
- `BuildingHealthChunk`: private `CollapseReal(Vector3)`, the same for its own
  pieces with a capsule collider and 2 s, while the building stands on.
- `FoundationHealth`: a broken tier lets its logs go for 1.75 s (private
  `TierDestroyed_Actual` or in `LocalizedTierHit`). When more than a quarter of
  the ring is broken in a row it falls as a whole: `Collapse(Vector3)` sinks the
  root for about 2 s (`_collapseFallDuration`) in three steps while the logs
  come loose tier by tier, up to 12 of them made log pickups, then everything
  standing on it collapses.
- `CollapseStructure` is a third, plain one for objects with no health (2.5 s).
- A tree house: when its tree is cut, `TreeStructure` hangs the house on the
  falling trunk, and calls `BuildingHealth.Collapse` about 3.8 s later.
- The fall is physics with no fixed outcome. For a replay: keep `origin` and the
  time, hide the building and throw stripped copies of its pieces the same way.
  It will not match piece by piece, and nothing is left after 5 s but the
  foundation's log pickups.

## Q5. What is in or on a building

| Building | Member | Shown |
|---|---|---|
| `ItemHolder` (sticks, rocks, bones ...) | public `Items` | `ItemsRender[]`, the first `Items` on |
| `LogHolder` | private `Logs` | `LogRender[]`, the same |
| `MultiItemHolder` | private `_itemsAmount[]`, one per kind | `_acceptedItems[k]._renderers[]`, the first n on |
| `MultiItemRack` (kinds in `RackTypes`: consumable, armour, skin, weapon, explosive) | private `_storedItemIds[]`, 0 empty | the slot's own `_items[]._renderers`, or a copy made under `_slotTr` when it has none |
| `WeaponRackSlot` | property `StoredItemId`, -1 empty | a copy of the held item's model under the slot |
| Drying rack `DryingRack` | nothing: the food are `Cook` objects of their own | those objects |
| Water collector `RainCollector` | `_source` (`WaterSource._amount`) | `_waterGO` on, its scale between `_waterZeroTr` and `_waterFullTr` |
| Tree sap collector `TreesapSource` | public `_amount` of `_maxAmount` (30) | `_fillRenderer` on above 0, its place and scale between `_fillRendererMin` and `_fillRendererMax` |
| `ItemCupboard` (medicine cabinet and the like) | private `Items` | `ItemsRender[]`, the first `Items` on |
| `ItemStash` (an `ItemStorage`) | list `UsedSlots` | nothing: the box looks the same full or empty |
| Garden `Garden` | children of `GrowSpots[]`: `GardenDirtPile`, `_plantedTime`, `_usedPickups` | `_plantRenderer`'s scale by age, `_pickups[]` on when grown |
| Rock thrower | `ammoCount`, `_items[]` | see `world-5-rides.md` |

## Left for the bridge

- Whether a damaged building's pieces stand straight after a load.
- Which buildings have a `FireDamage`, and whether any wall does.
- Where `Fire2.FireLight` hangs (under `FlamesAll` or not), and what the bonfire,
  fireplace and skull lights are made of.
- A loaded sprung fish trap: `SprungTrap()` has no branch for it, so its cage
  may show open.
