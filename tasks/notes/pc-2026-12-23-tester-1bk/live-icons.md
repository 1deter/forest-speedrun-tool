# T-1520: how the three missing building icons are drawn (live read, 2026-12-23)

Build b943a754 (Dev), main install, Slot 1, 1920x1080, spot `zzb1`. Buildings finished by `Craft_Structure.Build`.
Probe `probe-R.cs.txt` (probe-uw.cs plus: children of a HudGui field, renderers near, a camera on / off).
Full lists in `live/` (h = holder, s = shelter, r = repair). `~` = `HudGui/HUD_Ngui/Camera_HUD`,
`ICONS` = `~/AlwaysOnHud/ActionIconCamera/ActionIcons/IconHolder`.

## Short
| Icon | What it is | Why the run has none |
|---|---|---|
| Log holder | UIWidgets under `~/AlwaysOnHud/Buildings/LogHolderWidget` | that object is below none of UiWatch's roots (cards 7, 8 and 9 are `Ingredients`, `TrapsReArmIngredients`, `IconsAndText`) |
| Repair ring | two UISprites `Sprite(Clone)` under `ICONS/IconsAndText/Held/RepairIcon`, made while playing | UiWatch lists a card's pieces once per HUD (`List` / `CardOf`); these are made later |
| Shelter picture | NOT a UIWidget: a MeshRenderer in the building, `LeafHutBuilt(Clone)/ShelterTrigger/BillBoardSave` | nothing in the HUD to read; the run has only its key (`q` line `Save`) |

The first two reasons are from the code and the run's lines, not tried with a fix.

## 1. Log holder (h1.txt: a log in the hand; h0.txt: same place, none)
Only in h1:
- `LogHolderWidget`: UIWidget 100x100, itself a `UiFollowTarget`: target `LogHolderBuilt(Clone)/Trigger/TakeIcon`, `_inHud` false, minDepth 1.45, maxDepth Infinity.
- `.../ActionIconSprite Craft/LogIcon`: UITexture `Log`, 90x90, white. `.../LogIcon/ArrowDown`: UISprite `Arrow_Down`, 48x48, 1,0.815,0.164.
- `.../ActionIconSprite Craft/Texture`: `c_button`, 75x80, component off (not drawn).
- Key V: `ICONS/LabelAction(Clone)`, ICON action `Craft`, target `.../LogHolderWidget/ActionIconSprite Craft`, `_inHud` True; `bg` `c_button` 26x26, Label `V`.
- 4 m further back (h2) all of it is still up. Off: seen only with no log in the hand (h0); a distance where it goes off with a log was not read.
- `ActionIconCams` off: gone. `GuiCamC` off: stays.
- Not seen: the take side (a holder with logs in it).

## 2. Shelter (s0.txt near, s1.txt 4.4 m further back, near_s0.txt / near_s1.txt)
- HUD near: two `ICONS/LabelActionBig(Clone)`: action `Save`, `V`, target `.../ShelterTrigger/BillBoardSave`; action `RestKey`, `Z`, target `.../BillBoardSleep`; both `_inHud` False (each `c_button` 39x39, ring 96x96, `Arrow_Up` 30x30).
- The picture (a white disk) stays with `ActionIconCams` off and with `GuiCamC` off; the keys go with `ActionIconCams`.
- Two active renderers near, both absent from the list further back:
  `BillBoardSave` at 620.12, 95.43, -701.69 and `BillBoardSleep` at 620.74, 95.36, -701.71. Each: MeshRenderer + MeshFilter + `SheenBillboard`, material of the same name, layer Default, bounds about 1.1 m. The mesh has an empty name.
- Only the disk was seen in the picture. The sleep one is in the list and visible to a camera; whether the hut's sticks hide it was not checked.
- No GUITexture was listed at all.

