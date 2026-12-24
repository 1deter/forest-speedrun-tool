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

## Gate 2, T-2331 steps 1 to 4: one part FAILED, the rest passed as far as done, not finished
Left = hidden (`e2e-hitC`), right = control (`e2e-burnB`), replay paused, free camera (`g2.py`, `g2n.py`, probe An8).

| Part | State |
|---|---|
| 1 live bird 1.5 m before the camera, by day: not drawn, no shadow or hole seen | PASS (`shots/g2-bird.jpg`) |
| 1 its renderer on | PASS |
| 1 **its own materials at the end of a frame** | **FAIL**, below |
| 1 the run's own crow is drawn | PASS (`shots/g2-runs-own-crow.jpg`, 5 s) |
| 1 in a cave; before fog and sky | **not done** |
| 2 deer and rabbit with their shadows, a fish, a goose flock | PASS (`g2-deer-rabbit.jpg`, `g2-fish.jpg`, `g1-geese-*.jpg`) |
| 3 ESC: log line, 50 of 50 animals with the same renderers and materials as before | PASS |
| 3 RESTART, a Quick load, the title and a load | **not done** |
| 4 no recorded animal: `not touched`, live animals drawn | PASS |

**The failed part** (probe An9): at the end of the frame the see-through material is still on, 496 of 496 frames (free camera, paused) and 380 of 380 (`_camView` set to `First`, which is no such view, so the free camera too, playing), and in 115 physics steps; own again in every Update and LateUpdate.
Per camera: `Sunshine Cascade Camera 0` calls onPreCull and never onPostRender, so `ReplayAnimals._by` stays that camera, no later `AfterDraw` matches, and only `Hold()` in the next Update puts the materials back.
Nothing wrong was seen from it. The risk, not seen: game code that reads `Renderer.material` in a physics step gets a copy of the see-through one, which `PutBack` doesn't know.
Coordinator, 17:15 UTC: does not hold v0.24.508, the fix goes to v0.24.510.
My message to the coordinator called the 380 frames "runner's eyes"; they were not.

Not a fault: in WATCH of `zz-c` the watcher's live cannibals are drawn (`live enemies not touched (the run recorded none)`).
No exception in the log but three of my own probe's calls (no prefab `fish_medium`).

## Gates 3 to 8: nothing done

## End
v0.24.507's release files, config, patchers, all saves, `runner.txt` and `steam_appid.txt` compare equal to the start; borrowed save and runs out; my game closed, no server started, game lock freed, `alone` never taken, no real input sent; registry 2560x1664 (tester-2's game was up and may write its own); Steam running. Nothing sent to speedrun.com or the live site.

## Set up again
Scratchpad `C:\Users\<user>\AppData\Local\Temp\claude\s\063503476053\scratchpad`; its tools point at the checkout `intelligent-bouman-34921c` (bridge server and local site built there).
1. `t\dll\dev508` the Dev build, `rel508` my own Release build of the same commit (gate 7), `rel507` the released files. `bak` = the PC as it is now, `python restore508.py go` puts it back (take the borrowed Slot1 out of folder 0 by hand).
2. `slot1-out` to `0\SinglePlayer\Slot1`; in `t\tools`: `bash tc.sh http://127.0.0.1:9`; `python cfg.py set Runs.RecordActors=true`; `bash dep.sh dev508` (to the title, 20 s). **Read the slot list (`sl1.py`) before `python load.py 1`.**
3. Runs: `e2e-hitC`, `e2e-burnB` from `C:\ForestCopies\t70\un` (the `.run`), `zz-c` from `keep\1n`, each into `runs\<spot>` **with its `runner|` line taken out**, or WATCH says "no comparison run"; spots: `segments\e2e.txt` of copy 2 as `zz-e2e.txt`, `keep\1n\zz-c.txt`.
4. The probes are in `an\out`; `lp("An8")` loads one. Pinning works for birds only: a land animal's body does not follow its root, so `near()` takes the camera to it. The views are `FirstPerson`, `ThirdPerson`, `Free`.
5. The cave: pin the bird, then jump `zz-c` to 28 s. Once there were no live birds left near by (`Pin` said "none") after the own body had been in Cave 2; a fresh load should bring them back.
6. `e2eall.sh` is gate 3 (needs `lsite.py`, port 5084). For gate 5, `e2e-seamT` is only in copy 2, packed; unpack it first.
