# T-2283 in game: tester-2, 2027-01-01

Dev build of 02d6b0fd3 (calls itself v0.24.549), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, sends off, new recordings. All printed: `output.txt`; pieces: `tools/`, sent by `tools/do.sh <piece>`. Pictures: the run left, the replay right.

**The deciding steps 2, 3 and 4 pass.** Two things are left that they don't ask for: faults C and D below.

| Step | Result | Seen |
|---|---|---|
| 1 | Speed **2** bears out A's second cause | `Fire(Clone)` in the game: `main.simulationSpeed` 2, `startLifetime` 4, `duration` 10, no loop |
| 2 (decides) | PASS | Lit 11.810. From before the fire to 0.5 / 1.7 / 4.8 s after it: 5 / 17 / 20 particles; played 10 at 0.82 s, 20 at 1.82 s, 17 at 5.06 s. Inside it 1.7 -> 4.8 -> 1.0: 17, 20, 10. The bottle's flame is there at once (`molotov-jumped.jpg`); at 0.45 s the run's is a small one and the replay's 4 particles are not to be seen in the grass |
| 3 (decides) | PASS | Played in: one `Fire(Clone)`, the same object from light to end, its time only goes up (2.05, 4.06, 6.09, 8.51, 10). Read about once a second: a shorter flicker would not show. Paused in it: 20 particles at 4.0836, 1.5 s later the same, the pictures the same |
| 4 (decides) | PASS | GreenBush_337, three flames in the game and three `lit` in the file, one `burn`. Jumps to 0.5 / 1.7 / 4.8 s and 1.7 -> 4.8 -> 1.0: 4 and 5 / 16 and 17 / 20, 20, 20 / 9 and 10 particles; the bush's colour goes with it both ways (`bush-jumped.jpg`). Paused it stands still. After leaving no `Fire(Clone)` |

No exception, no warning of ours.

## Fault C: a jump into the last seconds of a fire shows a flame that is already out

Its flame stops growing at 5 s and is out at 7 s after the light, its object stays up to 10 s. A jump works it out to `life + 1` = 5 of its own seconds at most (`FlameAge.Own`), so from 5 s on it is always a full one:

| After the light | Played | Jumped to, paused |
|---|---|---|
| 5.1 s | 17 particles | 20 |
| 6.1 s | 7 | 20 |
| 8.5 s (`e2e-t2283-d`) | 0, and no flame in the run's picture | 20, a flame (`late-jump.jpg`) |

The cap fits a flame that loops. This one has `duration` 10 and no loop: from the code, not tried, its cap would be left out. 3 jumps of 3 after 6 s. Whether it was so before T-2283: not played.

## Fault D: the small flames beside the bottle's are not in the replay

The run shows two or three more small flames around the bottle's, the replay only the one in the middle (`molotov-jumped.jpg`, row 2). They are the broken bottle's own: `Molotov(Clone)/SmirBroken/ZBrush_defualt_group_cell_0NN/FlamesParticleEffect (1)` to `(4)`, on its flying pieces, while the game has one `Fire(Clone)`. So they are not the flames the new log line looks for, and it did not come. They may be what sitting 10's fault B counted as "three fires" on bare ground; its reddening plant is not explained by them.
