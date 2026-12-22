# The real inventory in a replay (IL)

Answers to questions 1 to 6 of `tasks/notes/T-1194-real-menus.md` and step 9 of
`tasks/notes/T-1195.md`. Goes on from `e-inventory.md` and `d-book.md`.

**Read** = seen in the code of the installed game (the readable listing; the
copy maths of question 1 and all of step 9 also in `ilscan body`).
**Inferred** = follows from it, not seen. **Data** = in a prefab or scene: ask
the bridge. No game was started, nothing here is proved live.

## What it means for the build

- **Copies on the mat are placed at random** (`UnityEngine.Random`). Record each
  copy's item id, local place, turn and scale; they can't be worked out from
  "two sticks".
- **Record what is drawn, not why:** nearly every look is a `sharedMaterial` on
  a known renderer, or a part switched on or off. New objects come from four
  places only (question 1).
- **A copy of the bag must be stripped before it wakes.** Its scripts write to
  the watcher's game (last part of question 2).
- **Count bag time in real time:** the bag stops game time (not on Hard, Hard
  Survival or multiplayer), but its movements use `Time.unscaledDeltaTime`.

## 1. What is made while the bag is open

### Several of one item: `InventoryItemView._multiViews` (private list)

Read, `InventoryItemView.SpawnAnyMultiview(source, parent, randomRotation, properties)`:

| | Item with a mat view | Item without one |
|---|---|---|
| Called by | `SetMultiViewAmount` | `SetAnyMultiViewAmount` |
| Owner | the mat view, `CraftingCog.ItemViewsCache[id]` | `CraftingCog._lambdaMultiView` |
| Copied from (`source`) | the mat view itself | the bag's own view, `InventoryItemViewsCache[id][0]` |
| Parent | the mat view's parent, so copies are its **siblings** | the `LambdaMultiview` object |
| Place | the owner's world place + a random offset | the same, offset 3 times as wide |
| Turn | the source's, then a random -50 to 49 degrees about y; for items thin one way and tall also -45 to 44 about z or x | the source's world turn |
| Scale | the source's `localScale`, set after parenting | the same |

- The offset is flat (world y is 0) and shaped by the source's collider size.
- **Name:** the code sets none, so it is Unity's `<source name>(Clone)`
  (inferred). Names repeat: tell copies apart by their place in `_multiViews`.
- **With `_allowMultiView`, the mat view itself is never what you see.**
  `SetMultiViewAmount` switches it on, makes the copies and switches it off
  again, also for an amount of 1. Without `_allowMultiView`, one view is
  switched on whatever the amount.
- At most `_maxMultiViews` (*default* 20) of one kind.
- Each copy has `_isCraft` true and `MultiViewOwner` = the owner. Taking one off
  destroys it (`RemovedMultiView`, `RemovedMultiViews`, `ClearMultiViews`).

### `_lambdaMultiView`

Read, `CraftingCog.Awake`: one new object named `LambdaMultiview`, child of the
cog, local place (-2.5, 2.5, 2.5), `_itemId` -1, nothing to draw. One list
holds every kind of item without a mat view, so go by each copy's own `_itemId`.

### Everything else that is made

| What | Where from | Parent, name, life |
|---|---|---|
| The made item | `CraftingCog.DoCraft` calls `Add` | **no special object:** a mat view or copy as above |
| A puff on crafting | `DoCraft`, `_craftParticle1` | none, at `_craftParticleSpawnPos`; how long is data |
| A tray's content | `ItemStorageProxy.RefreshItemViews`, `SpawnView` | a new object `content` under the proxy, one copy of the bag view per used **slot** (not per item); all remade when `_storage.ContentVersion` changes |
| Feathers, teeth and so on, on a weapon | `UpgradeCog.ThrowUpgradePart` (`UpgradeCogItems._prefab`) | under the current `UpgradeViewReceiver` on the mat view; flies in over `_singleImplantDuration` |
| The same part, twice more | `UpgradeViewReceiver.SpawnMirrored`, from `AddView` | under `_mirrorHeld` (in the hand) and `_mirrorInventory` (**the view in the bag**), at the same local place and turn |
| Taking a weapon apart | `UpgradeCleaner.CheckDisassemble` | each part goes under a new root object `UpgradeViewShell` with physics, 1.9 s; the mirrors are destroyed. `timeScale` is 1 for 2 s |

