# T-1210 block 1 (IL): trees, bushes, pickups

From the readable listing of `Assembly-CSharp.dll`; order not re-checked with
`tools/ILScan`, nothing proved live. **Part done:** Q1, Q4, Q5 answered; Q2,
Q3, Q6, Q7 in part (see *Still open*).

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
  tree's place, rotation and scale. The method adds no force; what makes the
  piece topple sits in the prefab (**live**).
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
- **Not found:** what swaps the fallen trunk for the object with the markers.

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

## Still open (IL)

- Q3: what turns the fallen trunk into logs. Start: the types on the
  `TrunkUpperSpawn` prefab; may be a PlayMaker FSM.
- Q6: a log on the ground (`PickUp` or not), a passenger's item, and the racks
  and holders: `WeaponRackSlot`, `ItemHolder`, `ItemStash`, `ItemCupboard`,
  `MultiHolder`, `MultiItemHolder`, `MultiItemRack`, `rockThrowerItemHolder`.
- Q7: `SkinAnimal`, `mutantPickUp`, `GardenDirtPile` / `LOD_Plant`, berries,
  suitcase cloth (`CoopSuitcase`, `CustomActiveValueGreebleSuitcase`), `Mud`,
  `WaterSource`, `ItemSource`.
