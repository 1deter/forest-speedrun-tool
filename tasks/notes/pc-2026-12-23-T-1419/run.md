# T-1419 live read: a building's count and key prompts (2026-12-23)

Dev build of 24fbc2c6, game copy 2, a new Normal world, 1920x1080, enemies off. Blueprints were made by
calling `Create.CreateBuilding`; placing and putting in a log were the game's own `Build` press. Logs came
from `Inventory.AddItem 78`. Pictures: `sheet.jpg` (placing, no log, one log in, three kinds, damaged,
then the count with `ActionIconCams` off). Every widget with size, colour and place: `widgets-*.txt`
(IN = below `GuiCamC`'s object). Probe: `probe-uw.cs`.

## Main finding
The count is one object that is always there: `HudGui.BuildingIngredientsFollow`
= `HudGui/HUD_Ngui/Camera_HUD/AlwaysOnHud/Buildings/Ingredients`. It is switched on and off, follows the
blueprint by its own `UiFollowTarget`, and is drawn by **`ActionIconCams`**, not `GuiCamC`. It is not
below `ToggleableHud`. The keys on it are pooled `ActionIcon`s with `_follow._inHud` true.

Paths below: `~` = `HudGui/HUD_Ngui/Camera_HUD`, `ICONS` = `~/AlwaysOnHud/ActionIconCamera/ActionIcons/IconHolder`.

## The nine questions
1. **Placing** (`widgets-g2.txt`): `HudGui.PlaceIcon` = `ICONS/IconsAndText/Construction/PlaceIcon_new`
   (sprite `F_Base`, 150x150) with key E, and `HudGui.RotateIcon` = `.../RotateIcon_new` (sprite `Rotate`)
   with key R. Both stand at fixed places, x 0.5. No turn-variant key came up for the log cabin.
2. **At the blueprint:**
   - No log, none carried: under `Ingredients/Grid Ingredients/Log` three widgets, `Construction __border`
     (sprite `Construction_Item_Border`, 98x98), `Construction __icon` (UITexture `Log`, 100x100),
     `Construction __label` (`0/93`). Border and icon red 0.721, 0.138, 0.138, 1; label white. Also
     `Ingredients/Grid Functions/DestroyIcon` (sprite `W_X`) with key C.
   - Two logs carried: border and icon white with alpha 0.745, and
     `Ingredients/Construction AddBuildingIngredientIcon` comes on: key E and the yellow
     `Sprite SideIconDownArrow`.
   - One log in: the label reads `1/93`, nothing else changes. Logs dropped: red again, E gone.
   - Walking backwards: up at 6.7, 8.8 and 10.8 m from the trigger's origin, off at 12.9 m, from one reading
     to the next. Turning round and walking off: off at the first reading. No fade was seen (readings 0.5 s
     or more apart).
3. **Three kinds** (Shelter): `Log`, `Stick`, `Rock` side by side, each its own object with the same three
   widgets, 0/7, 0/7, 0/6. **Two blueprints in reach: not seen** (`TrapSimple` could not be made by the call).
4. **Damaged log holder, no hammer:** `HudGui.RepairMissingToolIcon` =
   `ICONS/IconsAndText/Contextual - Anytime/RepairMissingToolIcon_new`, one widget `IconFilter/Icon`
   (sprite `Repair_Tool_Missing`, 100x100), no key. Damage was set by hand (`Hp` 50 and its repair trigger).
   **Not seen: repair with the hammer, a trap to reset, the holder's own add / take icon** (with a log in
   hand near it only `HudGui.DropButton`, `.../Held/DropIcon_new`, key G, was up). Their objects, read while off:
   - `RepairIcon` `ICONS/IconsAndText/Held/RepairIcon`, `RepairLogIcon` `.../Held/RepairLogIcon` (both
     `RoundStepProgressBarWidget`), `RepairActionIcon` `.../Held/RepairIcon/ActionIconSprite`.
   - `TrapReArmIngredientsFollow` `~/AlwaysOnHud/Buildings/TrapsReArmIngredients` (a `UiFollowTarget`), its
     one kind `TrapReArmIngredients` in `Grid Ingredients/Stick`.
