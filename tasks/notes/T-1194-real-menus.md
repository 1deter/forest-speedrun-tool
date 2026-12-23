# The game's own inventory, book and menus in a replay (author, 2026-12-22)

The author saw the mock's three panels: A is the best of them, but "ideally
i'd want the true menu to be recorded alongside the mouse navigation and
interaction ... it's just a rendered scene the same way the game is? (same with
the book and menus ...)". On telling the two apart: "i guess it's already
intuitive if it shows the replay bar over it". So the tile panel is not built.

## What each needs

| | Can it be shown | What is missing |
|---|---|---|
| Inventory | Likely: `PlayerInventory._inventoryGO` is models at height 300, seen by `LocalPlayer.InventoryCam`. A bare copy with a camera of its own, dressed with the runner's items, touches nothing of the watcher's. The game's own scene can't be used: it shows the watcher's items | which parts are drawn and in what look, the copies made for several of one item, the info card; the live reads below |
| Book | Built (T-1193): page, ticks, numbers. What the cursor is on lights up already (a renderer switched on) | the cursor |
| Pause menu and options | Possible later: it is flat UI (NGUI) and needs a copy of that; the way the prompts are copied would do | which panel is open, the hovered row; the pages of options hold the watcher's settings, so a copy would show theirs |

The cursor of the bag and the book is a picture the game moves itself
(`HudGui.MouseSprite`, `VirtualCursor`), not the system's.

**Never:** open the watcher's own bag, change `CurrentView`, `timeScale` or
the input state.

**Size:** the cursor is kept as few straight stretches, as a thrown thing's way
is; the parts only when one changes. Expected: under 100 KB for ten minutes in
the bag before packing (a guess, to be measured).

## Questions for the PC

IL (ILScan, no game; words, no pasted code):

1. `CraftingCog`: what is `_multiViews` made from, under which parent, with what
   name and place; the same for `_lambdaMultiView`. Is anything else
   instantiated in the bag while it is open (the made item, a tray's content)?
2. `InventoryItemView`: every field and method that changes how the item looks:
   `_renderers[i]` (its fields: `_renderer`, `_defaultMaterial`,
   `_selectedMaterial` ...), bonus looks, `UpgradeViewReceiver`, decaying food,
   water skin, quiver, cloth. A material, a switched-on part, or a new object?
3. The info card at the hovered item: which `HudGui` objects, which texts and
   pictures, who places it.
4. `TheForest.Utils.Input.mousePosition`: a static property, `Vector3`, in
   pixels from the bottom left, and right in the bag, the book and the pause?
5. Does the bag's camera move with the cursor or for a storage?
6. The animated book: `survivalBookAnimated`'s tree, and what plays its opening
   and closing (animator, state names, seconds). (Asked before.)

Live (bridge), with the bag open on Hard:

7. `_inventoryGO`: how many objects, `Renderer`s (drawn / all), scripts, lights;
   its place and scale; the names two levels down.
8. `LocalPlayer.InventoryCam`: field of view, near / far, depth, clear flags and
   colour, mask, the image effects on it; does the ambient light or the fog
   change when the bag opens?
9. The tree's `Renderer` count (all, also the switched off) before and after:
   two of one item on the mat, an item made, a stash opened, an upgrade
   made. Which numbers change, and by which new objects?
10. A copy: `Object.Instantiate(_inventoryGO)` under a switched-off object, how
    many ms, and then destroy it. Do any warnings come?
