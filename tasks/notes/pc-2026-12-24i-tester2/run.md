# PC tester-2, 2026-12-24 from 08:15 UTC: v0.24.504, T-2095 items 6, 5, 7, 9

f3e457d8e, Dev build (calls itself v0.24.503), copy 2, build id 12345678 (saves folder 0). Uploads off, both keys empty. Files: `C:\ForestCopies\t61`.

## Item 6, run A (two runs: `e2e-burnA` 98.7 s, `e2e-burnB` 67.3 s)

The game's flames were written every 0.1 s in the run and in the replay (place, parent, size, live particles). All burns came from the bridge (`setFireDouse` + `Burn`; `Burn` alone is the
4 s singe), kills by `Hit` at 1 health: no molotov was thrown by hand.

| Step | State |
|---|---|
| Log line `reading fire - cannibals:True animals:True` | PASS |
| T-2270 1 | PASS: `mutant_male, 3 fire marker(s)`. The line comes once a session |
| T-2270 2 | **Start and places PASS** (0.03 s, 0.1 m). **End FAIL, I-1200**: singed one out at 17.4 s in the run, 20.6 s in the replay. The flames have no Light at all, so there is no light on the ground to compare; not looked at by night |
| T-2270 3 | Played: PASS both ways. Paused in the burn: stays. **A jump into a burn while paused: FAIL, I-1201**: flame objects there, 0 particles, nothing to see until it plays, then full after about 1 s |
| T-2270 4 | PASS: own body in a dead one's copied flames for about 8 s, GodMode off, health 100 before and after |
| T-2270 5 | PASS: no warning, no flame object after ESC, 4 times |
| T-2270 6 | `fire 1` for each burn; `fire 0` only for those that lived through it. One that died has none (its actor ends at the swap) |
| T-2271 1 | PASS: log line there; long `cf` lines 3, 3 and 4 = flames on the run's bodies (2 cannibals, 1 creepy), each with its short one |
| T-2271 1b | **FAIL, I-1200**: lit at 18.1 s, again at 23.6 s, killed: the run burns without a break to 34.6 s; the replay has no flame from 29.5 to 31.7 s, then burns again to 42.0 s |
| T-2271 2 | Same places, no double at the swap. **Out at the same moment: FAIL, I-1200**: 20.2 s in the run, 29.0 s in the replay; creepy 52.3 against 57.7 s. Seen in the pictures too (25.6 s: body out in the run, ablaze in the replay) |
| T-2271 3 | PASS played, forward and back; paused as I-1201 |
| T-2271 4 | Creepy: flames on its body, as in the run (end as above). Rabbit and lizard: a flame while alive, no `cf` line for the lizard's body, none in the replay: PASS. Rabbit's flame ends 0.7 s early, 50 m off |
| T-2271 5 | PASS |

- **I-1200, likely cause (from the numbers, not from code):** a flame's particles run out about 11.5 s after lighting (7.4 s for a singe) while its object lives on to 14 to 21 s. The replay goes by the object
  and starts the particles anew at the swap, and does not start them anew at a second lighting.
- **I-1202, small:** flames on a body's copy are 10% too large: 1.21 against 1.10, creepy 1.59 against 1.45 (the bone's 1.10 counted twice).

### Part B

- B1: `EnemyFireBody(Clone)`: Transform, ParticleSystem, ParticleSystemRenderer, enemyParticleFireController, destroyTimer. No children, no FMOD emitter, no AudioSource.
- B2: exists in the death animation, parent none; at the swap (about 6 s after the kill) child of `mutant_male_Dummy` `char_Spine2`, `char_LeftArm`, `char_RightUpLeg`; still there 10 s later.
  Size 1.10, parent's 1.10. Visibly out 11.6 s after lighting, object gone after 20 s. A singed one's swap comes after its burn: its flames stay parentless.
- B3: lizard: the flame goes with the live animal, none on the body. Creepy: parents `char_bnd_Spine1_jnt`, `_Spine5_jnt`, `_R_Front_Feeler_1_jnt`, `_L_Hip_Split_jnt`, size 1.45, parent's 1.10.
- B4: the crackle is `event:/fire/burn_flesh`, one that runs, 4 starts in run B, recorded. The replay starts it too, at the body's place (starts counted between 16.5 and 26.6 s: 3 in the replay, 3 in the run file; the death cry 6 and 6).
  Counted, not heard by ear; how long each lasts was not compared.
