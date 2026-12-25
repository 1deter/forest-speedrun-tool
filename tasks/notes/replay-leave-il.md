# Leaving a replay: how the game rebuilds armour, weapon pieces and clothes after a load

2026-12-25, read from the game's compiled code (`Assembly-CSharp.dll`) with `tools/ILScan` on the PC. The game was
not started: **nothing here is proved live** (rule 7). *Read* = seen in the code; *inferred* = my conclusion from it.
"Slot 4" = the `FullBody` equipment slot (the warm suit's).

## What holds for all three (read)

- `LevelSerializer.InvokeDeserialized` sends `OnDeserialized` to every active object. `PlayerStats` and
  `PlayerClothing` do their work in that same call. `PlayerInventory.OnDeserialized` waits **1.5 s of game time** and
  one more frame first (`WaitForSeconds`: none of it passes while the game's time stands still).
- After that wait it does, in this order: item views; hands and slot 4 (each worn item's effects taken off, then
  `Equip(id, true)`); the weapon upgrade counters with their damage and speed; every upgrade receiver.
- *Inferred*: a replay left before that step is over must wait for it (`Game/LoadStep`), or the load adds the run's
  pieces and hands on top of what was just put back.

## 1. Armour

**Shown after a load (read).** The first step of the private coroutine `PlayerStats.OnDeserialized()`, with no wait
before it. For each of the 10 entries of `CurrentArmorTypes` it finds the `ArmorSet` and calls, twice (a set can have
two models), the private
`ToggleArmorPiece(ArmorTypes modelType, Material mat, int index, bool onoff)`: `(ModelType, Mat, i, true)` and
`(ModelType2, Mat2, i, true)`. That switches the piece's object and sets its `sharedMaterial`, nothing else.
`ToggleArmorPiece` has only three callers: this one, `AddArmorVisible` and `HitArmor` (one piece breaking).

The same step also:
- sets `Stealth` to 0, then runs each set's `Effects` through `ItemUtils.ApplyEffectsToStats(effects, true, 1)`;
- refills a piece whose saved `CurrentArmorHP` is 0 to the set's full `HP`;
- counts `ArmorVis` up by one per piece, at most to the last worn place + 1;
- switches `WarmsuitModel` on or off by whether entry 0 is `Warmsuit` (16), and with the suit on stops there and
  calls `PlayerClothing.RefreshVisibleClothing()`;
- writes `Armor` (sum of the sets' `HP`, 0 to 2000), keeps `ColdArmor` within 0 to 1, calls `UpdateArmorNibbles()`.

**It only switches pieces on.** An entry that is `None` is skipped, so a piece already showing stays (*inferred*:
running it again in play leaves the run's pieces on and adds the effects a second time. Do not call it).

**All of them off: the game has no method for that** (read). The nearest is the public
`PlayerStats.AddArmorVisible(ArmorTypes type)`, called only from `ItemUtils.ApplyEffectsToStats`:
- `Warmsuit`: every piece off, its effects taken back, and the piece **returned to the bag** if it has lost less than
  4 HP (dropped if the bag is full); then `ArmorVis` 0, entry 0 = 16, the suit's model on, clothes refreshed.
- `None` with the suit on: suit off, clothes refreshed. `None` without it: writes `None` in the first free place, so
  nothing changes; with all 10 places taken it removes the one at `ArmorVis`.
- any other type: the first free place counted from `ArmorVis`, always with full HP; replaces a piece when all are
  taken. With the suit on it takes the suit off into the bag.

It checks no state itself (logs, a carried body, a view).

**Saved fields (read)**: `CurrentArmorTypes`, `CurrentArmorHP` (private), `ArmorVis`, `Armor`, `ColdArmor`, `Stealth`
(saved, but zeroed and rebuilt by a load), `SoundRangeDampFactor`, `Flammable`. The suit itself is also slot 4 in
`_equipmentSlotsIds`.

**Safest put-back (*inferred*)**: direct, not through `AddArmorVisible`, which gives items away and resets HP.
1. At WATCH, copy both arrays (`Clone`, not the reference) and the six numbers above.
2. On leaving, for every entry of the run's `CurrentArmorTypes` that is not `None` and not `Warmsuit`:
   `ToggleArmorPiece(..., i, false)` for both models, then write `None` and HP 0. **Do this before the hands and slot 4
   are filled**: putting the watcher's suit on runs `AddArmorVisible(Warmsuit)`, which would put the run's pieces in
   the watcher's bag, after the counts were set.
3. Let the suit go on or off through the game's own slot 4 (below), as `SavestateBridge.HandsBack` already does.
4. Then write the watcher's arrays, `ToggleArmorPiece(..., i, true)` for both models of each piece,
   `WarmsuitModel.SetActive(entry 0 is 16)`, the six numbers, `ArmorVis`, and `UpdateArmorNibbles()` (needs
   `Scene.HudGui`). Write the numbers last: the suit's effects move them.

`ArmorSets[].Effects` is asset data, not code: which effects a set has was **not read**. The kinds that are not one of
the six numbers would be missed by step 4 (`SnowFlotation` sets `FpCharacter.snowFlotation`, `MaxAmountBonus` a bag
limit). One look at the live `ArmorSets` settles it.

## 2. Pieces on weapons (`UpgradeViewReceiver`)

**After a load (read).** `PlayerInventory.OnDeserialized` calls the private `UpgradeViewReceiver.OnDeserialized()` on
each entry of `_upgradeViewReceivers`, as its last step but one (the quick select is last). A receiver:
1. destroys its own object if it carries an `EmptyObjectIdentifier` (a stand-in made by the loader), and stops;
2. puts itself on layer 0;
3. makes `_currentUpgrades` an empty list if it is null; does nothing more if the list is shorter than `_upgradeCount`;
4. cuts the list to `_upgradeCount`;
5. for each entry copies the prefab from `_upgradeCog.SupportedItemsCache[ItemId]._prefab` under itself, with the
   saved local position and rotation, then `SpawnMirrored(UpgradeViewData)`: one more copy under `_mirrorHeld` (the
   held model) and one under `_mirrorInventory`, each only if set, and `Version` + 1.

It **never clears first**: a second call doubles every piece. It needs `SupportedItemsCache`, which `UpgradeCog.Awake`
fills (the load calls that itself, earlier in the same coroutine). It checks no logs, view or hands, and works on
objects that are switched off (*inferred*: it is a direct call that only copies and parents).

**Clearing one (read).** Only `UpgradeCleaner.CheckDisassemble()` does it (taking a weapon apart in the bag). Do not
call it: it wants the Craft key, gives back 40 % of the parts, throws debris and sets the time scale. Its clearing is:
`CurrentUpgrades.Clear()`, `Count` = 0, every child of the receiver, of `_mirrorHeld` and of `_mirrorInventory`
removed, `Version` = 0. For the weapon it also calls `weaponInfo.ResetStats()` and empties
`ItemsUpgradeCounters[weapon id]`.

**Saved fields (read)**: on the receiver `_currentUpgrades` and `_upgradeCount`. **Apart from it**, on
`PlayerInventory`: `_upgradeCounters` / `_upgradeCountersCount`, filled at each save from the live
`ItemsUpgradeCounters`. So clearing or restoring the pieces alone still saves the run's damage and speed upgrades.
Paint is a third store: `HeldItemsData._weaponPaintColors`, from `EquipmentPainting.Color`. Setting that to "none"
changes the field but not the material (`ApplyColor` handles only green and orange).

**Safest put-back (*inferred*)**
1. At WATCH, for each receiver: a new list with the same entries (the list is what gets cleared; the entries were
   never seen changed after they are made) and `Count`. Also a deep copy of `ItemsUpgradeCounters`.
2. On leaving, only for receivers that differ: clear as above, minus the debris (`Destroy` the children; they go at the
   end of the frame, so a count of children in that frame is too high). Set `CurrentUpgrades` to the copy and `Count`,
   then call `OnDeserialized()` once.
3. For each weapon whose counters differ: `ResetStats()` on its `_heldWeaponInfo`, empty its counters, then per kind
   `CraftingCog.ApplyWeaponStatsUpgrades(int weaponId, int upgradeId, WeaponStatUpgrade[] upgrades, bool false, int amount, ItemProperties null)`
   with `SupportedItemsCache[upgradeId]._weaponStatUpgrades`, **and only then** write that counter: the call reads the
   counter for its falling bonus, so a counter written first gives too little. That is the load's own order.
   `ApplyWeaponStatsUpgrades` also handles kinds that give things (flare ammo, battery, a tape), so use it only for the
   ids in the counters, as the load does; the item's `ActiveBonus` it may set is `PlayerKeep`'s to write after it.
   (Parameter names are mine, the types and order are read. `ResetStats` goes back to base values that
   `weaponInfo.Awake` takes: *inferred*, a weapon never held yet may not have them, so check for 0 damage.)

A Full load builds new receivers: match them by place in `_upgradeViewReceivers`, not by reference (*inferred*; the
order comes from the scene).

## 3. Clothes

**After a load (read).** The private `PlayerClothing.OnDeserialized()`, at once, no coroutine: makes missing lists,
cuts `_availableClothingOutfits` and `_wornClothingItems` to their saved counts, and only if **both** are empty gives a
default outfit (items 4 and 24 alone, a random one in co-op). Then the public `RefreshVisibleClothing()`, which does
the showing:
- fills `_wornClothingItemsFinal` from `_wornClothingItems`; with slot 4 filled only the hat is kept and -1 is added;
- `CoopPlayerVariations.SetVariation(PlayerStats.PlayerVariation, PlayerStats.PlayerVariationHair, final list)`;
- `UpdateSkinVariation(bloody, muddy, red, cold)`, the bag's clothing views, and in co-op `MpSync()`.

So it needs first: `LocalPlayer.Inventory` and `Stats`, the variation numbers and slot 4 already right, and the
clothing database (its `OnEnable` runs in `PlayerClothing.Awake`). A load refreshes before slot 4 is filled and is put
right when the suit goes on. It refuses in no state: no check of logs, swimming or a view.

**Saved fields (read)**: `_availableClothingOutfits`, `_availableClothingOutfitCount`, `_wornClothingItems`,
`_wornClothingItemsCount`, and on `PlayerStats` `PlayerVariation`, `PlayerVariationHair` and the other
`PlayerVariation...` numbers. `OnSerializing` recounts the outfits in the bag, **not** the worn count: write that one.

**Safest put-back (*inferred*)**: at WATCH copy the worn list, each outfit list, both counts and the variation numbers.
On leaving write them back (new lists again, so the copy stays clean), after slot 4 is right, and call
`RefreshVisibleClothing()` once. Do not use `SetWornOutfit(int)`: it takes the suit off into the bag, plays a sound,
swaps outfits by place and does not refresh. `AddClothingOutfit(list, bool)` drops an outfit on the ground at five.

## Where the game refuses: slot 4 only (read)

`PlayerInventory.Equip(int id, bool pickedUpFromWorld)` returns false for every slot but the left hand while logs or a
body are carried; for a locked slot; for some kinds of item in build mode; and when the bag has none (with `false`).
Taking off, `UnequipItemAtSlot(FullBody, false, true, false)`, has no such check, but does nothing on an empty slot.
Equipping over a filled slot waits that item's own delay; into an empty one it acts at once.

## The order I would use on leaving (*inferred*)

1. Wait until the load's bag step is over.
2. The run's logs down, hands and slot 4 emptied (`HandsBack` does this).
3. The run's armour pieces off, arrays emptied (part 1, step 2).
4. Bag counts, weapon pieces, counters and stats (part 2), then the items' `ActiveBonus`.
5. Hands and slot 4 filled, the watcher's logs lifted after.
6. The watcher's armour arrays, models and numbers (part 1, step 4).
7. Variation numbers, clothing lists, `RefreshVisibleClothing()`.

No save may start between 2 and 7. Steps 3, 4, 6 and 7 can each run within one frame; 2 and 5 cannot.

## To prove live before building on it

- WATCH with 3 damaged bone pieces on, a run start with 10 others: `CurrentArmorTypes`, `CurrentArmorHP`, `Armor`,
  `ColdArmor`, `Stealth` and the bag's counts the same before and after.
- The same with the warm suit on one side only, both ways round.
- An axe with feathers against one with teeth: children per holder, `ItemsUpgradeCounters`, `weaponDamage` and
  `weaponSpeed` before and after, then a save and a load of it.
- What `ArmorSets[i].Effects` holds.
