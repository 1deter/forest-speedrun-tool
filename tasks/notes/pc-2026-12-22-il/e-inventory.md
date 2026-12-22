# E. The inventory (IL)

From the readable listing, nothing proved live.

## 1. The item under the cursor

- `CameraMouseEvents.Update` (on the inventory camera, by its use of the
  cursor ray; which camera object is data) keeps private
  `GameObject selectedObject` and sends `OnMouseEnterCollider` /
  `OnMouseExitCollider` to it.
- `InventoryItemView` (public `int _itemId`, `bool _isCraft`) has public
  `OnMouseEnterCollider()` and `OnMouseExitCollider()`. Entering sets
  protected `_hovered` and **`enabled = true`**; leaving sets `enabled =
  false`. **Read `enabled`, not `_hovered`:** `_hovered` is only cleared in
  `OnDisable`.
- **There is no static "hovered item".** Best: a patch on the two methods. Two
  things to know: entering does nothing while the upgrade cog runs, and
  closing the bag goes through `OnDisable`, not `OnMouseExitCollider`.
- Reading instead: `selectedObject` can be a proxy
  (`InventoryItemViewProxy._targetView`, the finished item on the mat;
  `MouseEventsProxy`), so it isn't always the view.
- The highlight is a material swap on each `_renderers[i]._renderer`
  (`_selectedMaterial`). The info card follows 0.2 s (real time) later, not
  for things on the mat.

## 2. The mat

- The player's instance: `LocalPlayer.Inventory._craftingCog` (public,
  `CraftingCog`).
- What is on it: public property `Ingredients`,
  `HashSet<ReceipeIngredient>`; each has public `int _itemID`, `int _amount`.
  It is private-set in place, so compare contents, not the reference.
- What is seen: `ItemViewsCache[id]` (views with `_isCraft`) switched on;
  several of one item are spawned copies (`_multiViews`), and items without a
  mat view go under private `_lambdaMultiView`.
- **The result is not previewed.** `DoCraft()` (private) removes the used
  ingredients and `Add`s the product, so it becomes **an ingredient like the
  others**. `HasValideRecipe` (public) is true while the cog can turn;
  private `_validRecipe` has `_productItemID` and `_productItemAmount`. An
  `Extension` recipe (`_type` 2) puts its product straight in the bag instead;
  an `Upgrade` (1) goes on to the upgrade step (`UpgradeCog`).
- `CraftingCog.Storage` (public) is set while a metal tray is on the mat.

## 3. Views

`PlayerViews` (nested in `PlayerInventory`): PlaneCrash -1, Loading 0,
WakingUp 1, World 2, Inventory 3, ClosingInventory 4, Book 5, Pause 6, Death 7,
Loot 8, Sleep 9, EndCrash 10, PlayerList 11, EndDeactivate 12.

- **A storage opens as `Inventory` (3) too:** `Open(IItemStorage)` is the one
  way in, called with the cog, an `ItemStash` or a metal tray. Tell them apart
  with `CurrentStorage` (public getter): the cog, or something else.
- `Loot` (8) is only set by `PlayerRespawnMP`: multiplayer.
- `ClosingInventory` lasts until the inventory's next `Update`.

**Opening:** main camera **off**, `_inventoryGO` (public) on and moved to
height 300 in the world, sound; then after 0.25 s (0.05 s from the book)
**`Time.timeScale = 0`**, except on Hard, Hard Survival and in multiplayer. So
a recorder that counts game time sees no time pass in the bag.
**Closing:** all of it back, `timeScale` 1.

The bag is a scene of its own seen by `LocalPlayer.InventoryCam`; amounts are
shown by how many `InventoryItemView`s are active
(`InventoryItemViewsCache[id]`).

## 4. A flat icon

Yes: `Scene.HudGui.InventoryItemsInfoCache` (public getter,
`Dictionary<int, HudGui.InventoryItemInfo>`), field `Texture _icon`, plus
`_titleText` and its translation key. The info card shows it in a `UITexture`.
Not every id need be in it (the game checks `ContainsKey`), and `_icon` may be
empty for some: data. The `Item` itself has no icon, only materials.