5. **Topmost object:** the one above. In `HudGui`: `BuildingIngredientsFollow` (the root),
   `BuildingIngredientsGrid` (`Grid Ingredients`), `_buildingIngredients[]` (20 kinds: `_itemId`, `_iconGo`,
   `_iconTexture`, `_label`, `_border`; the log is [9], id 78), `DestroyIcon`, `AddBuildingIngredientIcon`,
   `ToggleVariationIcon` (in `Grid Functions`). **Every kind is there all the time**, off until needed
   (`tree-ingredients.txt`). `CantPlaceIcon` is elsewhere: `.../Contextual - Anytime/CantPlaceIcon_new`.
6. **Follows:** yes, by the `UiFollowTarget` on the root: `_target` = `<blueprint>/Trigger/UiFollowTarget`,
   an empty the game makes, `_inHud` false, `_minDepth` 1, `_maxDepth` 3. Turning 15 -> 25 -> 40 degrees moved it
   from viewport x 0.546 to 0.500 to 0.430 (`ActionIconCams`). **Camera:** `ActionIconCams` off: the count and all keys are
   gone; `GuiCamC` off: they stay, the dial and the lines bottom left go. Both have mask 256; `GuiCamC` is
   orthographic, so a place worked out with it is wrong for these.
   - **On is not the same as seen.** With the target behind the player the root stays on, its widgets say
     visible, and the follow puts it behind the camera; in one reading it was far off the left edge.
   - `SetUpIcons` picks the target's place from where the player stands and looks, so it is not a fixed point
     of the building: it was at (647, -676), (648, -680) and (660.5, -670.5) for one cabin.
7. **Keys:** each is `ICONS/LabelAction(Clone)`, a pooled `UiFollowTarget2`, `_inHud` true. `_target`:
   - E, place (`Build`): `PlaceIcon_new/ActionIconSprite`; R (`Rotate`): `RotateIcon_new/ActionIconSprite`
   - C, remove (`Craft`): `Ingredients/Grid Functions/DestroyIcon/Construction ActionIcon`
   - E, add: below `Ingredients/Construction AddBuildingIngredientIcon`; the exact child was not written down
   - **A hold fills C:** its `SpriteFill` (`Circle_Hold_Progress`, Filled) read 0.07 and 0.40 with C down, 0
     after. Its `SpriteBackground` ring is there all the time. E has no ring here: one press puts one log in.
8. **Number of widgets** below `ToggleableHud`: 632 to 659 in all, 24 to 51 active (it grows with the lines
   bottom left). Below `GuiCamC`'s object 1633 to 1678. Listing the active ones, mean of 200: `Ingredients`
   (5 up) 0.0003 ms, `ToggleableHud` (37 up) 0.0017 ms.
9. **IL, `Craft_Structure`:**
   - `GrabEnter`: no `HudGui` itself; `SetUpIcons`, which sets `BuildingIngredientsFollow._target` and calls
     `BuildingIngredientsGrid.Reposition`.
   - `GrabExit`: `AllOff(bool)`, which switches off `AddBuildingIngredientIcon`, `DestroyIcon`,
     `ToggleVariationIcon`, `CantPlaceIcon` and the object of `BuildingIngredientsFollow`.
   - `Update`: `CheckText` (labels, `_iconGo` on / off, `repositionNow`, the root on), `CheckNeeded`, then
     `DestroyIcon` on, `ToggleVariationIcon` on if `_swapTo`, `CantPlaceIcon` when locked, per kind
     `SetMissingIngredientColor` / `SetAvailableIngredientColor`, and `AddBuildingIngredientIcon` on, moved
     beside that kind's `_iconGo`, or off.

## Also seen
A placed blueprint adds lines bottom left (`GATHER LOGS 0/93`). They are **made when needed**:
`~/ToggleableHud/Tutorials/Grid (MUST BE OFF BY DEFAULT)/30 BuildMissionWidget(Clone)001`, drawn by `GuiCamC`.
They read 2/93 with two logs carried, 1/92 after one went in: carried / still needed. Whether a replay shows them was not tried.

## State at the end
Game closed. Copy 2's released plugin, patcher, config and spots put back and compared equal, no run added, Slot 4
unchanged, lock game-2 free. The game's real window size reads 2560x1664; nothing was written to the registry.
denis's install was not started or changed. `runner.txt` was not opened by me. Kept: `C:\ForestCopies\t46`.
