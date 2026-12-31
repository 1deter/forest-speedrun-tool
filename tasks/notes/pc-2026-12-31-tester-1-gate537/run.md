# The game test for v0.24.537 on 86f03eefc. "tester-1", 2026-12-31, 08:17 to 08:35 UTC

Dev build of 86f03eefc, main install, ANONYMOUS slot list seen before the load (slot 5 of folder 0), uploads and sends off, `RecordActors` on.
`output.txt` = what the pieces printed (long lines cut), `tools/` = the pieces (`play-hands.py do`; p0, q1, a1 as one, b1, b2 ... b8, c1 + c2, c3, g2, g3, h1, h2, L, M).

| Step | State |
|---|---|
| R1, own burning cannibal, a run that recorded none | **PASS** (`R1.jpg`): no flames in any picture of six WATCHes, two of them followed to 14.5 s. In the first the flames' own objects were read: there with 60 to 100 particles to 3 s, their renderers off. Log: `live enemies 28 hidden ... (the run recorded none)` |
| R2, own living cannibal, no start state | **PASS**, twice (`R2.jpg`): not drawn, the same place to the centimetre through the replay (9.6 s and 6 s), so it does not come. After leaving it is there and moves: 22 m and more in the first; in the second it moves from 0.6 s on, the other cannibal goes 9 m in 2 s |
| Own cannibals and animals back and moving | **PASS**: 28 of 28 and 32 of 32 cannibals switched on again (log), animals drawn again; of the two animals near, the one that moved before the replay moves after it (1.0 m in 2 s), the other stood still before too. Left by the camera's switch, which ends the replay as ESC does; the ESC key itself was not pressed |
| R3, a burning copy after a jump | **PASS, not worse** (`R3.jpg`: run, jump, played up to it): about as thick as in the run or thinner, behind the body, not beside it. Several burning at once and the bar dragged (`R3b.jpg`): on the bodies; in one jump a small pale patch of flame stands to the right of the body, gone after a drag; close to the camera a drag shows somewhat more fire at the left than the run |
| Start and loads | **PASS**: clean start, first load, four Quick loads in place in 199 to 205 ms, a Full load in 10.2 s (my 3 s wait in it), two RESTARTs in 196 and 199 ms, all 0.00 m off. No exception, no error of the plugin's. Unity's own two lines are the known ones (`SteamAPI_Init() failed` from an exe start; `GameObjects can not be made active when they are being destroyed` at the Full load, noted since v0.24.515) |

## Seen besides: the BODY of the watcher's own dead cannibal is in the replay (`body.jpg`)

- **With a start state, once in six WATCHes**: the burning cannibal died about as the replay began; from the second picture (4.5 s of the run) to the last (19 s) its burnt body lay
  in the replay, which the run did not have. Gone after leaving. Five more tries, three of them made to die at that time, did not show it, so what decides it is not known.
- **Without a start state, both times a body lay in view**: a body that lies there before WATCH stays in view. `mutant_male_Dummy(Clone)`, its renderers on during the replay (I had moved it into view by hand).
- By the code this is not new: `ReplayEnemies.Hide` takes the living from the game's lists; neither v0.24.536 nor this commit names the bodies there. Not played on v0.24.536.
- T-2177's list says "the watcher's own cannibals ... seen in a replay" hold the release. Whether a dead one counts is the coordinator's call.

## Faults of mine

- The first start (slot 1) loaded nothing: folder 0 has only slot 5. `play-hands.py do` then waited its whole 9.5 minutes, because it does not see that the hands are gone; `tools/do.sh` gives up when they are.
- In `R3.jpg` the cannibal stands lower in the run than in the replay: I had set its root's place by hand, which leaves its body behind. In the runs without that (`R3b.jpg`) run and replay agree.

## The PC afterwards

v0.24.536's release files are back (sums equal to the release's), denis's config (117 files) and patchers equal to the start, the save folder unchanged (0 of 48 files), window size 2560x1664.
Game closed by its own exit, Steam runs and was not restarted, all locks free, `game-copy.py off` run, `runner.txt` lists the live site alone. Nothing sent anywhere. No crash.
Pictures, log and the kept files: `C:/ForestCopies/t130`.
