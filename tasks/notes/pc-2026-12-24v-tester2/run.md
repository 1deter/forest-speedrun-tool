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
