# PC tester "tester-1", 2026-12-24 from 04:55 UTC: T-1712-control states 1 and 3

Main install, Dev build of 927605e42 (v0.24.502), 1920x1080, saves folder 0, sends off, key and token empty. Cave 5 door on foot, forward held from before *Take*,
G / M / S in turn, 5 entries each. Seconds from the frame of *Take*, median (range). State 2 is `pc-2026-12-24-tester-1cy/run.md`.

| State | Setting | Control back | The run timer over it | Freezes of 50 ms or more |
|---|---|---|---|---|
| 1 new game, no save loaded (`maximumDeltaTime` 0.3333) | G, the game's own two clean-ups | 6.100 (6.080 to 6.105) | the same | two of 358 to 369 ms |
| | M, as shipped | 6.069 (6.066 to 6.072) | the same (to 6.073) | one of 359 to 374 ms |
| | S, no clean-up | 6.036 (6.030 to 6.037) | the same | none |
| 2 a save loaded once (9) | G | 6.032 (6.029 to 6.036) | the same | two of 355 to 366 ms |
| | M | 6.034 (6.030 to 6.045) | the same | one of 355 to 361 ms |
| | S | 6.035 (6.031 to 6.044) | the same | none |
| 3 leaked, 9 full loads (9) | G | 6.035 (6.030 to 6.045) | the same | two of 1469 to 1520 ms |
| | M | 6.039 (6.031 to 6.043) | the same | one of 1463 to 1473 ms |
| | S | 6.037 (6.032 to 6.038) | the same | none |

- **State 1: a real difference, the ranges do not overlap.** M is 0.031 s earlier than G, S 0.064 s. Game time over the same frames is alike in all three (medians 6.033, 6.039, 6.036):
  a freeze of about 0.36 s counts as 0.333 s of game time, the rest is added to the entry.
- **States 2 and 3: no difference**, the ranges overlap. The animation takes in the whole freeze, also at 1.5 s: the second one ends about 4.6 s after *Take*, before the entry does.
- **The leak is the one denis means**: with the three `[Fixes]` off a freeze went from 0.36 s (no reload) to 1.05 s after 5 full loads and 1.5 s after 9; private memory 2663 to about 3990 MB.
- **From these numbers, not measured**: in state 3 the freezes would reach past the entry's end at about 2.2 s each for G, about 4.4 s for M.
- **A door walked through: left out.** The notes name none. The game's 23 cave triggers are 8 doors with *Take*, the rest rope, ledge and swim holes and the sinkhole.
- The logged seconds after *Take* are 7 (state 1) and 8 (state 3) instead of 8.5; nothing before the release changed.
- One `ArgumentOutOfRangeException` (a list of GameObjects) in the first entry of some rounds in state 3, before the 15; none in the 15.

`tools/cr.py` (one entry a row), `lk3.py` (full loads), `sm.py` (this table).
