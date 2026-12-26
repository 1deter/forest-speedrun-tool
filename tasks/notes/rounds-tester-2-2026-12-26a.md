# Rounds of the test plan, tester-2, 2026-12-25 / 26, sixth session

Dev build of 9f6c9ba27 (reads v0.24.516), game copy 2, slot 5, none with `--alone`. Every picture of a `look` line was looked at.

- **36, 1 1s 2 4 5: no FAIL.** T-1520 confirmed (the counts and keys over a blueprint). The mannequin did not come up this time.
  - 1g, 1h, 1sg, 1sh (the dock) not read, script fault: only leaves and a tree stand there before it, and bare ground counted as "not read". Mended in `buildings.wrong`; **1 and 1s played again: all right, the dock too.**
  - 2a, 2g, 5e by hand, as before.
- **30, whole:** the bush, the tree and the sapling cut, WATCH, FREE CAM and the cave door right. T-0975 confirmed. T-1210, T-1220, T-1228 stay open: a fern and the by-hand list (1f, 1m).
  - 1g: before its cut the sapling stands upright in the replay, in the run it is pushed aside by the runner. Same as 3a.
  - **3a, 3c, FAIL: the bush the runner stands in is flat in the run, and upright round the camera in the replay**, after 1.5 s played and after a jump back and 0.8 s. The visitor stood 1.25 m from the bush's middle, no warning. Played again, see below.
  - 1l: his own tree is a stump: the run cut it in the same world, so "whole" is the script's mistake.
  - 2a not read, script fault, mended: a berry bush has three pickups at one place, so a taken one looked not taken; the meadow holds no mushroom now, a marigold and a rock are taken too.
  - 4: run and replay alike, the notch can't be made out at 35 m; T-1369 stays open (a spot started by a pickup is not in the round).
  - 5b: at 21.4 s in the cave the run's picture is almost black, the replay's shows the walls and the axe. Shot 10 s after the door, the eye's getting used to the dark may be all of it; not looked into.
- **33, whole:** what each broken fire, head effigy and skull lamp leaves is right in the pictures, with ReplayBuildingScene off too. No task closed.
  - **1a, FAIL inside a line that says NOT READ: a fire built and lit in the run (FireRockPit, 31 s) lies in the replay without flames and smoke**, 4 things missing (Smoke, P_FireMain, P_FireMain_Horizontal ...), seen in the picture too, 0.5 s after a paused jump. The two lit before the run burn after the same kind of jump. Not played a second time.
  - 1a, 1ga not read, script fault, mended: bare ground after a break (`-gone`) counted as "not read".
  - 1e, 2wc: script faults, mended: the run itself broke the fire and burnt the meat in this same world, so they stay so after the replay.
  - 2b: script fault, mended: the piece's age is `_doneTime` + now - `_startTime` (Game/FoodKeeper); only the last part was read.
  - 1pc: script fault, mended: `_recordBuildings` is a plain bool.
  - 2cc: raw meat on a fire that is out was cooked after 67 s in the game's own time too, before any RESTART. So the line's expectation is doubtful; not mended.
  - 3c: `enableEffigy.lightBool` False after the replay; not read before it, so it may be no fault. Not mended: read it before the replay as well.
- **30, 2 and 3 again:**
  - **3a, 3c, FAIL a second time: in the run the bush is pushed to the right of the runner, in the replay its stems and leaves stand upright round the camera** (7.07 s, after 1.5 s played). No warning, one visitor. T-2295 has a FAIL in its evidence.
  - 2, the marigold right: stands, then gone. 2b FAIL: watched from 179 m the start line says 4 pickups changed, 1 found here, 3 "Not here yet"; the script wants all found at once, which may be too much before the meadow is streamed in.
  - **2c, berries: the berry bush the runner stands in is missing from the replay's pictures at 10.6 and 14.6 s**, 0.5 s after a paused jump over 180 m; the key and the round picture are there. Not looked into: a late load of the place, or a fault.
  - 2c, the rock was not taken in the run ("can't carry any more rocks"), a script fault, not mended: take something else.
  - T-1223 stays open.

## Still to play
`33` once more (all its steps; look at 1a's third-burns), then whole: `31`, `34`, `35`, `39`, `40`, `37`, `32`. After that `38 --only 1t 2 2b 2l 3 4`, `45 --only 4 5`, `47 --only 1`, `48 --only 2`, `49 --only 1 3 4`, `50 --only 1`, `18 --only 6`, `1 --only 5s`. None of these was begun.

## State
Stopped at the session's size limit (250k). Game 2 closed, its lock free, the copy given back (`game-copy.py off`).
