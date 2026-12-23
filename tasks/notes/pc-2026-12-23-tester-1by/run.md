# PC tester "tester-1", part 67, 2026-12-23: 74a183ad (Dev), built doors, gate and traps, icons at racks, garden and fires

Main install, a copy of Slot 1, 1920x1080, started from `TheForest.exe`. Goes on from part 66 (`pc-2026-12-23-tester-1bx`, on claude/project-thread-ttd52o). Stopped at the 250k context cap. The task file is not touched: evidence is still to be recorded from here. Buildings were placed and finished with the probe (`~Bu`), used with game input over the bridge (Take, Craft, Rotate, walking). One new run for items 1 and 2 (`n1`, 67.8 s), watched with all still standing and again after a title load without them.

## 1 and 2. T-1210 step 16 (T-1581), and the gate and traps of step 15
| What | Result |
|---|---|
| New door, shut | PASS both ways: one shade, the bar at full length (`door.jpg`). Only the small stick on the left post is browner than in the run |
| Pushed open, seen close and from 3 m; locked | PASS both ways: the whole leaf, at the run's angle |
| Too early | PASS for spike trap, deadfall, noose, new door: only the blueprint before the finish, each once after. Not for the gate, below |
| Spike trap, deadfall | PASS both ways. The spike was sprung by walking in, the deadfall by `SprungTrap` alone |
| Gate after a load | PASS: absent, shut, opens by itself, shut again by Take |
| **Gate that still stands at WATCH** | **FAIL, 2 of 2** (`gate-still-standing.jpg`: 7.6, 10.5, 0.82, 33.2, 62.8 s; top row live gate shut, bottom row open): drawn solid at 7.6 s (built 8.22), and it stays as it stands in the world, shut or open |
| Old door that stands open at WATCH | small fault: open at 0.82 s too, where the run had it shut. Its first `wp` line is at 2.200 s, after the push. Shut at WATCH it is right |
| After ESC | PASS: noose, wall, door and gate are seen again; the gate opens with Take, the door can be pushed and locked. A pushed door swings shut by itself within about 2 s, without a replay too |

### The gate's cause, as far as tried
Using the gate in the run adds a seventh part, `wp|32|move|WallDefensiveGate|_target1/%r#6`, first at 64.215 s (0 to 5 begin at 8.219 s). With only the `|32|` lines taken out of the same run file the replay is right: blueprint, shut, opens, shut. My reading, not proved: in `PartStage.Set` that part gets no stand-in, its `By` goes null, and the loop then takes the whole gate out of `_puts`, so the live gate is drawn. The gate of part 65 passed and was not used in its run.

Not tested: rabbit trap, hut, garden and crane built in the run (I-0621), a gate with two leaves, a real victim, frame time.

## 3. T-1552 B: the icons, two new runs (`icons-1.jpg` = run `id`, `icons-2.jpg` = run `ic`; run above replay)
| Place | Result |
|---|---|
| Drying rack (`DryingRackLite`) | PASS: R, meat, arrow, x4, C; empty hand and raw meat |
| Weapon rack | PASS: R, gun, arrow, C while empty; E with a gun on it; after taking it |
| Garden | PASS: R, seed, count, C; the next seed with its neighbour |
| Fire stand | PASS: unlit the lighter; lit R, cash, arrow, x243, C; the next fuel beside it |
| Camp fire (`Fire`) | E shows in both; the arm covers part of the icon in the replay, so not fully compared |
| Stew | NOT TESTED: no `CookStew` could be made (`Fire2.waterCleaningItem._cookPrefab` reads null) |

Seen beside it, not the icons:
- A gun hung on the rack in the run is not on the rack in the replay (`icons-1.jpg`, 4 and 5). That fits the gap in replay-coverage.md (I-0428).
- The plant put in the garden at about 5 s is there at 1.8 s in the replay, watched while it still stands.
- Looking steeply down, the arm with the flare gun reaches further into the picture than in the run (`icons-1.jpg`, 6 to 10).

Not tested: meat really hung and taken (Take did nothing, Craft was not tried there), the bar round a held key, a fast turn compared close up, a bed, rabbit cage, multi holder, third person, free cam, left-over cards after ESC, the frame share.

## 4. Not started
The teleport-only surface spot from inside the sinkhole on v0.24.493.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\054638191463\scratchpad\t\tools` and `..\..\t44\tools`; copy `t` and `t44` without `t44\rprobe\b719`, replace that id and `gallant-sanderson-0a0e75`, new Dev build into `t\dll\new` and `t\dll\dev`. `..\..\bak` = the v0.24.493 starting copy. Build `tools/BridgeMcp`, `tools/ILScan`, `tools/RunUnpack` (Release).
- Order: lock, `reset.sh`, `setup.sh`, `zzspots.py`, Slot1 into `0\SinglePlayer`, `rm.sh prac`, `t44\tools\up.py`. After a title load: `title.py`, then `ldr.py 719`.
- `n1.py` then `n2.py` (one run in two halves; n1 ends with a harmless error if the spot has no run yet), `wt.py n1`, `n5.py <run file> <tag> <seconds...>` (any run file at any times).
- `tp`'s pitch does nothing in a run. To look down: `axis "Mouse Y" -1 .13`, with the quotes. `DryingRack` finds no place to stand here, `DryingRackLite` does.

## End
Game closed, lock free. v0.24.493 (its released files) on the main install; config, plugins, patchers, log, saves and runner.txt equal my starting copy; my slot copy is gone. Real registry: all 94 values as before, 2560x1664 windowed; nothing imported. Uploads were off, the site address dead, the speedrun.com key empty. Tokens: never printed.
