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
