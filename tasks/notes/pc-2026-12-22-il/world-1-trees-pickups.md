# T-1210 block 1 (IL): trees, bushes, pickups

From the readable listing of `Assembly-CSharp.dll`; order not re-checked with
`tools/ILScan`, nothing proved live. **Done** (IL); what is left is prefab
data, see *Left for live*.

## Q1. The chopped model: `TreeHealth.DoSpawnCutTree`

- Prefab: public `GameObject Trunk` on the **standing** view. (On the chopped
  model the same field is something else: the upper part, whose Renderer is
  the leaves.)
- It instantiates `Trunk` at the view's place and rotation, copies the view's
  `localScale` unless public `dontScaleTrunk`, adds `TreeLeavesRenderer`,
  calls `SetLodBase(LodTree)` on it, destroys the standing view, and moves the
  wind sound over.
- **It needs `LodTree`:** `SetLodBase` uses it without a null check. For a
  picture, instantiate `Trunk` ourselves instead of calling the method, and
  strip the copy's scripts (its `TreeHealth` adds itself to
  `SceneTracker.closeTrees`).
- It publishes no event, counts nothing and plays no sound.
- `SpawnedCutTree` (public bool) tells the two apart: true = chopped model.

## Q2. The fall: `DoFallTree`, `DoFallTreeExplosion`

- `TrunkUpperSpawn`: public `GameObject`, a **prefab**, instantiated at the
  tree's place, rotation and scale. The method adds no force.
- **What topples it: `nudgeTree`** (a script for the falling piece's
  Rigidbody; that it sits on this prefab is data). On enable: drag 25 for
  0.1 s, then one push of public `nudgeForce` at 15 m above its origin, along
  **the player's forward** (private `addPerpForce()`). From there it is
  physics: record the piece's place and rotation, it cannot be worked out.
  `Start` lifts the centre of mass by 1 m.
- `treeDealDamage` on the same kind of piece: 2 s after its start each touch
  with the terrain instantiates public `treeDust`, and it damages what it
  hits.
- **Trap:** `DoFallTree` writes the new object back into the field
  `TrunkUpperSpawn`. After the fall the field is the falling object, no longer
  the prefab (the view is destroyed, so take the prefab before).
- Then `DestroyTrunk()`: destroys the chopped model's `Trunk` (the upper part)
  at once, switches `PerchTargets` on, sends `OnTreeCutDown` to the tree's
  targets (tree houses, arrows stuck in it), hands the child with
  `ExplodeTreeStump` to the `LOD_Trees` object and destroys the rest 0.01 s
  later. **So only the stump child stays.** It waits for nothing.
- The blast version also destroys the chunks' parents first. A blast on a tree
  that still stands makes the chopped model and fells it in the same call
  (`CutDownExplosion`).
- Both invoke the static `TreeHealth.OnTreeCutDown(position)` (animals and the
  tree grid listen) and publish `TfEvent.CutTree` (the stats count it), so
  never call them for a picture.
- `trunkShareRotation` makes two joints repeat a source joint's rotation later;
  probably on the falling piece (**live**).
- Stump: `ExplodeTreeStump`, 250 hp. Broken: `_blownUpStump` instantiated,
  the `LOD_Trees` and the stump destroyed.

## Q3. Logs

- Logs come from `SpawnItemFromPool` markers: on `Awake` each spawns `_prefab`
  from pool `_pool` (default `PickUps`) through `Prefabs.SpawnFromPool`, at
  least 0.5 m over the terrain if it lay below it, then destroys itself.
  **By the pool, not `Instantiate`.**
- With `_setSpawnedFromTree` the log gets `enableSpawnedfromTree`
  (`logChecker`: strong drag for 0.4 s).
- How many = how many markers the prefab holds (data).
- **What swaps the fallen trunk: `TurnOffLeaves`** (`Assembly-UnityScript.dll`,
  so look the type up there, not in `Assembly-CSharp`):
  - From 1 s after `Awake`, `Update` waits until public Transform `PosChecker`
    is lower than the terrain + `logSwitchHeightOffset` (default 5 m), then
    calls public `TurnOff()` after `logSwitchDelay` (default 0.2 s). It is
    called 13 s after `Awake` in any case.
  - `TurnOff()`: public `Particles` (the leaf burst) switched on and let go;
    the children of public `Lower` and `Upper` let go; `destroyMe` and
    **`transform.parent.gameObject`** (the fallen tree) destroyed; then an
    enemy sound marker is made from `Resources`.
  - So the children of `Lower` / `Upper` are the log markers above, or hold
    them (**live**: which of them are active before, since a marker spawns in
    `Awake`).
  - **Trap:** the 13 s call is not cancelled by the early one, but the object
    is gone by then. A patch on `TurnOff()` sees one call per tree in practice.

