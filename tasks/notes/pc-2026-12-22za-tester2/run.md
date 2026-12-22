# PC tester-2, 2026-12-22 from 09:38 UTC

## Handover (stopped at the session's context cap)
Unfinished, in this order (new heads from the coordinator first):
1. **T-1139, two of three restarts:** `setup.py on` (game closed), launch, `ldr.py 211`; change 202 to that number in `ld1.py` and `ld2.py`, then `ld2.py r2 0.1 s-16a000000001`, `ld2.py r3 3 s-16a000000001`. Look at the `E` shots: is the loading screen gone? Only r1 (1 s) is done, it went.
2. **T-1017:** `t1017.py` (about 40 s, game closed, lock taken; it ends only the processes it starts). Never run.
3. **T-1048:** `t1048.py` at t16 surf (makes a new best by teleport). Never run.
4. **T-1055:** `RD<n>So Names`, then `RD<n>So All <field,...>`, writes `out/sounds.txt`. Never run; candidates in `pc-2026-12-22x-tester2/run.md`, item 3.
5. **Skinny test:** `skinny.py <n> cap,restore <x> <z> <y>`, same notes, item 2.
6. PR 119: a thrown cannibal was not reached.

State: game closed, lock game-2 free, the copy's config put back from the start's backup, my spots and start states out, uploads off, speedrun.com key empty. The copy has 269c99c1's Dev build. My runs are still in the copy's `runs`; the "best" of t16 surf is 12.583 s. Saves backup: `C:\ForestCopies\saves-backup-t24-start`. Checkout sleepy-shtern-3093bc is bound to the copy: `game-copy.py off` there, then `use C:\ForestCopies\2 --slot 4` in the new one.
Tools: `C:\ForestCopies\t24\tools`, probe `t24\rprobe\R.cs` (last number 210). Copy the folder and change the paths (`mcp.py`, `ldr.py`, `push.sh`). New: `hopf.py`, `hop.py`, `hopc.py`, `around.py`, probe classes `Sl` (slow frames), `Bg` (a replay's first frames).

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

## PR 119 at 269c99c1 (main already in it; both DLLs carry `269c99c1`), new recordings, uneven frames made on purpose
Five recordings of about 20 s at t16 surf, god mode, each WATCHed and logged; copy against the live path at the same run time (`hop.py`; a hop = the copy's place error changes by over 20 cm in one frame). Full lists: `pr119-hops.txt`. Frames 4 to 6 ms, with one of about 26 ms a second (hf2, ha2), or about 45 ms a second and 75 ms every 3 s (hf1, ha1, hb1). My own list of live animals made further frames of 105 to 190 ms (animal runs and a few others).
1. **Cannibals at a steady run: PASS, no hop at the 26 ms frame a second.** Middle error under 0.12 m for 99 % of the looks (the creepy 0.17 to 0.34). The old head's two recordings: up to 1.0 m on the cannibals and 2.2 m on the creepy, up to 11 hops per enemy.
   - **Still hops, 0.3 to 0.95 m, when the speed changes within about 0.1 s, or at a frame of 45 ms or more.** Male 0.91 m (19 to 4 m/s, 47 ms frame), male 0.59 m (20 to 5 m/s, NO slow frame), female 0.42 m, creepy 0.95 m (75 to 96 ms frame, speed about the same) and 0.84 m (75 ms), 0.57 m (2 to 7 m/s, no slow frame). Seen in the numbers of the last: the copy keeps its old speed for up to 0.15 s, then makes the whole difference in one frame. The first kind is the known leap, though 0.95 m is a little over the 0.9 named.
2. **Deer and rabbits: FAIL, both hop, cannibals at a steady run do not.** Also with NO slow frame and at an even speed: deer 0.43 to 0.54 m at 18 m/s, rabbit 0.35 to 0.49 m at 15 to 16 m/s; at a 26 ms frame up to 1.19 m (deer) and 0.95 m (rabbit); up to 2.3 m at the 105 to 190 ms frames of my probe. 13 to 23 hops each in about 3 s of running. More than the 0.36 m expected, but they ran 15 to 18 m/s, not 8. Tortoise and boar standing: none. A tortoise 1.05 m, only at a 105 to 190 ms frame.
   - Spawned by the probe through the game's own pool, 9 m away. Old head NOT compared for animals.
   - **Thrown / ragdolled cannibal: NOT CHECKED.** `EnemyHealth.Explosion(6)` did not throw them: the male stayed at 0 m/s and was gone from the live list within half a second or so. The killed creepy's own fall showed no hop.
3. **Yes, the replay skips its start: 0.09 to 0.15 s.** Ten replays: the first frame shown is at replay time 0.01 to 0.03 s, the next one comes 0.09 to 0.15 s later at 0.10 to 0.18 s: the clock runs on through the making of the copies (5 to 6 copies).
- **Full e2e on 269c99c1: e2e: PASS - 7/7 journeys passed**
