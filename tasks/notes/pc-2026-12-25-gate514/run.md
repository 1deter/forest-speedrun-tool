# The gate of v0.24.514 on the PC, 25 December 2026, first session (tester-1)

Candidate c7526263, Dev build, both files, the game copy, slot 5, 1920x1080. v0.24.513 built from its tag, same copy.
Stopped at the session's size limit. Played: step 12 (most of it) and the first part of step 2 of `T-2510.md`.

## Step 12: PASS on what was played

Axe Plane (80), feathers and sap put on by the game's own crafting cog. RESTART every 3 s or more, read after each.

| | damage | speed | counter | pieces (receiver, held, bag) |
|---|---|---|---|---|
| **v0.24.513**, crafted with 3 | 4.8507 | 6.7986 | - | 3, 3, 3 |
| after RESTART 1 | 4.7075 | 7.085 | - | 6, 6, 6 |
| 2 | 4.5643 | 7.3714 | - | 9 |
| 3 | 4.4211 | 7.6579 | - | 12 |
| 4 | 4.2778 | 7.9443 | - | 15 |
| 5 | 4.1346 | 8.2308 | - | 18 |
| **candidate**, crafted with 2 | 4.9001 | 6.6997 | 2 | 2, 2, 2 |
| after each of RESTART 1 to 5 | 4.9001 | 6.6997 | 2 | 2, 2, 2 |
| Quick load to the plain axe | 5 | 6.5 | none | 0 |
| Quick load to the upgraded one again | 4.9001 | 6.6997 | 2 | 2, 2, 2 |
| Full load, then a RESTART | 4.9001 | 6.6997 | 2 | 2, 2, 2 |
| after leaving a replay | 4.9001 | 6.6997 | 2 | 2, 2, 2 |

`blockStaminaDrain` 10 and `baseWeaponDamage` 5 throughout. Log each time: `1 weapon(s) back to their numbers without upgrades`,
`6 weapon piece(s) of before the load taken off`.
Not as written: the candidate's axe got 2 feathers, not 3 (3 were asked of the cog; why was not looked at).
Not played: the axe upgraded in a new game never loaded (both ways); the axe taken apart, then RESTART.

I-1530, told only: `animSpeed` / `damageAmount` 0.835 / 5 after crafting, the RESTARTs and after putting the axe away and out. After a Quick load to
the plain axe 0.835 (a plain one has 0.825), after the next one to the upgraded axe 0.825. After a replay whose start has teeth on the axe
0.82 / 6 (before it 0.825 / 5): the start's numbers stay on the held axe.

## Step 2: FAIL. The start's two logs stay on the shoulder

Watched start: suit, two logs, teeth on the axe. Own game: suit, no logs, the axe with feathers in the hand. WATCH, out after about a
second, read 4 s later. Seen in 4 of 4 replays on the candidate.

| after leaving | `_logs` | `_logsHeld` 0, 1 active | animator `logHeld` | right hand |
|---|---|---|---|---|
| candidate | 0 | True, True | True | 80 |
| v0.24.513, same files | 0 | False, False | False | 80 |

The picture: two logs on the shoulder, no axe (`logs-after-replay.jpg`: top row the candidate, bottom v0.24.513; dropped, clean, after a replay,
after a plain Quick load). It does not go by itself: still so after walking and after a RESTART of a start without logs. Lifting two and
dropping them was not tried from that state; a RESTART of the start with logs and dropping those cleared it.
Left with the camera's own switch (as round 25 does), not the ESC key.

A plain Quick load from two logs to a start without any shows the same on **both** builds, so that fault is older; the give-back is
such a Quick load, which is how it reached the replay (inferred, not read in the code). Log of the give-back: `your own game is back, 0.48 s
after the replay`, `hands put back - nothing put away, 0 item(s) set back`; the start's own load says `logs 2 -> 0, logs 0 -> 2`.

The rest of the list, read twice over this WATCH (suit, no pouch, no armour pieces): items with counts and room, worn slots, quick slots, armour, clothes,
battery, strength, sanity, upgrades, pieces, passengers, trees nearby, place: as before. Differences: energy and stamina 54.7 -> 53.8,
fullness and thirst by 0.01, time of day 21.3 -> 23.7 (some seconds pass between the readings).

Times (one read a frame; N = the log's own number):

| | v0.24.513 | candidate |
|---|---|---|
| WATCH to the replay on | 0.95, 0.78, 0.83, 0.94 s | 1.63, 1.09, 1.37, 1.36 s |
| worst frame of WATCH | 472, 316, 360, 466 ms | not known: the list came back cut, 238 ms is the longest seen |
| N | - | 0.48, 0.46, 0.46 s |
| worst frame of leaving | 40, 37, 36, 40 ms | 161, 129, 128, 130 ms |

## Not played

- Step 2 with armour pieces and wear, suit and rebreather against armour (both ways), two logs of the watcher's own, 12 rocks, a second axe on another
  quick slot, a cut tree, a built wall, book pages and map.
- Steps 7, 9 and 10. Session 2, items 6 to 9.

## For the next tester

`tools/lab.py` (paths in it are this session's scratch folder): `snap()` / `diff()` read the list, `craft()`, `watch()`, `leave()`, `quick()`, `logs()`.
`C:\ForestCopies\gate514-spots`: the spots, start states and runs, laid out as the config folder's `ForestOverlay`: copy in, `Reload`.
`e2e-g-suit` = suit, two logs, teeth, clothes 14 + 4, battery 40; `e2e-g-arm` = four bone pieces, clothes 30 + 31. Both were made on v0.24.513.