`UpgradeViewReceiver.CurrentUpgrades` lists the parts on the mat view (`ItemId`,
`Position`, `Rotation`) and `Version` goes up with each: enough to rebuild them.
Outside these, a name search of the item, crafting and clothing code found no
other `Instantiate` that puts something in the bag. Things thrown out of the bag
(`InventoryItemView.Update`, `PlayerInventory.FakeDrop`,
`PlayerClothing.DropOutfit`) are world objects; `QuickSelectViews` makes its
copies in the quick select slots.

### Moved, not made

- **The made item rides an animation:** `animateCraftedItemRoutine` puts it under
  `_craftAnimateParent`, fires `craftTrigger` on `_craftAnim`, and puts it back
  after `WaitForSeconds(1.3)`. That is game time, so with time stopped it
  should stay under that parent until the bag closes (inferred). **Record its
  world place, or its parent too.**
- **Upgrading:** `UpgradeCog.Update` lifts the item to `_upPosition`, turns it
  (`RotateAround`) and brings it back; `_disableWhenActive` is off meanwhile.
- **Spreading on hover:** `inventoryItemSpreadTrigger` / `inventoryItemSpreadSetup`
  move the bag's items (`sourceObjects`, or `offsetSourceObjects` with
  `offsetRenderersMode`) from `startPositions` to `targetPositions` over 0.5 s,
  and back after 0.25 s (0.1 s for single items). Some also have an `Animator`
  with a bool `open`. Not on the mat: both scripts remove themselves there.
- **The cog:** `UpdateCogRotation` turns `_targetCogRenderer` while hovered.

## 2. What changes how an item looks

`_renderers` is an array of `InventoryItemView.RendererDefinition`: public
`_renderer`, `_defaultMaterial`, `_selectedMaterial`, `_sheenMaterial`.
**All of these set `Renderer.sharedMaterial`; none makes a new material.**

| Look | Class and method | How |
|---|---|---|
| Under the cursor | `RendererDefinition.Highlight` | material: `_selectedMaterial`, back to `_defaultMaterial` |
| New in the bag (shine) | `RendererDefinition.Sheen`, from `PlayerInventory.SheenItem` | material: `_sheenMaterial`; goes at the first hover |
| Owned or not | `PlayerInventory.ToggleInventoryItemView` | the view's object on or off: the first `AmountOf(id)` in the list are on |
| Arrows and others with a bonus | `ActiveBonusListenerMat.ToggleItemViewMat` | material, `_renderers[0]` only, from `_bonuses` |
| Cloth and other bonus parts | `ActiveBonusListener` / `ActiveBonusListenerMulti`, `OnActiveBonusChanged` | objects in `_targetGOs` on or off, `_targetObjects` enabled or not. Which bonus on which item is data |
| Meat going off | `DecayingInventoryItemView.ToggleState` | material from `_decayStatesMats`, by `DecayProperties._state` (Fresh 1, Edible 2, Spoilt 3, DriedFresh 4, DriedEdible 5, DriedSpoilt 6) |
| Timmy's drawings | `DrawingsInventoryItemView.RefreshMaterial` | material: `Prefabs.Instance.TimmyDrawingsMats[last id]` |
| Map and toy robot pieces | `MapInventoryItemView` / `RobotInventoryItemView`, `AddPiece` | `_piecesRenders[n]` on (for the map, the loose piece `_piecesIIV[n]` off) |
| Weapon upgrades | `UpgradeViewReceiver` | **new objects** (question 1) |
| Clothes | `ClothingInventoryView.Highlight`, `PlayerClothing.ToggleClothingInventoryViews` | material on hover; view on or off per outfit |
| Recipe book | `ShowRecipeBook.Highlight`, `ToggleRenderers` | material; `Renderer.enabled` |
| The artifact ball | `artifactInventorySync.OnEnable` | **property block** `_EmissionColor`, set as the bag opens: the one look a material and on/off miss |
| "Options" text | `OptionsInventoryView` | `TextMesh.color` |
| The ground under the bag | `InventoryFakeGround.OnEnable` | one of four objects on: outside, snow, cave, endgame |
| The cog | `CraftingCog.ShowCogRenderer`, `OnMouseEnterCollider` | `Renderer.enabled`; material |

