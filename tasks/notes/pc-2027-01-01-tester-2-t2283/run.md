# T-2283 in game: tester-2, 2027-01-01

Dev build of 02d6b0fd3 (calls itself v0.24.549), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, sends off, new recordings. All printed: `output.txt`; pieces: `tools/`, sent by `tools/do.sh <piece>`. Pictures: the run left, the replay right.

**The deciding steps 2, 3 and 4 pass.** Two things are left that they don't ask for: faults C and D below.

| Step | Result | Seen |
|---|---|---|
| 1 | Speed **2** bears out A's second cause | `Fire(Clone)` in the game: `main.simulationSpeed` 2, `startLifetime` 4, `duration` 10, no loop |
| 2 (decides) | PASS | Lit 11.810. From before the fire to 0.5 / 1.7 / 4.8 s after it: 5 / 17 / 20 particles; played 10 at 0.82 s, 20 at 1.82 s, 17 at 5.06 s. Inside it 1.7 -> 4.8 -> 1.0: 17, 20, 10. The bottle's flame is there at once (`molotov-jumped.jpg`); at 0.45 s the run's is a small one and the replay's 4 particles are not to be seen in the grass |
| 3 (decides) | PASS | Played in: one `Fire(Clone)`, the same object from light to end, its time only goes up (2.05, 4.06, 6.09, 8.51, 10). Read about once a second: a shorter flicker would not show. Paused in it: 20 particles at 4.0836, 1.5 s later the same, the pictures the same |
| 4 (decides) | PASS | GreenBush_337, three flames in the game and three `lit` in the file, one `burn`. Jumps to 0.5 / 1.7 / 4.8 s and 1.7 -> 4.8 -> 1.0: 4 and 5 / 16 and 17 / 20, 20, 20 / 9 and 10 particles; the bush's colour goes with it both ways (`bush-jumped.jpg`). Paused it stands still. After leaving no `Fire(Clone)` |
| 5 | PASS, the log line never came | 9 throws in 5 runs: 16 `Fire(Clone)` in the game, 16 `lit` in the files, each at the same place, none twice. Six on bare ground (1 each), one into a fern (3), one into a sapling and a fern 1 m apart (6, both with a `burn`), one that fell 6 m past that pair (1). The game was read for about 5 s after each throw, so a flame lit later would not be in its count |
| 6 | NOT PLAYED | |
| 7 | One clean start and one Quick load only, as asked | The start: the only error line is Steam's `SteamAPI_Init() failed`, known for copies. `restore e2e-t2283-ql` from 43 m away: `done in 173 ms`, `problems 0`, back at (652, 95.05, -695). Round 29 step 2 itself was not played |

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

## Sitting 10: NOT PLAYED

Tried at the end: the hands borrow round 35's local site, which has none of round 17's spots (`s-00000000ad01` and on), so `w17.online` waits 30 s and gives up. It needs a start whose site is round 17's. T-1101, T-2195, T-2197 and T-0922 are all still owed.

## For the next piece

- A flame in the game is `Pooling/Pool_Particles/Fire(Clone)003`, with a number; in the replay `Fire(Clone)` alone. `fires()` in `tools/hand.py` takes both.
- Plants near each other: (383.1, 75.2, 293.2) and (383.6, 75.2, 294.0); thrown from (383.3, 77.5, 279), yaw 0, 14 down, the bottle hits them.
- A replay played to its end has to be opened again before the next jump (`b4.py`'s first try read nothing).

## The PC afterwards

Started 14:48, closed by the script about 15:16. Steam running, not restarted. The saves against `C:\ForestCopies\keep-tester2-0101-s11`: 0 files differ or are missing (kept). Window size 2560x1664, as it was. None of the game's options were touched. Copy 2 holds both Dev files of 02d6b0fd3, no recording of mine is left in it. `game-copy.py off` run. The hands ended with exit code 1: the known 1920x1080 line.
