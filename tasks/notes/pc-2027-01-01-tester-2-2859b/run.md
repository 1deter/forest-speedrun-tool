# T-2859 again, steps 0 to 3: tester-2, 2027-01-01

Dev build of 7f199f022, test copy 2, slot 5 (list looked at: ANONYMOUS), `alone` held, local site, a second start of the game. Both recordings were gone (the hands' clean-up), made anew. Printed: `output.txt`; pieces: `tools/`.

| Step | Result | Seen |
|---|---|---|
| 0 | PASS | `ForestOverlay.BushVisitor` has a capsule and a ball, both triggers; no `not as expected` line. Live, `Player_ID` / `Player1_ID` are the player's own SphereCollider (-22226) and CapsuleCollider (-22224); which comes first differs by plant |
| 1 bush (decides) | **numbers PASS, the played picture DIFFERS** | Table below, `doubletouched` True. Played: the branches lie otherwise than in the run (`bush.jpg`, upper right). Jumped to: as in the run. One playing only, the picture taken while it still played. Not known whether it was a fault or the moment of the picture. To repeat: play to the moment, pause there, then the picture |
| 2 sapling (decides) | **PASS** | The stem stands where it stood in the run (`sapling.jpg`: run, played, jumped and some 5 s on, jumped while playing) |
| 3 jumped to (decides) | **PASS against the run** | Paused, and some 5 s later, and while playing, both plants: the run's picture, nothing snaps. Bush from inside to inside, and out and back: the same. Only the bush's played picture is otherwise, see 1 |
| 4, 6, 7 | not played | |
| 5 | NOT READ | Seven seconds after ESC the watcher stood about 100 m off and the bush was not in the list |

| | frames a second | first force | second force |
|---|---|---|---|
| sapling, run | 250 | 0.952 | 0.952 |
| sapling, played | 264 | 0.931 | 0.941 |
| sapling, jumped paused / playing | 258 / 238 | 0.945 / 0.944 | 0.935 / 0.934 |
| bush, run | 248 | 0.484 | 0.512 |
| bush, played | 237 | 0.482 | 0.520 |
| bush, jumped paused / playing | 240 / 235 | 0.522 / 0.520 | 0.483 / 0.481 |

After a jump the two places are the other way round (the head's first). No error of the plugin in the log. Afterwards: game closed by the script, Steam running, saves unchanged, window 2560x1664, locks free, both Dev files of 7f199f022 in copy 2.