## 3. Repair ring (r0 no hammer, r1 hammer, r2 0.25 s after a click, r3 5.4 m further back)
- r1: `RepairIcon/Sprite(Clone)` twice: `white_circle`, Filled, fill 0.475, 68x68, colour 1,1,1,0.137 (r2 the same: that click changed nothing; the yellow the last tester saw was not caught).
- `RepairIcon/Icon`: `Repair_Tool`, 68x68, on, visible, alpha 1, yet no hammer picture is on the screen (ring-crop.jpg). Why was not looked into. This one IS in the last run (`us|29`).
- `RepairIcon/ActionIconSprite`: `Mouse_L`, component off. Mouse picture: `ICONS/SpriteAction(Clone)`, action `Fire1`, target that object, `_inHud` True.
- `ActionIconCams` off: ring and mouse gone. `GuiCamC` off: both stay.
- Children of `RepairIcon`, with the hammer (kfull_RepairIcon.txt): `Icon`, `ActionIconSprite`, `Prefabs` (off) / `Sprite` (`white_circle`, the original), `Sprite(Clone)`, `Sprite(Clone)`; pooled 0, shown 2.
- Before: that listing was cut off by the bridge after `Icon`; its length was 398 characters before and without the hammer, 535 with it. `RepairLogIcon`, never used in this launch, has only `Icon`, `ActionIconSprite`, `Prefabs/Sprite` and no clone (kfull_RepairLogIcon.txt). IL says the same: made on first use.
- After walking off the length is 540 with the root off, so the clones are probably kept (that text was cut too).

## 4. IL
- `LogHolder.GrabEnter`: only `Inventory.DontShowDrop = true` and `enabled = true`. `LogHolder.Update`: `HudGui.HolderWidgets[2].Show(take, add, LogHolder.TakeIcon.transform)`. `take` = `Logs > 0` and fewer than 2 carried, `add` = `Logs < 7` and at least one carried. `GrabExit` and `OnDisable` read `HolderWidgets` too.
- `HolderWidgets` is also used by `ItemHolder`, `MultiHolder` and `RabbitCage`: not looked at live.
- `ItemDualActionWidget`: `_follow` (UiFollowTarget), `_takeActionIcon`, `_craftActionIcon`, two tweeners.
- `ShelterTrigger.GrabEnter`: own `SleepIcon.SetActive(true)`, or, when sleeping is not allowed yet, `HudGui.SleepDelayIcon` on with `_target` = `SleepIcon`; own `SaveIcon.SetActive(true)`; `enabled = true`. The exact branches were not worked through.
- `ShelterTrigger.Update`: `SleepIcon`, `HudGui.SleepDelayIcon`, `HudGui.MpSleepLabel` on and off. `SaveIcon` is not touched there. That `SaveIcon` / `SleepIcon` are the two BillBoards is inferred from the names and targets, not read.
- `RoundStepProgressBarWidget.Show(step, max, canAdd)`: takes sprites from `_pooledStepSprites`, else `Instantiate(_stepSprite)` parented to itself (`GetStepSprite`); per sprite sets `localEulerAngles`, `fillAmount`, and `_filledColor` or `_clearColor`; `UpdateIconColor` colours `_icon`; root on. `Hide`: root off. `HudGui.RepairIcon` is used by `RepairTool.UpdateSapDisplay` and `GrabExit`.

## 5. The last run's `u*` and `q*` lines (all in run-u-q-lines.txt)
Run `20261223_054258_162.935.run` of part 51. Between 96 and 140 s:
- 97.7 s (holder): **no line at all** from 96 to 104.6 s.
- 104.638 s: pieces 20-22 (key G, `DropHand`). 104.743 s: `q` `RestKey` at 620.740, 96.060, -701.710 and `q` `Save` at 620.120, 96.130, -701.690, i.e. the two keys at the hut; no picture.
- 126.294 s: piece 23 `Repair_Tool_Missing` (100x100). 128.236 s: piece 24 `Left_Mouse_Button` 22x30 and piece 25 `Repair_Tool` 68x68; both end at 137.036 s. No `white_circle` anywhere in the file.
So all three are missing in the recording, not only in the showing.

## Could not read
The ring's yellow state; the holder's take side; the mesh of the billboards (nameless); the full list of `RepairIcon`'s children before first use.