- **Water skin:** `WaterSkinInventoryItemView` changes no look; how full it is
  shows only in the card. A `Types` listener may switch a part: data.
- **Quiver:** no class of its own was seen. Its arrows are ordinary views (on or
  off, plus the bonus material).
- **Paint and blood** (`EquipmentPainting`, `BloodyWeapon`) go to the item in the
  hand (`_held`), not to the bag's view.
- `_materialWhenAttachedToPack` is only for the quick select slots.
- **Weak spot of `_defaultMaterial`:** `Highlight(true)` first stores whatever
  material is on the renderer. Read `_renderer.sharedMaterial` for what is seen.
- `_renderers` need not list every renderer under a view: data.

**To record:** per view, whether it is active and the material of each
`_renderers[i]`; per part, on or off. Compare and store on change.

**Why a copy must not run its scripts** (read): `InventoryItemView.Update` crafts,
eats and equips from real key presses; `OnMouseEnterCollider` drives
`VirtualCursor.Instance` and `Scene.HudGui`; `OnDisable` of `UpgradeCleaner`
sets `Time.timeScale` to 0 if the watcher's bag is open; `ActiveBonusListener` hooks item
properties. `CraftingCog.OnEnable` empties trays and re-adds the held item to
the bag. Make the copy under a switched-off object, remove the scripts and
colliders, then switch it on.

## 3. The card at the hovered item

- **Object:** `HudGui._inventoryItemInfoView` (`HudGui.InventoryItemInfoView`),
  shown by its `_root`.
- **When:** `ShowItemInfoViewDelayed` stores the item; `HudGui.Update` calls
  `ShowItemInfoView` 0.2 s later in real time. `CheckItemInfoViewCounter` hides it.
- **Place:** `ShowItemInfoView` sets `_root.transform.position` once, from
  `HudGui.GetInventoryScreenPos(renderer, 14)`: the item's rectangle seen by
  `LocalPlayer.InventoryCam`, card to its right, above or below, kept on screen,
  then through `HudGui.ActionIconCams`. **It does not follow the cursor.**

| Part | Field | From |
|---|---|---|
| Picture | `_icon` (`UITexture`) | `InventoryItemsInfoCache[id]._icon` |
| Name | `_title` | `_titleText` and its translation key; for meat `GetMeatItemName` |
| Text | `_description` | the same way; "%" becomes steps, battery, air or fuel; for meat `GetMeatDecay` |
| Effect | `_effect` | the same way; for the water skin clean, polluted or empty, and how full |
| Amount | `_amountText` (`ItemAmountLabel`) | **reads the watcher's own `AmountOf` in its `LateUpdate`** |
| Weapon bars | `_speedBonusView`, `_damageBonusView`, `_blockView` | `_heldWeaponInfo`: speed / 12, damage / 12, 1 - block |
| Keys | `_leftClickIcon` / `_leftClickText`, `_rightClickIcon` / `_rightClickText` | `_leftClick`, `_rightClick`, and what can be done right now |
| Backing | `_background` | height from `_backgroundSizes` by lines, width at least 460 |

- `_weight` is always switched off here.
- **On the mat there is no card,** only `ClickToRemoveInfo` and, if
  `_canEquipFromCraft`, `ClickToEquipInfo`.
- Clothes have their own: `_clothingItemInfoView` (`_root`, `_content`), same
  delay and placing.
- Several texts come from the watcher's own stats, so **record the finished
  texts**, not the item id alone. They are in the runner's language then.

## 4. The cursor

`TheForest.Utils.Input.mousePosition`: public static property, `Vector3`, read
only. Without VR it is, in this order:

1. `VirtualCursor.Instance.Position` while `UseVirtualPosition` is true;
2. Rewired's `Mouse.screenPosition`;
3. Unity's `Input.mousePosition`.

