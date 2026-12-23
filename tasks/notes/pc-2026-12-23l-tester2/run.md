# PC tester-2, 2026-12-23 from 22:05 UTC, v0.24.499 (7a8b7d55b, Dev), copy 2, slot 5

Uploads off, speedrun.com key and site token empty, `RecordActors = true`. Tester-1's game was open beside it.

## T-1551, the white house icon over a building: DONE (`house-icon.jpg`: 5, 9 and 40 m)
**How it works (IL, and the numbers read live at a new `Shelter`):**
- **Parts.** `HomeIcon` on `<building>/HomeIconTrigger` has `_iconGo` = `<building>/LastBuiltLocation`: a `GUITexture` `Home_Outer` (white, alpha 0.196) and an `OverlayIcon`; its child `LastBuiltLocation` is the `GUITexture` `Home_Inner` (`HomeIcon._guiTex`), at the parent's place with z +0.02.
- **Size.** `pixelInset` (-29, -29, 58, 58) for both, the same at every distance. Read at 1920x1080 only; no writer of it was looked for, so other screen heights are open.
- **Colour.** Outer: white, 0.196, constant in all reads. Inner: `HomeIcon.get_CurrentColor` = the colour of `HudGui.OverlayIconWidgets[_type]._rotationItems[_color]._icon`, alpha set to 0.4. New hut: `_color` 1, RGBA(1, 0.815, 0.164, 0.4). `_color` 0 means no icon at all; the runner changes it with "Rotate" while at the building.
- **Place.** `OverlayIconManager.LateUpdate` -> `OverlayIconType.Update` -> `OverlayIcon.DoUpdate`: `MainCamTr.InverseTransformPoint(target)`, z not under 0.1, plus `_offset` (0, 0, 0), back to the world, then `MainCam.WorldToViewportPoint` into `transform.position`. The target is `HomeIconTrigger`'s place, taken when the icon registers (`TargetPosition`). Behind the camera z is held at 0.1, which throws the point off the screen.
- **Fade, scale with distance:** none. Read the same at 9, 15 and 40 m; the IL has no distance test for one icon by itself.
- **On and off, near:** `HomeIcon.GrabEnter` / `GrabExit` (the trigger's own collider). Inside, `_iconGo` is inactive and `HomeIcon` enabled, which shows the colour chooser (`ItemListWidget.ShowList`) at the building instead. Live: inside at 2 and 5 m, outside at 9 m. That is by trigger, so it differs per building.
- **On and off, all:** `PlayerPreferences.ShowOverlayIcons`, the inventory's view is World, `Scene.Atmosphere` exists, and the icon's `IsInCaves` equals the player's (`IgnoreInCaveStatus` in the sinkhole skips that). `DoUpdate` also needs `MainCam`.
- **Grouping** (`PlayerPreferences.OverlayIconsGrouping`, on here): icons of the same `Type` (kind, colour and cave) within 70 m become one, those within 400 m a second level. The one with the most neighbours in range stays and stands at the mean place, on the ground + 5 m; the others go off. A group opens when the player is nearer than 25 m + the group's own reach (`GroupMinBreakRange`), the second level at 75 m + its reach; opening slides from the mean to the own place in 0.25 s (`EaseInQuart`). Blueprints' hammers (`_dynamicIcons`) are never grouped. Registered icons on something with a `Rigidbody` above take another branch, not read further.
- **Others with an `OverlayIcon`:** `OverlayIconTypes` Home, Flag, Hammer. In this world: buildings (Home) and blueprints (`Ghost_*/LastBuiltLocation`). `GuiTextureColor` follows a `HomeIcon`'s colour on other things. No flag was in the world.

**For the build:** reading `GUITexture.enabled`, active, the inner colour and `OverlayIcon`'s shown place (`_relativePosition` through the camera, or group / own target) per icon is enough; size is constant.
Not read live: a group, a cave, a flag, other resolutions.

## I-0616, a bomb's `ActiveBonus` (IL; nothing written live)
- **Where it lives:** `InventoryItemView.Properties` (`ItemProperties._activeBonus`, `_activeBonusValue`), one per *view*, not in `_possessedItems`. The views: `PlayerInventory._inventoryItemViewsCache` (property `InventoryItemViewsCache`), `Dictionary<int, List<InventoryItemView>>`; the first `AmountOf(id)` views of the list are the ones owned (`ToggleInventoryItemView`). -1 = none; 8 `StickyProjectile`, 10 `BurningAmmo`, 21 `PoisonnedAmmo`, 26 `BoneAmmo`, 29 `ModernAmmo`.
- **Why it stays the WATCHed start's:** `AddItem` / `RemoveItem` with no properties pass null, and `ItemProperties.Any` *is* null; `ToggleInventoryItemView` then skips the copy. So counts put back never touch a bonus.
- **Writers:** crafting (`CraftingCog.ApplyWeaponStatsUpgrades`, all views of a multi-view item by `SetMultiviewsBonus`), a throw (`PlayerInventory.ThrowProjectile` sets the thrown view to -1), the bow, lighting a cloth, and on load `ActiveBonusMassSaver.OnDeserialized`.
- **The game's own way, to copy** (`ActiveBonusMassSaver`): save = every view that is active with a bonus above -1, grouped by item id; load = `view.Properties.Copy(saved)` on the first views of the item's list.
- **For `PlayerKeep`:** at Take, for each id and view index below the owned amount keep `view.Properties.Clone()` (virtual: meat keeps its decay state). In `RestoreItems`, after the last count pass, `view.Properties.Copy(kept)` by index, then `view.ActiveBonus = kept.ActiveBonus`: only that setter also calls `_bonusListener.ToggleItemViewMat` (the arrow material). Before the hands are filled. A removed food view is reset by `DecayingInventoryItemView.OnItemRemoved`, so counts must come first.
- `PlayerInventory.SortInventoryViewsByBonus` reorders the list, so index is only good against the list as it is then; taken in list order and put back in list order gives the same bag, as the game's save does.
- `Copy(null)` clears to -1 / 0: right for an owned view that had none.

## T-1226, do the plant zones stay unchanged when their states are put back: YES, with one part not covered
Way: load slot 5, a run recorded along z -693 on the ground at 25 m/s, the slot loaded again, every zone's `GZData._seed` and `_instancesState` copied (1,688 zones), WATCH from start to end with `PlayerLoc` = the replay camera every frame, `PlayerLoc` back to its own value, ESC, 6 s, then the copies written back (`Zp1.cs.txt`: `Keep`, `Loc`, `Back`).

| run | watcher at | zones changed after ESC, `PlayerLoc` alone back | after the states are put back too | 5 s later |
|---|---|---|---|---|
| 300 m (x 250 to -50) | x 250 | 4: a seed for one without | 0 of 1,688 | 0 |
| 700 m (x 650 to -50) | x 650 | 4: 3 new seeds, 1 with `FF-FF-FF` (taken) turned to `FD` (standing) | 0 of 1,688 | 0 |

- **`PlayerLoc` back alone is not enough**, and it is more than seeds: three plants counted as taken stood again in the save's data.
- **Putting back:** a zone that differs: `Despawn()`, `InstanceData = null`, then `_seed` and a copy of the bytes. None of the changed zones was showing at that time. As `GreebleKeeper` does for tree zones, without its `Spawn`.
- **The same plants stand** at the middle of the run (x 250) after it: 164 of 164, same zone, slot and kind, 161 at the same centimetre; 3 loose cages lie 0.01 to 0.3 m off (the two looks were in different loads; a load without a replay was not compared).
- **After a game save and load** (300 m run): the saved zones are the ones after the put-back, but for 3 zones that were showing at the watcher (`FE` to `FF` in empty slots, seeds the same). `GreebleZonesManager.OnSerializing` writes `FF` for each empty slot of a showing zone, so that is the game's save itself (IL; no save without a replay was made to compare). Same 164 plants after the load.
- **Not covered:** a zone never used (`FE`) that the replay turns to `FD` / `FC` (as in the slot 4 test of ac30d53ba): slot 5 has none on this way. The put-back is the same bytes copy. Nor a game save made *during* the replay (it would hold the lent state: `OnSerializing` reads the same arrays), a cave, `Random.seed`.

Slip: that one game save went to the account folder's Slot5 (the copy reads its slots there while Steam runs, `GetLocalSlotPath`), not `TheForest\0`. It was put back at once and is byte for byte the start's.

## Also seen
- At 22:12 both games were gone at once, mine while it went to the title screen (last log line: `TitleScene` loaded, no crash folder looked for). Cause unknown; perhaps the other session closed every TheForest.exe.
- `TheForest\0\SinglePlayer\Slot1` was there at 22:05 and is not now. Nothing here touches Slot1; a copy is in `C:\ForestCopies\saves-backup-t50-start\0`.
- No I-0667 exception in these logs' `Exception` lines.

## Handover
Stopped by the context cap. **Not started:** T-1588 steps 8 by eye, 11, 16, 4 on water, 14, 18 after a load; the next version's checks.
- State: my game closed, locks free, copy 2 has the Dev build of 7a8b7d55b, its config, runs and the saves compared equal to the start (but for Slot1 above). `.forest-root` of checkout elegant-blackwell-12a766 names copy 2, slot 5.
- Tools: `C:\ForestCopies\t50\tools` (tester2's of 23k with this checkout's path in `g.py`). `python cl.py launch|close`, `icon.py` 40 s, `zones2.py` about 2.5 min.
- Saving over the bridge, for step 18 after a load: `call static:TheForest.Utils.LocalPlayer Stats.JustSave`, `wait 1.5`, then `call <SaveSlotSelectionScreen handle from type> SaveSlotSelectionScreen.OnSlotSelection Slot5`. It writes where `SaveSlotUtils.GetLocalSlotPath` points, so settle first how to get `TheForest\0` (without Steam it is likely that one, not tried).
- A probe needs, after `Assembly.LoadFrom`, the bridge's type list emptied: the two lines in `zones.py`.
