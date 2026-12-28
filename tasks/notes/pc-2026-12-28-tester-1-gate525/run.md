# The gate of v0.24.525, commit ee21b958c (T-2142.md, session 1). "tester-1", 2026-12-28, 00:22 to 00:55 UTC

Dev build of ee21b958c (calls itself v0.24.524), main install, `alone`, slot 5 of saves folder 0, Steam closed, test settings in first. The slot
list was opened by real clicks before the first load: ANONYMOUS, slot 5 alone. Pictures and `tools/` beside this file.

**Session 1 passed. No fault found in this build.** Round 98 was not played (session at its context cap; it does not block).

| Step | State |
|---|---|
| 1. The values before the first taking, capture A | read, below; A **PASS**, three times |
| 2. T-2634 step 3, the one that decides | **PASS**, 12 of 12 looks |
| 3. A rope, a stick, a stick with sticks full, the log | **PASS** |
| 3. A crate by the axe, one Quick load | **PASS** |
| 4. Round 41 `1m`, 1920x1080 | **PASS** in the second play; the first play's FAIL was the script's, mended here |
| 5. Start and loads against v0.24.524 | **PASS** |
| 6. Round 98 step 2 | not played |

## 1. The values, read before any bottle was taken

Five bottles (item 37) lay within 9 m of 149, -122, -150, all of the pool `Pooling/Pool_Greebles`. **The same for all five:**

- `_disableInsteadOfDestroy` False
- `_poolManagerDespawnCreature` False
- `_poolManagerPool` "creatures"
- `_infinite` False
- `_destroyTarget`: the bottle's own top object, `BoozeSmir(Clone)00N` (the pickup sits on its child `Trigger`), active
- no `UniqueIdentifier` on the pickup, on its top object, on the pool or on `Pooling`
- the top object's Rigidbody and the pickup's are both kinematic: a lying bottle does not roll

Places at that moment: 003 at 149.59, -121.38, -145.06; 004 at 150.23, -122.16, -145.76; 002 at 150.07, -123.45, -147.67; 001 at 149.98, -123.67, -148.58; 005 at
149.88, -123.36, -151.38. The same five values were read again for the bottle that was played, before it was taken: the same.

So by the values ways 1 and 3 of T-2634.md do not fit a bottle never taken before, nor do `_infinite`, an identifier or a missing target.

**The bottles change place.** Between two looks with only teleports and a capture between them (nothing taken) 001, 002 and 004 lay 2.7 to 3.6 m away from where they had been, later 004 and 005
over 10 m away, 003 0.8 m: the pool gives the same objects out again at other places. Name a bottle by its place, never by its number or handle. Standing still, and in two
Quick loads one after the other, none moved.

**Played:** the bottle at 152.58, -122.23, -147.43. Capture, a real E, Quick load, three times: held 1, 2, 1; back at its place, one, "pickups put back 1" each time.

### The fault itself was not seen on v0.24.524

On v0.24.524's Dev build (3501a462b), in a new start, a bottle of the same pool at 153.0, -122.18, -148.66: **back 3 of 3 as well**, the count right. One bottle, one start.

A likely cause of gate524b's finding, not proved: its script captured under one name (`e2e-t91-E`) more than once. A second capture under a taken name is written to `<name>-2.fosave`, and
`restore <name>` loads the **first** (seen here with `e2e-t93-A`, by the log's file names and by where he stood after the load). An old capture's list with bottles that have changed place since gives "pickups put back 0". So
what T-2634 mends is not shown to have been that bottle's fault. It does no harm in anything played here.

## 2. Captures and loads in several orders: PASS

`step3.txt` whole, `bottle-orders.jpg` (left to right, then down). A = bottle there, B = taken, D = there, captured after a load of A.

| Load | A | E | A | B | B | A | E | B | A | B | D | A |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| bottles at the place | 1 | 0 | 1 | 0 | 0 | 1 | 0 | 0 | 1 | 0 | 1 | 1 |
| held | 1 | 2 | 1 | 2 | 2 | 1 | 2 | 2 | 1 | 2 | 1 | 1 |

All as wanted, by place and by eye. No `stay away` line, no `a step beside` line, no error.
After load D 2 bottles were within 12 m, not 5: D was taken where he stood at the bottle, the count is from there. Not looked into further.

## 3. The rest: PASS

- **Rope:** no rope or cash within 250 m of that cave place, so one of Cave 7: held 0, 1, 0, both ropes back in their places.
- **Stick of the surface:** 15, 16, 15, back at its place, one, all others as before.
- **Sticks full (20 of 20):** E, the stick gone and a copy dropped; after the Quick load the stick at its place, no copy. A dropped copy taken and loaded: back once too, rolled 1 to 25 cm.
- **Crate by the axe:** 1 hit, 4 flares, 2 pieces; after the Quick load one crate, whole, same place, no flares, no pieces (`crate-axe.jpg`).
- **The log:** no exception, no `Destroying GameObjects`, no overlay error.

## 4. Round 41 `1m`: PASS (closes T-2635)

`option-lists.jpg`. Under RESOLUTION's list PRESET, EYE ADAPTATION and FIELD OF VIEW are covered whole and V-SYNC below is whole; under WINDOW MODE's list MAX FRAME RATE and WORLD AND DAY BRIGHTNESS are covered whole,
CAVES AND NIGHT BRIGHTNESS below is whole. No row cut in half. The script: 5 rows covered and 4, none cut.

The first play's FAIL (1mf): the script took the game's hidden Fullscreen row's OFF for WINDOW MODE's value and clicked V-SYNC's OFF. Mended in `tests/rounds/41_game_options.py`, played again: 7 pass, 3 look, all right.
That first click left V-SYNC on in the game's settings; it is off again, as found.

## 5. Start and loads: PASS

| | v0.24.525 | v0.24.524 |
|---|---|---|
| start to title, s | 13.9, 14.5, 13.9 | 14.5 |
| the save's first load, s | 11.6, 19.2, 11.1, 10.9 | 10.7 |
| Quick load, ms | 227, 171, 169, 168 | 167, 166, 169, 162 |
| Full load, s | 7.5 | 7.5 |
| timed spot, W then R and W, s | 1.182, 1.184 | 1.184, 1.185 |
| WATCH's longest frame, ms | 150 (the first in that start), 101 | 177 (the first) |

- The 19.2 s came once, in the first start after the rounds; two more starts after it had 11. Its cause is not known.
- WATCH and a real ESC: back at the result panel on both.
- Warnings and errors in the log are the same kinds on both; no `not found` warning that v0.24.524 doesn't have.

## The PC afterwards

v0.24.524's released files and updater, denis's config, spots and saves byte-equal to the start; `runner.txt` lists the live site's line only; window 2560x1664, not full screen, V-SYNC off (read through WMI),
BorderlessWindowed true; game closed, Steam runs, locks free, my copy of the config deleted. Nothing was sent to speedrun.com or the live site.
The Claude app's private copy of the registry says 1920x1080 (my last two starts): the next `play-round.py` may name that as a PROBLEM.
