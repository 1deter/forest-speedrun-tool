# PC tester "tester-1", 2026-12-24 13:55 to 14:20 UTC: v0.24.506, gates 3 and 1

0e6a4fc17, Dev build (calls itself v0.24.505), main install, exe start, saves folder 0 (`SaveSlotUtils.GetUserPath` ends in `/0/`, build id 12345678), borrowed save in Slot1, 1920x1080. T-2099.md's numbers. Goes on from pc-2026-12-24-tester-1dj.

| Gate | State |
|---|---|
| 3, T-2296 steps 1 to 4, 7 | **PASS** on food, count, age, bag; the place of a piece put on anew is 0.28 m too low (below) |
| 1, `e2e.py` whole | **PASS** 7/7 on 0e6a4fc17 and 7/7 on cce96caf0 (without T-2331, what ships) |
| 1, `launch` + `runmode`, run file alone | **PASS** 2/2 on cce96caf0 |

Gate 1's logs: `Replay fires: watching what burns (4 hook(s))`, no FoodKeeper warning. Two known lines: one `Steamworks is not initialized` exception a suite (exe start), and with the run file alone `Screen effects: not found` on the way out to the title (I-0850).

## Gate 3
A raw `Cooking_GenericMeat` on an own lit fire at (650, 95.05, -693), captured at age 3.853 s, 4 pieces of meat (item 123) in the bag. "a+b" = the age set plus the time since.

| Step | After RESTART |
|---|---|
| 1, five times, 5 s apart | 3.85+0.4 s, the same `#id`, both calls to come, five log lines `1 as old, 0 put on anew, 0 taken off` |
| 2, cooked | raw, 3.85+0.34 s, one piece, `1 put on anew, 1 taken off`; cooked when read at age 27.9 s (the moment itself not timed) |
| 3, burnt (99 s) | the same as 2 |
| 4, eaten | back, raw, 3.85+0.34 s |
| 4, a second piece put on, bag 3 | the first only (`2 taken off`), bag 4 |
| 7, Full load, bag 2 before it | one piece, 3.85+0.6 s, bag 4 |

Not real input in 4: the bridge called `PlayerStats.AteFreshMeat` and destroyed the piece (how `EatCooked` ends it, IL), took one meat from the bag and put the second piece on through `SpawnFoodPrefab`.

**A state from before a load** (game closed and started, slot 1 loaded, then RESTART): the normal case for a player, a spot used on a later day. Three RESTARTs, one after cooked, one after eaten, one with the bag at 2: each time the right food, one piece, 3.85+0.35 s, bag 4. `put on anew` each time, as the last session saw: no fault by itself.
The last session's "no log line after some RESTARTs" was the reader: BepInEx writes the file every 2 s. All lines are there.

**Fault: the place.** Captured y 93.53; put on anew it lies at 93.254 and is turned otherwise (348, 271 against 13, 264), after RESTART and Full load alike. It stays visible, between the logs; it does not sink further each time.
Cause (IL): `Make` sets place and turn right after the spawn, before `Cook.Start`, which casts down from there and moves the piece again. The piece is then over `FireFood.Same` (0.05 m) away, so a still raw one is also taken off and made anew at every later RESTART.
Likely fix, not tried: set place and turn after `Start`, where `SetAge` runs. Then step 1's `1 as old` should hold for it too. Does not hold v0.24.506 (coordinator); goes to v0.24.508.

## Tools
Scratchpad `088443284984`: `t2/tools/food1.py setup` (captures under a new name each time), `food2.py 1|2|3`, `food4.py 4`, `food7.py full|old|fresh`, `food8.py` (bag, place), `pic.py <name>` (looks down 62 degrees: switch off the camera's `SimpleMouseRotator`, set the angle, shot).
E2e on a local site: `lsite.py <checkout> 5085`, `tc.sh http://127.0.0.1:5085`, `E2E_SITE`, `E2E_TOKFILE`, `e2e.sh`.

## End
Main game closed, local site stopped. v0.24.505's release files, config, patchers, `steam_appid.txt` and runner.txt compared equal to the start, borrowed save out, the real registry unchanged (2560x1664), Steam running, my locks free. Nothing sent to speedrun.com or the live site; my spot, savestates and held problem reports removed.
Saves equal too, but for `0\\SinglePlayer\\Slot5`: saved over while tester-2's game was up; their scripts use slot 5, mine only slot 1.
Next: nothing left of gates 1 and 3; waiting for the commit to tag.
