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
