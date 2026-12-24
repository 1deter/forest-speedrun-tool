# PC test, tester 2 (copy 2), Dev build of e41b93561, 2026-12-24 from 15:09 UTC

## T-0816 step 3, the vault door: DONE with 2 on and 2 off per state (cut down from 3 and 5 by the coordinator)

"On" = the lab loads in the background during the door's cutscene (`EndgameLoader._inRuns` true), "off" = the game's own load.
On and off in turn, 1920x1080, forward held from before *Take*, the player put at the door by `tp`. Seconds from the frame of *Take*.
Control back = the first frame the player moves by the key after the cutscene flag fell, 3 to 16 ms after it.

| State | Try | Switch | maximumDeltaTime | Longest frame | Control back, real time | Run timer | Game time |
|---|---|---|---|---|---|---|---|
| B, new game, no save loaded | 1 | on | 0.3333 | 0.12 s | 17.050 | 17.050 | 17.050 |
| B | 2 | off | 0.3333 | 4.754 s | 21.474 | 21.474 | 17.053 |
| B | 3 | on | 0.3333 | 0.11 s | 17.052 | 17.052 | 17.052 |
| B | 4 | off | 0.3333 | 4.825 s | 21.548 | 21.548 | 17.056 |
| A, a save loaded | 1 | on | 9 | 0.15 s | 17.044 | 17.044 | 17.044 |
| A | 2 | off | 9 | 4.550 s | 17.048 | 17.048 | 17.048 |
| A | 3 | on | 9 | 0.14 s | 17.044 | 17.044 | 17.044 |
| A | 4 | off | 9 | 4.566 s | 17.043 | 17.043 | 17.043 |

- **B: control is back 4.42 and 4.50 s earlier with the switch, on the run timer too. A: no difference** (the 0.6 s of the old single timing is not there).
- **Why:** the door's own sequence takes 17.05 s of game time in all eight. The freeze (from 4.84 s after *Take*) falls inside it. With 9 the
  game counts the whole frozen frame, with 0.3333 only 0.33 s of it, so the rest is added to the sequence: 4.754 - 0.333 = 4.421, 4.825 - 0.333 = 4.492.
  So it is the freeze inside the cutscene, not a wait of the door's.
- With "on" the load took 1.11 to 1.22 s, all of it inside the cutscene, the player never held for it.
- The four B doors ran in one process: New Game, exit to the title, New Game; no save loaded since its start. A followed in the same process: slot 5
  loaded, then the `vault-door` fixture by a Full load before each door.
- B try 1 ran before I held the `alone` lock; it does not stand out. Not measured: the Release files (the `...OptIn` key and build of 94281ce84).

Tools: `tools/vd.py <A|B> <1010>` (about 60 s a door) with the logger `tools/Ctl2.cs.txt` (the T-1712 one, plus the cutscene flag and "lab loaded").
