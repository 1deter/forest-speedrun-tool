# PC tester-2, 2026-12-22 from 18:33 UTC

Game copy 2, Slot 4, 1920x1080 windowed. Follows `pc-2026-12-22zn-tester2`. Stopped at the context cap.

| What | Commit | Result |
|---|---|---|
| Installer (T-1280, PR 148), with a stand-in for ModAPI | e50b0dbf | PASS |
| The same with the real ModAPI and UltimateCheatmenu | e50b0dbf | NOT DONE: they are not on this PC (drive G: is gone) |
| Inventory: cursor | 5ec108fd | PASS, the arrow as in the run |
| Inventory: grey cog on the mat | 5ec108fd | FAIL, still missing |
| Inventory: the watcher's house marker | 5ec108fd | FAIL, still drawn over the bag |
| Item card (T-1281) | 5ec108fd | FAIL: no mouse pictures; sits about 5 px low; the rest matches |
| Key hints beside the mat | 5ec108fd | FAIL, none shown |
| The watcher's own bag | 5ec108fd | PASS, 0 of 1708 facts differ during, after ESC, after the real bag |
| Two sticks for certain, heaps, stash, clothing | 5ec108fd | not covered |
| PR 145 steps 8 to 11 | 50b68d4a | not started |

## Installer
- Windows PowerShell 5.1.26100, the script from the pinned address, `FOREST_DIR` = the copy. Twice: "Done.", no yellow line, exit 0, v0.24.441. The first run without practice tools ("n"), the second with ("y").
- `ForestOverlay.Updater.dll` in `patchers` both times (785ccdd6), Defender on, no detection.
- **Stand-in:** Assembly-CSharp.dll rebuilt with Cecil (`standin-modapi.cs`): a reference to BaseModLib, `RemoveItem` renamed to `__RemoveItem__Original`, a new `RemoveItem` whose 3 defaults are dropped, as T-0246 describes ModAPI's own. No mod in it.
- First start after each install: `ModAPI fix: 3 parameter default(s) repaired`, no restart notice, F2 opens the overlay, orange `ModAPI` flag (`installer-first-start.jpg`).
- Control, the same without the updater file: `overlay off until the game is restarted`. So the file is what saves the restart.
- Overlay files deleted: the game starts to the title; the stand-in file is unchanged. The original has 3fcb3958 before and after.
- Not shown: that UltimateCheatmenu itself works beside it.
- At the title the `ModAPI` flag covers part of EXIT TO WINDOWS (v0.24.441).

## Inventory at 5ec108fd (61 s run; run left, replay right in `bag-5ec108fd.jpg`)
- `Replay cards: watching 60 piece(s).`, nothing "not found". `the run recorded 72 state(s) of 26 piece(s), 502 change(s)`. `card 0 with 21 piece(s) ...; card 2 with 2 piece(s) ...; card 3 with 2 piece(s) ..., by ActionIconCamera`. Copy 172 ms, 74 of 74 parts.
- Cards of plane axe, rock, stick, water skin, raw meat, crafted club, soda: name, text, amount, bars, item picture as in the run. Bar SPEED looks a little paler.
- **Mouse pictures:** EQUIP, COMBINE, DRINK stand there without them. In `labels-replay.txt` `Sprite_RightClick` is a plain UIWidget with nothing drawn on it.
- **Mat hints:** REMOVE ALL, EQUIP, REMOVE are in the run and never in the replay. REMOVE ALL is `HudGui/HUD_Ngui/Camera_HUD/ToggleableHud/Inventory/CraftingMatIcons/Container/RemoveAllInfo` (label, `Inventory ActionIcon`, its key under `Inventory/IconHolderInventory/LabelAction(Clone)`), backing `CraftingMatIcons/Texture_Background`. All in `labels.txt` (T-1281 step 7).
- Mat items, club, booze, cloth, feathers: same places. The replay's sun patches differ from the run's (time of day was set the same).
- My script did not do all it says: the "stick" hover hit the rock, so the stick stayed on the mat and **neither craft happened**. The labels in the pictures from 22.9 s on name the plan, not what is seen. Lit cog, made item and upgrade: only at e7ede88e.

### a) The grey cog
`HudGui/HUD_Ngui/Camera_HUD/ToggleableHud/Inventory/CraftingReceipeBacking`: Transform, UISprite `cog`, layer 8 HUD, drawn by `Camera_HUD` (depth 90), at 976,636. A child `Progress` (Transform, UISprite `cog`) at the same place. The bag's own `_targetCogRenderer` and the `CraftingCog` renderer are off then.

### b) The house marker
`LeafHutBuilt(Clone)/LastBuiltLocation`: Transform, **GUITexture**, `TheForest.Buildings.World.OverlayIcon`, layer 8 HUD. Made by `HomeIcon` on `LeafHutBuilt(Clone)/HomeIconTrigger` (`_iconGo`, `_guiTex`). It is no UIWidget and has no renderer: the GUILayer of `Camera_HUD` (depth 90, over the bag copy at depth 20) draws it. `MainCamNew` has the only other GUILayer; its mask lacks layer 8.
Proved: its object off in the replay, the marker is gone (`house-off.jpg`). Switching only `GUITexture.enabled` off does nothing, it is on again a frame later, also with `HomeIcon` off.

### c) Cameras
`cameras-and-cog.txt`, sections `world`, `bag-open`, `replay-bag-up`. In short: world MainCamNew 0, Camera_HUD 90, ActionIconCamera 95. Real bag: MainCamNew is off, `INVENTORY/BackPackVisuals/Camera/Camera` 20 (layer 23), the two HUD ones as before. Replay: MainCamNew 0 stays on, `ForestOverlay_InventoryCamera` 20, Camera_HUD 90, `ForestOverlay_CursorCamera` 90.

## Handover
1. The rest of the inventory: in `bagrec.py` hover the stick away from the rock (`Cur 57 true 0` points at its middle, where the rock lies: put no rock on, or take the rock off first), check with `Bag Items` that two sticks are on, then craft, heaps, stash, clothing.
2. PR 145 steps 8 to 11 on 50b68d4a (build in `t37\dll\50b68d4a`).
3. The real ModAPI, if denis gives the files.

State: game closed, lock game-2 free, plugins (5ec108fd), patchers, Assembly-CSharp.dll, config, spots and runs put back; `runner.txt` not touched. Tools `C:\ForestCopies\t37\tools`, they name the checkout relaxed-jepsen-0bbfcc; the runs are in `made37`; probe number 625.
`boot.py` starts the game and loads Slot 4 (20 s), then `ldr.py <n>`, `spots.py`; `rec.py true` before the start. `win.py` pictures a build without the bridge.
