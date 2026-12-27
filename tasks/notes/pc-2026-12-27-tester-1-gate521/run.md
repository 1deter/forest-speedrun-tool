# The gate of v0.24.521 (T-2131 session 1). "tester-1", 2026-12-27 from 16:07 UTC

Dev build of 9df17347e (calls itself v0.24.520), both files, main install, slot 5 of saves folder 0 (the script checks the folder: ANONYMOUS), uploads off, speedrun.com key and site token empty, site address dead, `RecordActors` on. All runs and starts made anew. The scripts are in `tools/` (copy into `tests/rounds/`).

## 1. T-2609.md steps 5 and 6: PASS

`93 --only sap`. RESTART B read at once, 2 and 7 s later each time; captured places (447.23, 74.89, 111.62) and (447.01, 74.87, 112.28).

| Case | Sticks after RESTART B, farthest from its place |
|---|---|
| RESTART A (sapling stands, 0 sticks), RESTART B | 2, 0.00 m |
| pushed 2.33 m, 80 s 60 m off (0 left), RESTART B | 2, 0.00 m |
| both hidden again, RESTART A, RESTART B | 2, 0.00 m |
| RESTART A, cut, pushed 1.85 m, RESTART B | 2, 0.00 m |
| **game started again**, RESTART B | 2, 0.00 m |
| pushed 2.24 m, 80 s off (0 left), RESTART B | 2, 0.00 m |
| RESTART A, RESTART B once more | 2, 0.00 m |

- Never none, never four; the bag 20 throughout.
- "By hand" here is the game's own `CutBush2.CutDown`, not swings of the axe.
- "Both picked up", `93 --only take` with 5 in the bag (at 20 the game took none, so the first play was void): 0 left, bag 7; RESTART B: 2 at 0.00 m, bag 5; RESTART B once more: 2 at 0.01 m, bag 5. A second play had one taken and one kicked 5 m off by my script: the same two back, bag 5.
- Drawn too: a stick's mesh within 0.6 m of each captured place after both RESTARTs, and the game's E stands over the one at his feet. In the other cases only the pickups were counted; tall grass hides the sticks in the pictures.
- Seen besides, after the game start the log says `8 not at this capture stay away` (other saplings' sticks round there). Not looked into.

## 2. T-2613.md steps 1 to 3

**Step 1, round 33 `--only 1`: PASS.** The third fire, lit where the first was broken: 0 differences at all five moments (4 missing before). By eye the flames as in the run, gone after it broke (`round33-third-fire.jpg`: left the run, right the replay). The watcher's other fire burns after it.

**Steps 2 and 3, `94`: PASS, three films.** A camp fire (`Fire`) lit before the run is broken in it; a second fire is built and lit there: a `FireRockPit`, a `Fire` on the same place, a `Fire` 15 cm off.
Pictures `fire-again-rock.jpg`, `-same`, `-near`, from left to right: run and replay with the first burning; run and replay with the second unlit; run and replay about 5 s after the lighting; the replay jumped back to the first, then to the unlit; played at x1 from 1.6 s before the lighting (4); the own fire before WATCH and after.

- All paused jumps show what the run had: the first burns, no flames on the unlit one, flames after the lighting, and back again.
- Played: no flames 1.6 s before; none yet about 0.9 s after my clock's lighting; there in the later pictures (about 5.8 and 10.7 s).
- The own first fire after leaving: lit, one, 59 to 68 particles both times. I left by the replay's own toggle, **not by a real ESC**.
- The glassy outline of the second fire round the own one after leaving (`own-fire-after.jpg`) is the comparison run's building, drawn as a blueprint in the live world (`ForestOverlay_ReplayBuildings`, material GhostClear; by ReplayBuildings.cs that is meant, and the file is unchanged since v0.24.520). Gone right after the next RESTART.
- The first play of `94` proved nothing: the fire was out of the picture.
- Steps 4 and 5 (session 2) not played.

## 3. Round 37 `--only 2` (T-2611.md 1): PASS but for 2b, which is not new

- **2c PASS**: 0 at `unlit`, 0 at `lit`. No `StickHeld` in `replay-lit.txt` (0; the run 0; both have 1 each at `unlit`).
- 2d by eye: flames at the same place as in the run, unlit before. In the replay a thin yellow wire diamond stands round the fire, not in the run's picture: it looks like the overlay's own marker (ReplayDraw.cs draws such a diamond), not traced further.
- **2b FAIL, limit 300 ms: 537 ms with buildings off, 422 ms with them on** (before: 550, 535, 486). The larger one is with the buildings off.
- The log: `Replay stones: the run recorded 105 loose stone(s) and stick(s).`

## 4, 5, 6. NOT PLAYED: T-2611.md steps 6, 10 and 7. The release waits for them

The session reached its context limit. **`tools/95_stones.py` is ready but never run**: copy it into `tests/rounds/`, then `python scripts/play-round.py 95 --alone --slot 5 --by tester-1`.

- Step `cost`: 55 s of sprint from (448.7, 109.6), then the same with `_recordStones` off; reads the cost, the stones the run recorded and both files' sizes. Its limits: over 20 stones, 0.1 ms a reading, none over 0.5 ms.
- Step `own`: three stones dropped, WATCH, left by a real ESC, by GO and at the end; meshes, places, and all three picked up after each. Stones may be kicked by the player on the way, as the stick was.
- Round 37's run held 105 stones and sticks, so that place has enough of them too.

## Exceptions

The last start's log (`94 --only rock`) has none. **The logs of the other seven starts were not searched** and went with my clean-up. The plugin had put four problem reports of its own aside (held, not sent: uploads off); I deleted them unread. The next session should search each start's log for the class names in T-2131.md.

## The PC afterwards

v0.24.520's released files, denis's own config and patchers byte-equal to the start, the saves unchanged, `runner.txt` lists the live site's line only, BorderlessWindowed true, game closed, all locks free, Steam runs. Nothing was sent.
Window size 2560x1664 in the real registry, set and read back through WMI; a plain `reg query` from here shows this app's private copy (1920x1080).
