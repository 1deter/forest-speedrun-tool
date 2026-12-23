# PC tester-2, 2026-12-22 from 23:33 UTC

Game copy 2, Slot 4, 1920x1080 windowed, Dev build of 45c5a6e9. Follows `pc-2026-12-22zt-tester2`.

| What (`tasks/notes/T-1210.md`) | Result |
|---|---|
| Step 12a, two different drawings | PASS (`drawings.jpg`) |
| Step 12b, map in a cave, watcher's hands empty | PASS |
| Step 12b, watcher's own map in the hand as WATCH begins | **FAIL**: no map, no hand |
| Step 12c, camcorder: film, end, rewind, film again, put away | PASS when played (`camcorder.jpg`) |

## The map, one run watched four times (`map-four-watches.jpg`)
Upper row: the watcher just before WATCH. Lower row: the replay at 2.53 s, where the run has the map out (`map-cave-run.jpg`, left). Each time the same state restored first.
1. Hands empty: map and hand shown.
2. Own map taken out (`Inventory.Equip 169`): neither map nor hand.
3. Own map out, then `Inventory.StashLeftHand`: that does not put the map away, so the same as 2.
4. Hands empty again: shown.

Log in both cases: `Held things: 0 of 0 animated, 1 changes of the map, 0 of the film.` `IsLeftHandEmpty` says True also with the map out. The watcher's own map is there again after leaving.

## Camcorder
Tape 269. Upper row the run, lower row the replay played at x1, same moments within 0.05 s: lid, film, its end at about 13 s, the rewind picture, the film again, put away. Jumped to while paused, the film shows a still picture, its first one and not the one of that second.

## The map: what the copy holds (`arms_empty.txt`, `arms_own.txt`, `arms_own2.txt`; pictures `arms.jpg`)
Read at 2.53 s of the same run. The map hangs under **rightHandHeld**, not leftHandHeld; in the copy too.
1. Copy's `CaveMapHeld`: empty hands `activeSelf` True; own map in hand **False**. Place, turn and scale are the same in both (0.101, 0.397, 0.143; scale 1), every parent is on, scale 1.
2. The arm (`char_arms_GEO1`) is enabled, on layer 18 and drawn in both. So the hand is there and only dark: the map's own lamp (`BookLight`) is off with it. By day both hands were seen (notes zs).
3. Live model: own map in hand `player/player_BASE/.../rightHandHeld/CaveMapHeld`, empty hands `CaveMapHeld` at the scene root. It has a `FakeParent`. No second child of that name.
4. Own map in hand, WATCH, leave, WATCH again: still missing.

**Cause, from the code and one live read (no fix tried):** items 169 and 196 share the one held model `CaveMapHeld` (`InventoryItemView._held`). With the map in the hand it is under player_BASE, so `ArmsReplica.MapHeld` enters the same copy under both ids. `SetHeld` then switches it on for 169 and off again for 196. With empty hands `CopyHeld` makes it only for the id the run used.
The other held models with a FakeParent that several items share: `GenericMeatHeld` (123, 181) and `CodHeld` (127, 144, 49, 37, 31, 54, 109). By the same code meat or fish in the watcher's hand should go missing too (not tried). `CamTape_held` (six tapes) and `AmmoPos` (231, 307) are shared without a FakeParent, so always in player_BASE: they may never show in a replay (not tried).

## Handover
Next on 45c5a6e9: 12d (bow drawn, held, shot; flare gun or flintlock reloaded); a run with a fight and an unfinished wall with T-1222's lists; 11, 13, 14; the rest of step 8. In 12c not done: ESC in the middle of the film, 20 s with no tape and the Perf figures.

- **Steam was not running on this PC.** The game then reads `...\LocalLow\SKS\TheForest\0\SinglePlayer`, finds no slot and starts a new game in the plane. I copied Slot4 there from `76561197966559397\SinglePlayer`, that loads normally; my copy is removed again.
- Tools `C:\ForestCopies\t42\tools` (checkout intelligent-merkle-90fde4), last probe number 712, originals `t42\keep\start42`, runs and states `t42\made42\b`. Start: `dll.py 45c5a6e9`, `spots0.py`, `cfgset.py dead`, `mcp.py game action=launch`, `up.py` (slot, probe, items).
- `pw.py <tag> <t0> <k,k,..> <state>` plays a run at x1 and takes the run's moments (a picture costs 1 s of the clock, allowed for). `ab12.py`, `arms.py`: the map. `e12.py`: camcorder; `press Rotate` rewinds only after the film has ended.
- New in the probe: `~Q Do <type> <i> <method> <args|->`, `~Q RendsOf <type> <i> <parents up> <file>`, `~Q RendsNamed <name part> <file>`, `~Q GhostClear` (the lists T-1222 asks for, not run yet), `~Q Arms <item> <file>`, `~Q Shared`.
- The scene has a helper object of an inventory view's type at index 0; the real one is index 1.

State: game closed, lock game-2 free, plugins, patchers, config, spots and runs of copy 2 put back and compared, checkout unbound. Slot 4 not saved to. `runner.txt` not touched. No game ran and no lock was held at the end, so the window size values are back at 2560x1664.
