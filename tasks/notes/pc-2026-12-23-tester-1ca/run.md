# PC tester "tester-1", part 69, 2026-12-23: c8c603312 (Dev), sinkhole restarts, racks and garden in replays

Main install, 1920x1080, started from `TheForest.exe`. Goes on from part 68 (`pc-2026-12-23-tester-1bz`, on claude/project-thread-xsrw7s). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here. The build calls itself v0.24.494 (version not bumped on that commit). Driven over the bridge; the noclip flights and keys of T-1593 step 6 were real input.

## 1. T-1593: PASS, all steps, one thing not proved
S = `zz flat` (650, 95, -693), C = a cave (1281, -70, 608), P = the sinkhole's floor (101, -290, 59), no start states. He was at y 95.05 at every check after S.

| Step | Result |
|---|---|
| 1 | PASS 3 of 3 from about y -160, after 1 and 3 s, log `ground solid again` |
| 2 | PASS. After 1 and 3 s from y 54, 10.8, 2.5, -3.1, -7.7, -19.7; put at y 2; the wall at -221; -342 (under the floor, after a teleport to -150); the floor (-290) reached by falling. Dense near 0: 20 falls from y 30, heights 13.6 to -4.3, looked at after 0.6 and 1.2 s only. The trigger's box is y -1.9 to 2.3 (`SinkHoleEntrance`, read live); 7 restarts were made inside it. Heights are from about one frame before the restart (about 1 m) |
| 3 | PASS: bridge `tp 650 95 -693` from y -154, 1 and 3 s |
| 4 | PASS: P from the surface and from inside: on the floor. Over the rim at (-56, 57): he stood on a rock ledge at y 63.6 until he jumped, then fell to y -280, nothing solid at 0. v0.24.493 was not run beside it. P sets the cave flag, a fall does not |
| 5 | PASS: C from the sinkhole, S from C, S from S; S from S logs no `ground solid again`. Cannibals: NOT PROVED. None stood near S; the 22 in the world were the same objects after two S from S and none jumped, but a cave and back gave the same, so this check cannot tell |
| 6 | PASS: noclip to y -150 and out, landed at (-75, 71.9, 57); into cave C, landed on its floor |
| 7 | PASS for the sea (1268, 39, 700), swum ashore, he stands on the sand. The yacht was not tried |

He never fell, so the IL of `CaveTriggers.OnTriggerExit` / `Update` was not read.

## 2. T-1210 step 18 (T-1583): one FAIL, the rest right with everything still there
Run `kb` (30.5 s) in a saved world with a flare gun on the rack and one aloe in the garden. Hung: flintlock, bow; the flare gun taken; two seeds planted. Watched once, with all still there.

- **FAIL: the bow is not drawn at all** (`bow-missing.jpg`, run above replay, 8.5, 12.4 and 13.8 s). The run file has it at `Bow,2905,BowMat,-965.005,-120.454,363.033,...`: about 1 km from the rack. In the game the bow is a `SkinnedMeshRenderer` (`bow_ANIM_base(Clone)/Bow`). My reading, not proved: the recorder takes the renderer's own transform, and a skinned mesh is drawn from its bones.
- PASS: only the flare gun at first; the flintlock comes and the flare gun goes at the run's moments, in place. After ESC the slots hold the same objects as before WATCH.
- To look at: a small dark dot beside the flintlock in the replay that the run does not show (same picture). Not looked into; the flintlock's model has two parts, `Flint_low` and `GunMesh_01a`.
- Garden: `hung` line there, and pile and aloe are made in the replay, but the piles lie in shade and are too small to compare. Nothing grew (`GardenDirtPile._growthDuration` is 0.5, probably days).
- "not shown on a rack or in a garden" did not appear; "4 rack(s) and garden(s) changed".
- NOT TESTED: the axe (it did not hang: the slot stayed empty, log `Could not find icon for "Axe Plane"`), grown plants, turning and looking, after loading the save, taking the items after ESC.

Members for I-0428, read live on empty racks (what is drawn of a stored item was not read):
- `MultiItemRack` on `ArmorMannequinBuilt(Clone)/Trigger` and `FoodHolderLarge_Built new(Clone)/Trigger` (building types `ArmorMannequin`, `SnackHolder`): `_slots` (`SlotInfo[]`, 12 on the food holder), each `SlotInfo._slotTr`; `_storedItemIds` (`Int32[]`), `_type` (`Consumable` there). IL: `SpawnNonEquipmentItemView` copies an `InventoryItemView` and makes it a child of a given parent.
- `DryingRack` on `DryingRackLiteBuilt(Clone)/Trigger`: `foodItems` (`FoodItem[7]`), `dryingGrid`, `gridChunkSize`, `gridOffset`, `_lastActivePickup`. No `_items` or `_slotTr` there.

## 3. T-1210 step 17 (T-1582): NOT DONE, only (b) seen in part
Run `ka` was recorded but cannot settle it: I stood 4 m off the new gate, so it was not used, and my probe could not jump in this build (`ReplayClock.T` is a property now; the probe is mended, build 721). The replay only played on, so its pictures do not match the run's.
Seen all the same: the old door stood open (72 degrees) at WATCH and was drawn shut at the start; after ESC it was open (60, it swings shut by itself). Log: `5 building(s) of the run still stand here, not drawn before the run built them`.

## Not started
T-1590 "After the second game test". The 40-minute run in bug-hunt-in-game.md was left as asked.

## How to go on
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\294465963771\scratchpad\t\tools` and `..\..\t44\tools`; copy `t` and `t44` without `t44\rprobe\b72*`, replace that id and `sweet-roentgen-b52386`. `..\..\bak` = the v0.24.494 starting copy. Build the Dev plugin, `tools/BridgeMcp`, `tools/ILScan`, `tools/RunUnpack`.
- Order: lock, `reset.sh`, `setup.sh`, `zzspots.py`, `rm.sh prac`, `t44\tools\up.py 721`, then `ldr.py 721` by itself: `up.py` did not load the probe.
- **With Steam running the game uses the slots in `76561197966559397`, not `0`.** `t44\keep\slot1-1ca` is my save with the old door, gate, rack with the gun, garden with one aloe, armour stand, food holder, drying rack, noose and a log holder blueprint: copy it over Slot 1 there (after a backup).
- `ka.py` (step 17, place at the gate mended, blueprint last, not run since), `wka.py w`, `kb.py` (step 18), `wkb.py w`, `relo.sh` (title and back, 25 s), then `wka.py v` and `wkb.py v`. `ka.py` calls `~Bu Build`, which finishes every blueprint near, the old log holder too.
- `dn()` looks down and stays so for the rest of the run. Raise the garden's light or take another place; a short `_growthDuration` set live may make the plants grow.

## End
Game closed, lock free. v0.24.494 (its release files) on the main install; config, plugins, patchers, log, saves and runner.txt equal my starting copy. Real registry: all 94 values as before, 2560x1664 windowed; nothing imported. Uploads were off, the site address dead, the speedrun.com key empty. Tokens: never printed.
