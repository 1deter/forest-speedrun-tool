# PC test, tester 2 (copy 2, slot 5), v0.24.506 at e41b93561, 2026-12-24 from 14:47 UTC

Follows pc-2026-12-24u-tester2. Folder `C:\ForestCopies\t71`, pictures and recordings in `s9/`, tools `tools/s9*.py`.
The deployed files are the same (md5) as the Dev build of that commit.

## T-2099 item 9, the seams: PASS
The other way round than written: the start state stands at 566,896 (own lit fire, one cooked and one raw piece of food, lizard instead of steak), the burning
happens at 650,-693, 1.6 km away, where green bushes are known. Not at the Cave 5 door, so the cave door itself is not in this run.
Run `e2e-seamT` (46.7 s): eats the cooked piece, goes there, a cannibal and two bushes lit together, four hits (the game's own hit call, not a blow), the bag open while red, killed burning, stands in a third bush.

- RESTART into a freshly loaded world: both pieces back once, the raw one cooking, the cooked one cooked (`2 put on anew`).
- WATCH: `2 plant(s) burn, 2 found here now, with 4 flame(s)`, watched from 1.6 km away.

| Flames | Run | Replay |
|---|---|---|
| cannibal, then its body | 16.99 - 28.53 | 17.00 - 28.56 |
| bush 1, two flames | 17.43 - 25.20, 20.30 - 25.20 | 17.51 - 25.18, 20.37 - 25.18 |
| bush 2, two flames | 17.63 - 25.41, 19.79 - 25.41 | 17.61 - 25.39, 19.76 - 25.39 |

- 12 pairs of pictures at the same moments: food, the eaten piece gone, fire, red edge, bag, body and the bush the runner stands in are alike; a paused jump into the bush too. The red under the bag was compared by eye only here (by number in item 7).
- Left at 21.7 to 23.1 s, everything burning and the edge red: ESC, RESTART, Quick load, and the title with a load of the save. Each time no flame, no burning or dark plant, no red; own fire lit, each piece once and as old as in the start state. After the load all five plants there stand whole.
- Take and a Quick load 0.6 s later: both pieces once, `2 as old as at the capture`.
- No exception from the plugin or the game (the ones in the log are a probe of mine asked at the wrong place).

Seen besides, not blocking:
- After the piece is eaten in the replay, its round "eat" picture still floats over the fire: the watcher's own piece is hidden, its icon is not.
- Once, at the Quick load 0.6 s after Take: warning `Savestate: removing story-spot pickups failed: The scene is invalid.` That code is from 2026-10-18 and not touched since v0.24.505; not tried there.

## Item 12, T-2293 (`T-1588.md` 39): PASS for the basic wall
`w39.py`, `w39b.py`: a wall of five logs, by itself and right after `RespawnBuilding` (once also hit twice before it). It goes from near to far look at 50 m.
The runner put 6 m past that border, 6 m back inside, past it again and home; also 40 m, 100 m and back. Near / far look in the run against the replay played at 1x:

| Step | Run, s after the move | Replay |
|---|---|---|
| past, after a repair / without | far +0.10 / +0.09 | +0.14 / +0.13 |
| 6 m back | near +0.05 / +0.06 | +0.08 / +0.12 |
| past again | far +0.05 / +0.06 | +0.12 / +0.12 |
| home | near +0.05 / +0.05 | +0.08 / +0.04 |

Never without its five meshes, in the run or the replay, sample by sample (every 0.03 to 0.05 s, so a gap of one frame can be missed). Moved by teleport, not running.
Not done: 40 (a log taken off at the border).

## Item 12, T-2294 (`T-1588.md` 42): PASS by count
`w42.py`: a log cabin's wall chunk by its `Collapse`: 8 flying parts at +0.1 s, 4 at +0.3 s, none later, all with their counterpart in the run (`wrong 0`, at most 0.18 m off); the pieces in the replay are the run's four logs and nothing else.
The pictures show the beams only (camera too close), so "no white box" rests on the lists. Not done: by axe, the four `Renderer.enabled` reads, 41, 43.

## Handover (stopped at the context cap)

Next, none of it blocking: a picture of 42 from further off, 40, 41, 43; T-2310-in-game.md 2 and 4; T-2153.md 3's rest and 8.
1. New checkout: `game-copy.py use C:\ForestCopies\2 --slot 5` (set `off` here), `e2e.ensure_cli()` once, replace `beautiful-zhukovsky-2eb014` in `g.py` and `ins.py` of `C:\ForestCopies\t70\{tools,old}` and `C:\ForestCopies\t71\tools`, lock `game-2`, then `rel.py`, `sl.py`, `ldb.py` in `t70\tools`.
2. Food probe: `Hq4` sees only a box at another place, `Hq5` only 520-640 / 885-1005 (load it by path, `d5_()` in `s9c.py`). A capture under a name that exists is saved as `<name>-2`.
3. The scripts that import `b23` need `a` or `b` as an argument; reports go to `tests/e2e/reports/t2` of the checkout.

State: game closed, `game-2` free, slot 5 equal to `saves-backup-t70-start`, no server started, Steam running.
**Window size in the registry still 1920x1080, not 2560x1664:** each start of the copy uses it; for the last tester to put back.
Left in copy 2: spots and runs `e2e-seamS` (no food in its start state, useless), `e2e-seamT`, `e2e-blueprints-*`; savestates `e2e-seamS-src`, `-src-2`, `seamq`.
