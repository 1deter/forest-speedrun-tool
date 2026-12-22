# PC tester-2, 2026-12-22 from 09:38 UTC

Game copy 2, Slot 4, bridge and probe only, no keyboard or mouse. Follows `pc-2026-12-22z-tester2`. Uploads off, speedrun.com key empty.

## PR 129 at adc5551c (main 7c61619f already in it)
- Build checked before looking: both deployed DLLs are byte for byte this checkout's Dev build and carry `adc5551c`.
- **Views > REPLAY, FIRST PERSON, 1920x1080: PASS.** Whole hand and whole lighter in the frame, clear of the left edge; only the forearm runs out, at the bottom left. Same at opacity 100 and 50, hand solid at 50 (meant). CHASE, TOP, FREE: figure, line, markers and houses in the frame. `pr129-first-person.jpg`, `pr129-previews.jpg` (top 100, bottom 50; chase, top, first person, free).
- **e2e --smoke: PASS, 2 of 2** (slot, config values and git unchanged).

## PR 131 (T-1081) at a47cee25 (main 7c61619f already in it; both DLLs carry `a47cee25`)
"Water" = the open sea at (1326, 38, -2) with the game's cave flag set. The spots were savestates restored in place. God mode off in A and B, on in C and D.
- **A: PASS.** Five Quick loads with it on: at 0.5 and 3 s model on, UseRebreather and RebreatherIsEquipped True, AmountOf(143, false) 1 as at the capture. CurrentRebreatherAir 297.5 at the capture, 295.9 to 296.0 at 0.5 s, 293.3 to 293.4 at 3 s. CurrentLungAir 25 throughout. Five of five log lines: `worn, its effect given again: item 143`.
- **B: PASS.** Taken off on land, Quick load: on, both flags True, air 295.8 then 293.3. `pr131-a-b.jpg`: load 1, load 5 | taken off, back on (that last shot is blurred over the whole view; why was not looked at).
- **C: PASS.** Warm suit (299) worn at the capture, five Quick loads: ColdArmor 1, Armor 0, ArmorVis 0, one `Warmsuit` in CurrentArmorTypes, CurrentArmorHP all 0, model on, the same each time; without the suit ColdArmor 0. `PlayerStats` has no `Warmsuit` / `ColdArmorVis` field.
- **D: PASS.** Saved on land without it, axe and lit lighter in hand, then worn: at 0.5, 3 and 5 s off, slot empty, UseRebreather False, amount 1, `_lighterFlame` active; `pr131-d.jpg` (at the capture, worn | 0.5 s, 5 s), flame seen close up (`pr131-flame.jpg`: capture, 0.5 s, 5 s). Equipping the lighter (48) lights it by itself; `LightLighter` does not exist (`LighterControler.TurnLighterOn`).
- **e2e --smoke: PASS, 2 of 2.** Full suite not run.

## T-1140 (read on a47cee25's build): NO, opening the inventory does not write `_equipmentSlotsPrevious`
- Live, axe equipped, then lighter and spear: `_equipmentSlots` [spear, lighter], `_equipmentSlotsPrevious` [axe, none]. The game's own `ToggleInventory`: the same frame, 1.5 s open, closing and 2 s after, twice over, both arrays stay exactly that. `_equipmentSlotsPreviousOverride` stays empty.
- So with the inventory open the previous-item memory holds an OLDER item (here the axe), and what the hands held is still in `_equipmentSlots` itself. The spear and lighter are back in the hands after closing (`t1140-inventory.jpg`).
- IL agrees: `PlayerInventory.Open` has no `MemorizeItem` / `HideAllEquiped`; the BOOK does (`Create.OpenBookSequence` calls `HideAllEquiped`). `InventoryItemView.Update` (a click on an item in the bag) memorizes too.

## T-1139 (read on a47cee25's build): the flag is found, the stuck screen was not reproduced
- Plain load, Slot 4 from the title, every frame logged (`ld-plain-r1.txt`): player exists from 6.35 s, `LevelLoadingOperation` null from then on, `FinishGameLoad` True at 13.26 s, `GameLoading.Now` False at 13.35 s, one frame later, when the loading objects (looked for every 0.1 s) are first seen gone. So about 7 s with a player and the screen up, and `GameLoading.Now` is True for all of it, through `FinishGameLoad`.
- The screen's object: `HUD_Ngui/LoadCam` with `LoadingHolder/LOADING` and `LoadingProgress`.
- Restart 1 s after the player exists (screen up): accepted, start state restored in place, the screen went as normal at 12.4 s. **One of three restarts done**; the other two (0.1 s and 3 s) waited for tester-1's timing. `python ld2.py r2 0.1 s-16a000000001`, then `r3 3`.

## Without the game (tester-1 holds `alone`)
- **T-1048, code only:** `RunTimerModule.FinishRun` does, in one call at the finish: list, `Store.Save` (writes the .run at once; skipped silently only for a run with no samples), best, `SelectReference`, then the log line. Nothing waits for the next start. Live check written: `t1048.py`.
- **T-1017, files only:** no documented switch hides Unity 5.6's dialog; the setting sits in `globalgamemanagers` (a game file, not to be changed). Live check written: `t1017.py` (dialog or not with `-screen-*` and `-popupwindow`, and whether BepInEx's log appears while the dialog is open).
