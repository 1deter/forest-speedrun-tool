# T-2284 and T-2285 in game, on the coming v0.24.551: tester-2, 2027-01-01

Dev build of b7f651375 (calls itself v0.24.550), both files in test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site, sends off. One start, 16:10 to 16:35. All printed: `output.txt`; pieces: `tools/` (`do.sh <piece>`, they borrow the last plays' helpers).

**Both tasks FAIL a deciding step.** The main part of each works: three cannibals are there again after the kill, and the bottle's pieces stand where the run's do.

## T-2284, a lone cave cannibal

Cave family of two not skinny (pale 2) and, 2 m beside, the skinny one alone in its family; all three asleep on the floor, captured anew. Killed with `HitReal`, 8 s waited.

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | **FAIL, 2 of 2** (and in 9 and 4 the same) | Three on their places (0.0 m), asleep, nobody missing. But the lone one comes back **not skinny**: a pale one like the neighbours. Its new spawner has skinny 0, pale 2, and lists 2 members, not skinny 1 and one. The log: `2 of 2 cave families found (1 made again ...)`, `3 of 3 placed`, and `1 of another kind (mutant_male/2/p for mutant_male/3/s/p), 1 extra despawned`. Once, 3 s after the load, the fourth still stood at (-549.5, -4, 841.7) |
| 2 (decides) | **FAIL in part**, played once | Nobody missing, no second `(again)`. But the next load did spawn: `1 spawned anew, 1 given back the number(s)`, `2 extra despawned`; after it the spawner had skinny 1, pale 2, 3 members listed. The one after that did nothing more. The kind was not read in these two |
| 3 (decides) | the second kill: as 1. Both families dead: **FAIL in part**, played once | Three live ones on their places, the lone one skinny this time. The log: `1 made again`, `1 spawned anew`. The two old dead bodies of the pair (health -30) are still there, each on the place of its living one, also after one more Quick load: 5 in the list. Old or new: not played |
| 4 | the kind as in 1 | RESTART: in the wait three, and the extra fourth still standing 1 s in; gone 3 s after the move. Waking by a noise: not played |
| 9 (decides) | the kind as in 1, the rest **PASS** | Killed, out of the cave by `tp`, 12 s, Quick load: three on their places. The cave's next spawner 208 m on: its three cannibals are there. 207 ms; the same without a kill was not played |
| 5, 6, 7 | NOT PLAYED | After a Full load of the first state no `(again)` is left and the lone one's own spawner is back (read three times, the body's kind once: skinny; part of 6) |
| 8 | read | 157 to 210 ms over all loads in place, the log's own number. With a kill 187 to 210, without 157 to 193 |

**Cause, from the code and read in the game:** each cave spawner carries the game's `SpawnMutantGlobalDataBinding`, with a number of its own (`_dataKey`: the pair's 9, the lone one's 19). Its `Start` writes the amounts stored under that number into the spawner. The copy carries the neighbour's 9, and its `Start` runs a frame after `BuildCaveSpawner` has set the captured amounts, so they become the neighbour's (pale 2) again. Read: the made spawner has `_dataKey` 9. Not tried: whether the copy also writes its own amounts back under 9, which would change the neighbours' stored ones.

## T-2285, a molotov's burning pieces

New recordings, bottle lit with the lighter held 1.5 s, thrown by hand.

| Step | Result | Seen |
|---|---|---|
| 1 (decides) | **PASS** | Two bottles in one run: each has 4 `o|` lines `Molotov/SmirBroken/ZBrush_defualt_group_cell_015`, `_022`, `_033`, `_060`, with 8 to 76 `op|` keys each; they end 0.2 to 4 m from where the bottle broke |
| 2 (decides) | places **PASS**; jumped to from before it **PASS**; played **FAIL**; jumped on inside it **FAIL** | see below; `night.jpg`: left the run, right the replay; from the top 1, 2 and 3.5 s after the break, each first played, then jumped to |
| 3 | PASS | Five times each: `copy made, 'Molotov/SmirBroken/...'`; no `is not shown`, no `part(s) in the run and its copy has` in the whole log |
| 4, 5, 6 | NOT PLAYED | |

`speeds:` named: `Molotov`: FlamesParticleEffect (1) to (4) 3, a Light 2 beside each; each piece: its FlamesParticleEffect 3, its Light 2. No other kind was copied.

- **Places:** in each jump the four flames stand within 0.1 m of the run's, the last places; at 1 s, in flight, up to about 1 m (the readings are not at the same instant). None in the middle twice.
- **Played: the small flames burn out about three times too fast.** In the run a flame's own time goes up by 3 in a second: 45 to 60 particles at first, 32 until about 3.3 s after the break, out after about 5 s. Played in the replay it goes up by 9 in a second (1.21 at 10.51 s, 8.55 at 11.32 s): out after about 1.5 s. In `night.jpg`, 2 and 3.5 s after the break, the run has the small flames, the played replay only the big one. The big one is right (2 in a second).
- **Jumped to, paused, from before the break:** right: 3 in a second, 44, 32, 32, 2, 0 particles at 11, 12, 13.5, 15, 16.5 s, as the run's.
- **Jumped on from inside the fire:** sometimes nothing happens: from 12.0 to 16.5 s all four stay full at 32, where the run has none; from 15.0 to 18.5 s they stay at 2. In the first recording 7 s after the break 20 and 14 particles, the run 0. Jumps of 1.5 to 2.5 s on, and back, were right.
- The pieces go with the bottle (29.6 s: none left).

**From the code, not tried:** `PropReplica`, `float speed = _piece ? l.P.main.simulationSpeed : 1f`, gives `by * speed` also for playing on. The reading (3 x 3) says a step played on already takes the system's own 3, only a jump from the start leaves it out.

The tiny `Light` particle on each piece is 1 in the run and 0 in the replay; no difference was seen in the pictures.

## The clean start and a Quick load

PASS. No `[Error` line in the whole log; the one of Steam's (`SteamAPI_Init() failed`) is known for copies. A Quick load without a kill: 160 ms. Two lines of the game's later on, each once, none naming the plugin: `GameObjects can not be made active when they are being destroyed` (as the world loaded anew in a Full load) and an `ArgumentOutOfRangeException` in a `List<GameObject>` (as the caves' scenes came in after a `tp` into the cave, before the first made spawner). Whether they are old: not looked up.

## For the next piece

- `e2e-t2280-cave` is cleared at each end of the hands. Made anew by `c5.py` and `c6.py`: a Full load of `ql26` first (a state saved after the lone one's death keeps it away for good), then `tp` into the cave, the pair spawned, put to sleep, laid on the floor. Send no noise before the capture: it makes them walk off.
- `NoEnemies` before the Full load keeps cannibals out of the molotov pictures; at `TimeOfDay` 130 the small flames are seen, by day they are not.
- Sitting 11: NOT PLAYED, the half hour was up. T-0587, T-0789, T-1294, T-1619, T-1651 are still owed.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Saves against `C:\ForestCopies\keep-tester2-0101-551` (kept): no file differs. Window size 2560x1664, as it was; the hands' exit code 1 is the known 1920x1080 line. The game's options not touched. Sends off, key and tokens empty. Copy 2 holds both Dev files of b7f651375, no recording or state of mine is left. `game-copy.py off` run.