- B5: the dying one keeps its flames through the death animation and has them on the body at the swap.

## Item 5, run B (`e2e-bush3`, 32 s, one walk; two green bushes, 5 s and more standing in the second)

Each bush's own numbers (visitor in it or not, bend) every 0.05 to 0.1 s in the run and the replay, and pictures.

| T-2153 | State |
|---|---|
| Log | PASS: no `bushes stay upright`. `ForestOverlay.BushVisitor`: layer 1, tag `EditorOnly` |
| 1 | PASS: entered and left at the same moments (0.1 s); the pictures standing in it at 15.5 and 18.9 s look the same as the run's. The bend differs in size (1.5 against 0.7 standing in the second), not seen in the pictures. **No fern**: none near the door bends by this script |
| 2 | Into the bush from outside: PASS, bent within 0.5 s (80% after 0.4 s). Back to before the first: the one left stands up. **Within the same bush: looks wrong, I-1203**: it swings up straight in about 1 s, stands there swaying, and at 4.5 s snaps back to fully bent in one step |
| 3, in part | Paused it holds still. Stepped in from before the bush while paused, then played: bent within 0.5 s, PASS. Paused, jumped from the bush to before it and back in, played: as I-1203. Half and double pace, and a pause while walking inside a bush: NOT DONE |
| 4 | PASS: WATCH from about 140 m off, straight into the standing part: bent after 0.5 s, 2 s was enough |
| 5, in part | ESC and RESTART in the bush: replay off, the visitor parked, the first bush back at 0, no bush missing in the list. **Not judged**: the second bush seen upright up close (my own body stood in its sphere). A Quick load in the replay: NOT DONE |
| 6 | NOT DONE |
| 7 | The player's own: object `player`, layer 18, tag `Player`, capsule of radius 0.66, height 4.7, centre 0. Ours is a sphere of 0.5 |
| 8 | NOT DONE |

**For item 9:** after a replay `ForestOverlay.BushVisitor` is NOT gone: it is parked at 0, -5000, 0 with its listener off, until the scene goes. The code means it so (`BushVisitor.Clear`); T-2095's text "gone" is wrong there.

## Left, in this order

1. **Item 5**: T-2153 5 (the second bush looked at from 3 to 4 m, own body outside; Quick load in the replay), 6; then 3's rest and 8.
2. **Item 7**, NEW RUN C: T-2252 1 to 6, T-2251 1 to 4, questions 15 to 17 of `I-1196-questions.md`, the three additions on the house's size at the end of `T-2252.md`. Not begun.
3. **Item 9**, NEW RUN E. Not begun.

New ids used: I-1200 to I-1203. None of T-2130 on.

## Set up again

`game-copy.py use C:\ForestCopies\2 --slot 5`; `import e2e; e2e.ensure_cli()`; the checkout's path in `t61\tools\g.py` line 3 and `t61\al.sh`. Take game-2, `python launch.py` (about 20 s), `python ld.py` (about 15 s).
- `fa.py`: `fdll()` once per game start (loads `t61\probe\out\Fp4.dll`), `begin(ID, yaw)`, `snap`, `finish`, `spawn`. `e2e.segments` never changes a segment that is there: a new place needs a new id.
- After `select`, `restart` and `SelectComparison Best`, or WATCH plays the run before.
- `Fp4`: `Rec` / `BRec <file> <seconds>` (flames / bushes with the clock), `Douse`, `Burn`, `Kill`, `Where`, `Snd <file>`. `Douse` before `Burn`, else it is only the 4 s singe.
- A `tp` in front of a bush spoils its bend: walk. 6.25 m/s; `axis Vertical 1 <s>`.
- Own corpses stay in the world and show in the replay: load the slot anew before a run.

## End

Copy 2 closed, locks free. Slot5 unchanged. Uploads off, both keys empty. Backups: `saves-backup-t61-start`, `t61\config-start`. Left in copy 2: spots and runs `e2e-burnA`, `e2e-burnB`, `e2e-bush`, `e2e-bush2`, `e2e-bush3`.
The window size (2560x1664) is still to be put back when the last tester ends.
