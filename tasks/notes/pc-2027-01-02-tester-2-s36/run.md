# T-2895, a clean start: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, one start, 13:55 to about 14:25. Dev build of ab1c81862 with the notes of 377e00c95 merged in (3b45e584e; the coming v0.24.560, calls itself v0.24.558).
Pieces in `tools/` (`do.sh <piece>`; `k.py` and `t4.py` are its shared helpers), what they printed in `output.txt`. Needed = `_requiredIngredients`: stick 57, rock 53, log 78, rope 54.
"The words" = `1 standing blueprint(s) kept from being set up twice`.

| Step | Verdict | Seen |
|---|---|---|
| 1, RESTART | PASS | three times 10 sticks, 15 rocks, the same object, one `WallChunkGhost`, the same one. The words at the first only. Finished: no outline left. RESTART: unfinished, 10 and 15, one outline. `step1-restart.jpg` (its first picture looks the wrong way) |
| 1, WATCH | PASS | a run that starts with an unfinished one and finishes it: outline until the finish, then gone, a jump back brings it again; 0 meshes differ from the run at both moments. `step1-watch.jpg`. This is T-2893's step 3 whole |
| 2, Quick load | PASS | twice: 10 and 15, the same object, no new outline; the words at the first only |
| 2, Go, a run, WATCH | PASS | no RESTART before it: the mark still False after Go, True after the WATCH, whose restore line has the words; the same object and outline, and 0/10, 0/15 on the screen after it. `step2-watch.jpg`. Left by the script's own way out, not by the ESC key |
| 3, platform bridge | PASS | two RESTARTs: no error line, 4 logs, the same object, `_initialized` True, the words at the first only. Each log lifted and put in, one by one: 1, 2, 3, finished; walked over from 641 to 655. `step3-bridge.jpg` |
| 4, stairs | PASS | 6 logs, 6 meshes before and after, the same object; finished, no blueprint mesh left. `step4-stairs.jpg` |
| 4, a plain wall | PASS | 5 logs, 5 meshes, the same object; finished. NO words in its restore line, rightly: its `_initialized` is True as soon as it is placed. `step4-wall.jpg` |
| 4, a roof | PASS | 8 logs, 8 meshes, the same object; finished. `step4-roof-zipline.jpg`, upper row |
| 4, zipline | NOT PLAYED | could not be placed as a player does, below |
| 4, floor | NOT PLAYED | it stands finished at once, below |
| 5, the reading | does not grow | floor 7 meshes, wall 5: built, captured, after RESTART 1, 2 and 3. The same objects, the same number of children (1 and 5). `step5-built.jpg` |
| Clean start | PASS | no error line of the plugin; RESTART and a Quick load of a savestate at an ordinary place, he stands there and walks 6.2 m after each. `restart-quick-load.jpg` |
| Sitting 27 | NOT PLAYED | time |

## What went wrong in the pieces, not in the game or the plugin

- **Logs put in by `AddIngredient 0` alone do nothing** (the first two tries at the bridge: it stayed unfinished and he fell between the platforms). A bridge never RESTARTed does the same. He has to carry one: `Inventory.Logs.Lift` before each.
- **Zipline:** the probe's `Aim` puts the two ends but no rope is laid out (`_ziplineRoot` null), and the placing then throws in the game's own `ZiplineArchitect.OnPlaced`, before any load. So that blueprint was half made:
  10 logs, 0 ropes, no meshes. The RESTART set it up (10 logs, 2 ropes, 2 meshes) and its line had no words. That is no reading of a zipline placed by hand.
  Fire1 by the bridge and a real click at the middle of the picture did not fix the first end. The log's only two `NullReferenceException` lines are these two placings.
- **Floor:** placed by the probe and by the Build key, 4 x 4 m and 8 x 8 m, it was finished within 0.2 s (`_wasBuilt` True); it asked for 0 logs in the frame of the placing. Why was not looked for. Its built form is what step 5 used.
- The round's end says the window size was lost: the known line about the app's own copy.

## The PC

Both plugin files of this build are in copy 2. Game closed by the script, Steam running, locks free. Saves kept in `C:/Users/user/Documents/Claude/saves-keep-2027-01-02-s36` and put back: none of the 48 files had changed.
Window size 2560x1664. Spots `e2e-s36-*` and savestates `e2e-s36-quick*`, `e2e-s36-plainq*` are left in copy 2.
