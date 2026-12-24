# v0.24.508 (T-2103), "tester-1", 2026-12-24 from 17:00 UTC

Main install, Dev build of 5952af4f4 (calls itself v0.24.507), exe start, saves folder 0 (the game's own path read back), slot 1 borrowed, sends off, site and speedrun.com keys empty, `RecordActors = true`.
Slip: the first load came before I had read the slot list. The game's own save path then read `...\TheForest\0\`, and denis's saves folder compared equal to the copy made before.

## Gate 1, T-2331 step 0: PASS
`tools/g1.py`, `g1g.py`, the probe An3 of `pc-2026-12-24s-tester2`; one sample a second, WATCH at x1. Hidden = `e2e-hitC` (recorded animals), control = `e2e-burnB` (`live animals not touched`), both unpacked with the runner line taken out.

Free camera at 690,110,-693, twelve live land animals asked for around the body, 60 s each. Samples more than 10 m from the body and behind it:

| | Hidden: animator off | Control: animator off |
|---|---|---|
| in the camera's view | **0 of 98** (boar, deer, raccoon, squirrel, three kinds of bird) | 0 of 66 |
| out of the camera's view | boar 9 of 9; birds 0 of 4 | boar 22 of 24; raccoon 0 of 2; birds 0 of 25 |

So the same rule of the game in both: a land animal rests only while nobody sees it. On the failed build it was off in nearly every sample. All moved; those that left the 90 m had run or flown off, as in the control.
Few samples of a kind behind the body: the animals wander. No squirrel or raccoon stood still in the replay.

Geese, a resting flock of five on the lake at 100,54,1035, the body in the water with its back to them: hidden 23 s, control 15 s, animator on in every sample, swimming in both; in the picture only in the control (`shots/g1-geese-*.jpg`).
Fish, three put in the same lake behind the body: hidden, the one in view swam, the two out of view rested; control, all three were out of view and rested. No fish in view in the control, so that pair is not compared.
Log: `live animals 26 not drawn during the replay`, `42 live animals are drawn again` (more came in meanwhile).