## Q4. `TreeCutChunk.Hit(float)`

- Besides `Fake1..4` it shows one pooled particle, private `HitStick()`:
  `Prefabs.Instance.SpawnHitPS(0, place, rotation)`. No sound in this class.
- At most one hit per 0.5 s counts. `damage` (public) picks the picture:
  1 -> `Fake2`, 2 -> `Fake3`, 3 -> `Fake4`; at 4 the chunk's parent is
  destroyed and the tree gets `Hit` (`Health` 5 - 1 per chunk). Maple counts
  double.
- Separately `weaponInfo` spawns wood chips: `Prefabs.SpawnWoodChopPS`.

## Q5. Bushes

- `BushDamage.Hit`: `Burst` instantiated at `MyBurstPos` on **every** hit; for
  `snowType` also `snowBurst` from pool `Particles`. At 0 health
  `CutDown()` -> `CutDownReal()`: `MyCut` instantiated (scaled), view despawned
  from pool `Bushes` or destroyed.
- `CutBush2` (also saplings): the same with `Burst` (may be empty), `MyCut`,
  pool `Bushes`, or `Trees` for a sapling.
- **Explosion:** both call their own `CutDown` later (1 s and 0.35 s), so the
  cut still goes through it.
- **A building placed on a bush:** `touchBendingCollisionGS` and
  `touchBendingCollisionGSMultiple` call `CutDownReal()` / `CutDown()`
  directly. The same classes have public `DespawnBush()` (gone with no
  `MyCut`), called from there too, in a branch that looks unused.
- Check that `NatureKeeper`'s four patches include `DespawnBush` or accept
  missing it (its patch list was not compared).

## Q6. `PickUp.ClearOut(bool)`: **not every taking passes it**

- `Collect()` calls `TryPool()` **first** and skips `ClearOut` when that
  returns true: `_poolManagerDespawnCreature` set and the object spawned from
  `_poolManagerPool` (default `creatures`). Such a pickup is despawned with no
  `ClearOut`. **Watch both.** `_infinite` ones also skip it and stay.
- `ClearOut(true)` with a successful private `DoFakeDrop()` (inventory full):
  the object is **not** destroyed, it is dropped again.
- `ClearOut` ends in one of: destroy `_destroyTarget`, `TryPool`, or (with
  `_disableInsteadOfDestroy`) `Used = true` and switched off.
- Pass it by inheritance: `EdiblePickUp` (also when eaten where it lies),
  `DecayingPickUp`, `StoryPickUp`, `DrawingPickUp` (also clears itself when
  already owned, with no taking).
- **Do not pass it** (own script, own ending):

  | Type | Ending |
  |---|---|
  | `ClothingPickup` | private `DoDestroy()`: off or destroyed |
  | `Mushroom` | destroys its parent in `Update` |
  | `EatCooked`, `EatStew` | destroy their parent |
  | `activateHangGlider` | private `SendPickupGlider()`, `destroyTarget` destroyed |
  | `activateTimmyPickup`, `activateGirlPickup` | object switched off |
  | `LogHolder` | `Logs - 1`, `LogRender[n]` switched off, `Inventory.Logs.Lift()` |
  | `TreesapSource` | stays, its fill picture changes |

- **A log on the ground** is a `PickUp`: `PlayerInventory` sends the log's item
  id to `LogControler.Lift()`, so taking one passes `Collect` like any item.
  Put down: `LogControler.PutDown(...)` **instantiates** `_logPrefab` (not from
  the pool). In the hands: `_logsHeld[0..1]` switched on.
- **A skinned animal** has two ways: a `PickUp` with `_useSkinAnimalRoutine`
  (passes `Collect`), or `SkinAnimal` (does not, see Q7).
- **A passenger** is no item: `PassengerView` on the body, a trigger. The found
  one only gets its collider switched off; nothing vanishes. The manifest in
  the hand shows `_foundGOs[n]` (`PassengerManifest.FoundPassenger(int)`).