- **Bag and book:** the first. `VirtualCursor.LateUpdate` sets
  `UseVirtualPosition` for `CurrentView` 3 or 5 (and always on a gamepad) and
  moves the point itself from "Mouse X / Y". The system cursor is locked, so
  Unity's own value is wrong there.
- **Pause:** the second. It is right as long as Rewired follows the mouse
  (inferred).
- Pixels from the bottom left (inferred: it starts at half of `Screen.width` and
  `height` and goes straight into `ScreenPointToRay`). In the bag x stops 20
  short of the right edge and y 20 above the bottom. `z` is 1 in the bag and 3 in
  the book: ignore it. **Store it divided by the screen size.**
- It moves in `LateUpdate`, so an `Update` reads last frame's point.
- **The picture:** `HudGui.MouseSprite` (a Transform), placed by
  `GuiCamC.ScreenToWorldPoint` in the bag and `BookCam` in the book. Its look is
  `VirtualCursor._cursorType`: Hand 1, Inventory 2, InventoryHover 3, Arrow 4
  (`SetCursorType` switches `MouseSpriteHand`, `MouseSpriteInventoryArrow` and
  others).
- **Clicks in the bag:** Rewired buttons `Combine`, `Equip`, `Batch`, `Drop`,
  `Craft`, `Fire1`, read in the scripts above. Which mouse button each one is
  depends on the runner's bindings.

## 5. Does the bag's camera move

**Not by any code found.** Every use of `LocalPlayer.InventoryCam` (11 methods, by
`ilscan refs`) only sets the field or projects points and rays; none moves it.
`PlayerInventory.Open` does the same for the cog, a stash and a tray.

- The bag: `PlayerInventory.Start` unparents `_inventoryGO` and keeps only its
  turn about y; `Open` sets its height to 300. x and z stay.
- So one fixed camera place relative to `_inventoryGO` should do (inferred: the
  camera sits under it, as `Open` never switches it on). An animation or a
  script on the camera's own object that uses its `transform` would not show in
  this search: compare its place twice over the bridge.
- `InventoryImageEffectOptimizer` switches its shading and blood effects by the
  watcher's quality settings and `BleedBehavior.BloodAmount`.

## 6. The animated book

- **The tree of `survivalBookAnimated` is data**, and so are the clips' lengths.
- **Two animators, two layers of names** (read, `survivalBookController`):

| | The book's own (`animator`, on the controller's object) | The player's, layer 1 |
|---|---|---|
| Opening | `bookHeld` true, then `CrossFade` to `Base Layer.toBookIdle`, starting at the player's own `normalizedTime` | `idleToBookIdle` (only its hash is made here) |
| Open | - | `upperBody.bookIdle`: the real book takes over |
| Closing | `bookHeld` false, `Play` of `bookIdleToIdle` from 0 (`FinalCloseBook`) | `bookIdleToIdle` |

- **Seconds in code:** the controller's object goes off 1 s after closing starts
  (`Invoke("setCloseBook", 1)`); the fast close resets after 0.2 s. No opening
  time is in code: it ends when the player's animator reaches `bookIdle`.
- For a copy: play `toBookIdle` at the runner's recorded time in that state.
  `ForceAnimatedBookReset` plays `bookIdleToIdle` from its end, which is the
  closed pose.

## Step 9 of T-1195: particle children

**The copies' assumption is right.** Read in `UnityEngine.dll`,
`ParticleSystem.IterateParticleSystemsRecursive`: for each child it calls
`GetComponent<ParticleSystem>`, and only if there is one does it act on it and go
on below it. A child without a `ParticleSystem` is skipped **with everything
under it**.

- `IterateParticleSystems` acts on the system itself first, then on its children
  if asked to. `Play`, `Stop`, `Pause`, `Clear`, `Simulate` and `IsAlive` all use
  it.
- It also stops going through the remaining children of an object as soon as the
  action returns true for one of them. Which calls return true was not read.

## Still open (needs the game)

Questions 7 to 10 of the plan, and from here: whether `_craftAnim` runs while time
is stopped, where the made item sits then, the book's tree and clip lengths, and
which bonus switches which part.
