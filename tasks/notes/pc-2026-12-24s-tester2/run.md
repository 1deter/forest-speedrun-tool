# PC tester-2, 2026-12-24 13:50 UTC on: copy 2, 0e6a4fc17 (Dev build, calls itself v0.24.505)

Folder 0 (slot list says ANONYMOUS), slot 5, sends off, keys empty, `RecordActors = true`. Files `C:\ForestCopies\t70` (tools from t69).

## Item 11, step 0: FAIL, T-2331 comes out

`tools/an1.py`, `an2.py`, read by `anr.py`: a fixed free camera at 690,110,-693, twelve live land animals asked for around the watcher's body (some calls gave none), one sample a second.

| Behind the body (samples behind) | Hidden (WATCH e2e-hitC, 60 s) | Control (WATCH e2e-burnB, not touched, 60 s) |
|---|---|---|
| boars, animator off | 44 of 48, 48 of 52 | 0 of 53, 0 of 61, 0 of 21 |
| squirrels | 57 of 57 | 2 of 49, 0 of 44 |
| raccoons | 54 of 54 | 18 of 61, 17 of 42 (only while out of the camera's view) |
| deer | 57 of 57 | 25 of 56 (the same) |

In one replay, 10 s hidden and then 10 s with only the hiding stopped: squirrels and a boar that stood still moved again.
Cause, from the game's code: `animalAI.Update` switches the animator off when the animal's renderer is not visible, it is over 10 m away and more than 90 degrees off the player's facing; crocodiles are exempt.
In front of the body all kept moving; birds too. None seen to vanish because of it. Geese not tested (`newGooseAi` reads the same flag).

Coordinator, 14:00 UTC: T-2331 comes out; steps 1 to 4 of item 11 are not run.

## Also seen
The first start's log says `Replay fires: watching what burns (4 hook(s)).` and names nothing as not found; no `FoodKeeper` line. That is the start half of item 2 and step 1 of `T-2292.md`; the half after the first replay was not read.

## Not begun
Item 6 (T-2292 2, 3, 7), item 5 (T-2311 1, 2, 3, 5), item 7 (T-2253 1 to 4), item 8 (T-2295, step 6), T-2293, T-2294, item 9 (seams, on the coordinator's new commit if it is there); then T-2310 2 and 4, T-2153 3's rest and 8.

## To go on (tools in `C:\ForestCopies\t70\tools`, they name the checkout beautiful-chatelet-d43fa9)
1. In a new checkout: `game-copy.py use C:\ForestCopies\2 --slot 5`, then `e2e.ensure_cli()` once (without it every bridge call says the file was not found; `build-mcp.py` does not make that copy), replace the checkout's name in `tools\*.py` and `old\*.py`, take the lock `game-2`.
2. Copy 2 holds the Dev build of 0e6a4fc17. `rel.py` starts the game (15 s), `sl.py` shows the slot list (ANONYMOUS?), then `e2e.load_slot(t,5); dll(); cheat()` from `z.py`.
3. **`go(x,z,0)` of `z.py` holds the player there for good**; `go <spot>` of the bridge then does nothing. Use a speed above 0.
4. Burning plants: `bur.py`, `bdl()` loads the probe `Bu1` (built, `Near` tried; `Burn`, `Cut`, `Rec` not tried yet). `Near` at 650,-693 found four green bushes, a sapling and an aloe:
   bushes at 650.4,-699.2; 658.1,-697.7; 667.7,-691.5; 635.3,-681.4; sapling 674.1,-704.4; aloe 653.7,-720.0. No tree among them within 45 m.
   Live reads of a green bush: `FireDamage`, `MyFuel` 15, `FuelSeconds` 8, `SpreadInterval` 2, 2 points, `DestroyWhenComplete` true, `MyBurnt` GreenBushCut, not a structure, no additional materials, flame prefab `Fire`, its renderer on the same object.
   `Rec` writes each plant's darkness, each flame and the pieces, in the run and in WATCH, to compare the two.
5. A run is begun and ended as in `fa.py` (`begin`, `finish`); its `rec2` is run B of T-2311 (doused and killed, lit again after 5 s, a creepy); a singed one that lives has to be added. The probe `Fp4` it needs is in `C:\ForestCopies\t69\probe\out`, not copied to t70.
6. Unpacked runs of the last day with their animals: `C:\ForestCopies\t70\un`.

## State
Game closed, lock game-2 free, slot 5 equal to `C:\ForestCopies\saves-backup-t70-start`, config as at the start but for the version in its first line (`t70\config-start`), window size in the registry 2560x1664 (tester-1's game was running and may write its own when it closes), Steam running, no server started.
