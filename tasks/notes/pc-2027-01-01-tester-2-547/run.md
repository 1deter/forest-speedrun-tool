# Version 547 so far: the white box, the spike trap, flames before a fire is lit. tester-2, 2027-01-01

Dev build of f19ac9b08 (calls itself v0.24.546), test copy 2, slot 5 (list looked at at both starts: ANONYMOUS), `alone` held, address a local site. Two starts of the game. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>` (pieces 1 to 7 in the first game, 8 to 12 in the second).

## Result

| What | Result | Seen |
|---|---|---|
| T-2857 1 (decides), list off | PASS | A lit `Fire` broken by `Collapse`: pictures at 7.12, 9.27 and 11.82 s of the run (about 0.2, 2.4 and 4.9 s after the break; none at the 1 s the page names), run and replay from the same place: no white box, the flame and the stones as in the run (`fire-list-off.jpg`). The log: no exception, no warning |
| T-2857 0 | CAN'T BE PLAYED | `e2e-r33-plain-bare` is no longer in copy 2 |
| T-2857 2, list off | PASS | A log cabin's wall (`BuildingHealthChunk.Collapse`), drawn pieces counted 0.05 and 0.4 s after the break: run 13 logs and 3 door logs, replay the same 16; then 12 and 3, replay the same 15. No mesh `Cube` in the replay (`wall-list-off.jpg`) |
| T-2857 3, list on | PASS | The fire again: no box, its logs and stones where the run has them (`fire-list-on.jpg`) |
| The spike trap (I-1725) | READ | below: **local (0, 0, 0) all along and the pairs agree**, so by the page's own rule the earlier script did it |
| I-1729, flames before the fire is lit | HAPPENS, without the old scripts | below |

Dust and chips of a break are not in the replay (known).

## The spike trap

Only the root (`mutant_male(Clone)...`) was ever moved, put in front of the trap once as he didn't come by himself; he then walked in. `mutant_male_BASE` read (0, 0, 0) before the walk in both plays.

Play 1 (`e2e-547-trap`): hit at 30.29 s, he was **not killed**, he hung on the fence alive for the 14 s looked at. Root (634.62, 93.91, -710.71) from the first reading after the hit to the last, local (0, 0, 0) at all six, his hips moving as he struggles. Six pairs, four looked at: the same (`trap-alive.jpg`).

Play 2 (`e2e-547-trap2`): his `EnemyHealth.Health` set from 91 to 15 by the script before the walk, so that the trap kills. Hit at 16.14 s.

| Run's clock | After the hit | Root | `mutant_male_BASE` local | Hips, world |
|---|---|---|---|---|
| 15.94 | before | 635.67, 93.07, -711.38 | 0, 0, 0 | 635.44, 95.69, -711.54 |
| 16.14 | 0 | 635.57, 93.12, -712.10 | 0, 0, 0 | 635.41, 95.55, -712.23 |
| 18.09 | 1.9 | 635.54, 93.89, -710.72 | 0, 0, 0 | 635.54, 97.07, -710.72 |
| 20.53 | 4.4 | the same, switched off | 0, 0, 0 | the same |
| 32.02 | 15.9 | the same, switched off | 0, 0, 0 | the same |

The dead body, `mutant_male_Dummy(Clone)`, there by 20.53 s: (635.54, 93.89, -710.72), its hips where his were. A second cannibal, left over from before, was caught beside him: the same for him.
Pictures at 0.3, 3.0, 5.6, 8.1, 10.3 and 14.5 s after the hit, run and replay: no difference in place or pose, no jump (`trap-killed.jpg`). Not read: the 0.5 and 1.5 s the page names, as a picture takes over a second.

## Flames before the fire is lit (I-1729)

A new start of the game, fires built by the game, nobody burnt. Each run starts with an **unlit** fire and lights it later. What is drawn near the fire was listed at the same moments in the run and the replay; the run had no flame before the lighting in any of them.

| Run | What was there before | Replay before the lighting |
|---|---|---|
| `flames` (piece 8) | nothing, the first fire of this game | no flames; the same in all three watches |
| `flames2` (piece 9) | a **lit** fire at this very place, taken away by a RESTART of another spot, a new one built there | **flames and smoke from the first look on**, in all three watches, also once the watcher's own fire was broken |
| `flames3` (piece 10) | another plot, never a fire | no flames |
| `flames4` (piece 11) | the plot of `flames3`, whose fire was lit, done as for `flames2` | **flames and smoke from the first look on** |
| `flames5` (piece 12) | the spot's own fire, lit in attempt 1, RESTART, attempt 2 watched | no flames (`flames-restart.jpg`) |

So it depends on the run, not on the watch: twice out of two after a lit fire was taken away by a load and a new one built on the same place, never in the other three. Whether the run file or the replay's start holds it was not read. Guess: something known by the place takes the new fire for the burning one.
It is from the lists, not from pictures: the fire of `flames` to `flames4` lay behind him (it stands 2 m south of where it was asked for), and only `flames5` has it in the picture. The flames at a door with no fire near were not tried.

## The scripts

- `2.py` broke the save's own weapon rack: the cabin was still a blueprint there. `3.py` stands for it. In passing, list off: just after the break the run had 6 of the rack's sticks in the air and the replay 4, with the rack still standing; 0.8 s on the run had 2, the replay none. Not looked into.
- `4.py` looked too early for a cannibal; `5.py` waited. That only read.
- `8.py` and `9.py` looked past the fire, see above.
- One game exception in the log as a cabin is there: `BuildingHealthChunk.Start ()`, a NullReferenceException in the game's own code, 4 times in piece 3.

## Left

Sitting 7, whole. The window of 0.5 to 1.5 s after the trap's hit. I-1729 at a door.

## The PC afterwards

Game closed by the script at both ends, Steam running, not restarted. Saves put back from `C:\ForestCopies\keep-tester2-0101-7` (kept). None of the game's options were touched. Copy 2 holds both Dev files of this build. Both rounds ended with the known `PROBLEM` line about 1920x1080.
