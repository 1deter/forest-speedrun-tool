# Item amounts and pickups (IL)

Read with `tools/ILScan`, 2026-12-22, nothing proved live. For "Simplify spot
start and split events". `PlayerInventory` unless named.

## AmountOf(id, allowFallback)

1. With an `ItemFilter` set, the filter answers (the unlimited-items cheat: 100000).
2. Else `AmountOfNF`: the log item returns `Logs.Amount`. Otherwise
   `_possessedItemCache[id]._amount` (0 if missing), **plus 1 if the item is in
   any of equipment slots 0 to 4** (`HasInSlot`; 1 at most, however many slots).
3. Still 0 and `allowFallback`: the sum of `AmountOf` over the item's `_fallbackItemIds`.

So **yes: an item in a slot counts even with no entry in `_possessedItems`**.
`_equipmentSlotsNext` (an item on its way to the hand) is not counted.

## PickUp

- `Collect()` calls `MainEffect()`; if that is true or `_destroyIfFull`, `CollectBonuses()`
  (`AddItem` for each bonus) and the pickup is cleared. Else, unless `_preventFakeDrop`,
  a fake drop: nothing is added.
- `MainEffect()` always calls **`AddItem(_itemId, _amount, _preventAutoEquip, false, _properties)`**.
  If it returned true and `_forceAutoEquip`: `UnlockEquipmentSlot(0)`, then `Equip(_itemId, false)`.
  It never calls `Equip(id, true)`; `AddItem` does, for the second kind of item below.

## AddItemNF: two kinds of item

**`_maxAmount >= 0` (goes in the bag):** the entry is made if missing and
`_amount += n` **at once** (capped, and one less room when it is in its slot).
Then, if auto-equip is allowed, not swimming, the item is equippable, and its slot is null or
slot 0 holds `_noEquipedItem`: `Equip(id, false)`, which calls `RemoveItem(id, 1)` in
the same call and starts `EquipSequence`. So a single item that goes to the hand
ends the pickup with `_amount` 0 and the slot set. `_amount` was written: up, then down.

**`_maxAmount < 0` (held only):** `Equip(id, true)`, no `InventoryItem` made and
**`_amount` never written**. It isn't when put away either: `UnequipItemAtSlot` skips
`AddItem` for it, and drops it in the world if `IsHeldOnly`. Which items these
are is data (`Item._maxAmount`).

**Put away** (`Stash...` -> `UnequipItemAtSlot(slot, false, true, ...)`), first kind:
the slot is emptied, then `AddItem(id, 1, true, true)` puts `_amount` back up.

## Traps for a split

- **`AmountOf` can dip.** `Equip(id, false)` takes 1 from `_amount` at once, but
  `EquipSequence` fills the slot at once only when it is empty. When it holds another item it
  waits that item's `_unequipDelay` first (unless `timeScale` is 0). Until then a last one counts 0.
  `HasInSlotOrNextSlot` sees it.
- **Events:** on `EventRegistry.Player`, a bag item that auto-equips publishes `RemovedItem` and
  `EquippedItem`, **not `AddedItem`**. One that stays in the bag publishes `AddedItem`; so
  does each put-away. A held-only item publishes `EquippedItem` and `AddedItem`.
- `AddItem` can return true with fewer added than asked (part of it over the maximum).