- **Racks and holders** never use `PickUp`. What is on them:

  | Type | What it holds (member) | What shows it |
  |---|---|---|
  | `WeaponRackSlot` | private int `_storedItemId` (-1 = empty), property `StoredItemId` | private `_storedItemGO`, a stripped copy of the held or inventory item |
  | `ItemHolder` | public int `Items` | `ItemsRender[0..Items-1]` on |
  | `ItemCupboard` | private int `Items` | the same |
  | `LogHolder` | private int `Logs` | `LogRender[]` |
  | `MultiHolder` (log sled and holder) | `_content` (kind), `_contentAmount`; the properties `_contentTypeActual`, `_contentActual` read either these or the network's | `LogRender[]`, `RockRender[]`, `StickRender[]`; bodies: private `_bodies[]`, real bodies parented to it |
  | `MultiItemHolder` | private int[] `_itemsAmount`, one per kind | `_acceptedItems[n]`'s renderers |
  | `MultiItemRack` | private int[] `_storedItemIds`, one per slot (0 = empty) | the slot's `_items[n]._renderers`, or a copy under `_slotTr` when it has none |
  | `rockThrowerItemHolder` | public int `Items`, `ammoLoaded` | `ItemsRender[]`; in the basket: `rockThrowerAnimEvents.rockAmmo[]` |
  | `MultiThrowerItemHolder` | private int[] `_items`, `_ammoLoaded` | copies under `_renderSlots[]` |
  | `ItemStash` | an `ItemStorage` | opens the inventory screen, shows nothing outside |

  All but `WeaponRackSlot`, `MultiItemRack` and `MultiThrowerItemHolder` are a
  plain count with a list of objects switched on, taken in order from the
  start. The three hold item ids and make copies: for a picture record the ids.
  `WeaponRackSlot` adds a random jitter to each copy, so also record the
  copy's place if it must match. All members marked private are serialized.

## Q7. Other things that vanish or change when used

| Type | When used |
|---|---|
| `Berry` (UnityScript) | its Renderer and Collider off, private `BerryTaken`; kept by `LOD_Stats` when the bush's view changes. Own `Update`, no method to patch |
| `SkinAnimal` | after about 1.25 s `SetSkinned()`: `MyBody.material = SkinnedMat`, `FleshTrigger` on; after about 1.75 s more the item is given, `disableAfterPickupRenderer` off, `enableAfterPickupRenderer` on, and the trigger object destroyed. The body stays |
| `mutantPickUp` (a body) | `playerAnimatorControl.setMutantPickUp(parentGo)`: `heldBodyGo` (in the hands) switched on, and the body itself is moved to (-98, -98, -98), not switched off; `placedBodyGo` keeps it |
| `GardenDirtPile` | spawned from pool `misc` by `Garden.SpawnDirtPile(int,int)`, random scale 0.7 to 1. Grows by `Clock.ElapsedGameTime - _plantedTime`, checked every 30 s (mushrooms 60 s). Its plants are `PickUp`s in `_pickups[]`; a taken one is marked `Used` and its `_destroyTarget` switched off; private bool[] `_usedPickups` |
| Suitcase cloth | `ClothingPickup` or `PickUp` under it; `CoopSuitcase.ClothPickup`; state in the greeble data, block 2 Q5 |
| `Mud` | parent despawned from pool `Greebles`, else destroyed. In `Update`, no method |
| `WaterSource` | public `AddWater(float)` / `RemoveWater(float)`, property `AmountReal`, then the message `UpdateWater` to its own object (`RainCollector` side) |
| `ItemSource` | `_amount` of `_maxAmount`; `_fillRenderers[]` on up to that share |
| `DryingRack` | a `Cook` instantiated and parented to the rack; from then on a normal piece of food |
| `Cook` (food on fire) | its material changes (`Cooked`, `Burnt`), `CurrentStatus`; when dissolved `DissolvedPrefab` |

- `LOD_Plant` is only the distance switch (pool `Bushes`), no use of its own.
- `NatureKeeper` does patch `DespawnBush` on both bush types (checked in
  `src/Game/NatureKeeper.cs`), so Q5's last point is settled.

## Left for live

- The falling prefab's object tree: `nudgeTree`, `treeDealDamage`,
  `TurnOffLeaves`, the markers under `Lower` / `Upper` and their number.
- `nudgeForce`, `logSwitchHeightOffset`, `logSwitchDelay` as set in the prefab.
