# What a Quick load does to racks and holders. "tester-2", 2026-12-30, 12:27 to about 12:55 UTC

Dev build of d892cc2b7 (calls itself v0.24.530), test copy 2, slot 5, Steam closed, alone on the PC. Before the load of the save: saves folder 0, `SteamAPI_Init() failed`. Saves folder the same at the end. Nothing sent out.
Everything built anew with BuildProbe, things put on with the game's own key (the last five holders: their component switched on by hand, not aimed at). Counted 3 s after each load. No error in the log after any load where it was read. `tools/` holds what was run.

## Live

a) in place in the state and now, three Quick loads. b) state empty, put on after it. c) in the state, taken after it. 4) another thing now than in the state.

| Holder (class) | a) children per slot | b) | c) | 4) |
|---|---|---|---|---|
| Weapon rack: axe, bow, flare gun (WeaponRackSlot) | **1, then 2, 3, 4**, all drawn; Full load: 1 | **stays**, id -1, `_storedItemGO` still set; Take does nothing (gun) | back once, can be taken | **both hang there**; Take takes the state's, the other stays for good |
| Explosives holder: bomb, dynamite (six WeaponRackSlots) | **1, then 4 after three** | **stays**, as above | back once | **both** |
| Rock thrower (MultiThrowerItemHolder), 2 rocks, 1 in the basket | **1, then 2, 3, 4, the basket too; `_nextItemIndex` 2, 4, 6, 8** | **all stay drawn, `_nextItemIndex` stays 8** | rocks back once, index right | one rock now, two in the state: slot 0 has 2, index 3 instead of 2 |
| Food holder: medicine (MultiItemRack, copies) | 1, 1, 1 | gone | back once, can be taken | **soda stays to be seen, the id says medicine** |
| Mannequin, skin rack (MultiItemRack, built-in renderers) | the same drawn | off | back | lizard now, bone in the state: right. The other way round not played |
| Garden, 2 aloe seeds | the same two piles, one per spot | gone, also after a second load | 2 back, one per spot, also after a second load | |

- An empty, never used weapon rack slot has no children; `_upsideDownBaseOffset` is the slot's own transform there. Empty render slots and baskets of the thrower have none either.
- Not tried: placing or taking a rock while `_nextItemIndex` is too high.

## From the code (single player)

- `WeaponRackSlot.OnDeserialized`: coroutine, waits by frames only (about 2), spawns if the id is above 0, clears nothing, does nothing for an empty slot. Take destroys `_storedItemGO` alone.
- `MultiItemRack.OnDeserialized`: at once, `UpdateRenderers` (no parameters, all slots). Spawns only under a slot with no child; an empty slot's renderers go off, its first child goes with `Destroy` (the frame's end). Another item's renderers or model are not put away.
- `MultiThrowerItemHolder.OnDeserialized`: at once. By the entry's number, up to the first empty one, a copy under `_renderSlots`, `_nextItemIndex` plus 1 each; then the baskets (`_anim.rockAmmo`) by `_ammoLoaded`. Clears nothing, resets nothing. Take and the basket's reset destroy child 0 only.
- `GardenDirtPile.OnDeserialized`: `Init` at once, spawns nothing. Garden, DryingRack and CookStew have no `OnDeserialized`; a rack's meat (`Cook`) makes no copy.

## For rounds 36 and the showcase (not begun)

- **`WeaponRackSlot._currentAddItem` and `MultiThrowerItemHolder._currentAddItem` are places in the item list, not item ids** (`ItemDatabase.ItemIndexById`). With ids set, 0 of 3 things hung; with places, bow, gun and crafted axe at once. Round 36's `tries` (its first way) and showcase.py's `hang` set ids.
- The plane axe (id 80) did not hang on the weapon rack, with its place set either; the crafted axe (87) did. The showcase hangs the plane axe.
- `MultiItemRack._currentAddItem` is the place in the slot's own list. Taking one did nothing at 0.9 m from the food holder's trigger (its component was off there), at 1.6 m south it did.

## Left

- Drying rack with meat: three tries hung nothing (its component stayed off where I stood; with it switched on by hand, still nothing). Not measured.
- A pot of stew: not made.
- Bone now, lizard in the state on the mannequin.
- B (round 36 `--only 3`) and C (the showcase `filling animals ghost sky`): not begun, this session's size limit was reached.
