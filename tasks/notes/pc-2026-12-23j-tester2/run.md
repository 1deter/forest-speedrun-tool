# PC tester-2, 2026-12-23: the rest of the building recorder's checks (T-1588), ee5fecee3 (Dev)

Copy 2, slot 5, 1920x1080, another game (tester-1's) open beside it the whole time. `RecordActors = true`. New recordings only. The task file is not touched: evidence is still to be recorded from here.

**Verdict: step 7 on water PASS, step 15 PASS. NOT TESTED: 8 (plain fire), 11 (time from WATCH), 16 (loose stones), 4 (frame times beside a raft and houseboat), 14 (whole test, size).** Stopped by the session's context cap, not by a fault.

## Step 7: raft and houseboat (`raft.jpg`, `houseboat.jpg`: run, replay, replay in third person; numbers in `s7w.txt`)
Both put down on the sea and rowed by the oar, straight and turning, at about 6 m/s; the raft also gliding at 3 m/s (its body given that speed) with the runner on foot, standing and walking.

| Replay | raft, furthest part from its place in the run | houseboat |
|---|---|---|
| paused at the run's moments | 0.025 m | 0.063 m |
| playing at 1x | 0.022 m | 0.063 m |
| playing at half speed | 0.017 m | 0.059 m |

- At 6 m/s one frame of the run is 0.03 to 0.06 m, so that is about how exact the measuring is.
- No part missing, none twice. The runner stands on both and moves with them, the oar is in his hands and back on its stand after.
- While he stands at the oar without holding it, the replay's list lacks one flat piece, `BillBoardSteer`: the game's own "take the oar" sign, not a part.
- On foot the replay's camera is 0.08 to 0.25 m ahead of the run's. On land (`land.py`) it is 0.12 to 0.14 m too, so it is not the raft's; not looked into.
- Recorder: 0.06 to 0.07 ms a reading; 3 of 1184 readings over 0.5 ms (worst 0.87) in one run, none in the two others. Another game was open, so this says nothing about step 4.
- Under water near the shore the plants of the run are missing in the replay (things far from the watcher's body, known).

## Step 15: racks, garden, drying rack (`bow-food.jpg`, `rack-armour-dry-garden.jpg`)
Everything was put on during the run and is in the replay, in its place.

| | Result |
|---|---|
| Weapon rack: bow, upgraded spear, flintlock | PASS. In numbers the bow is 0.18 m and the pistol 0.15 m off: both are skinned meshes, where the list gives the middle of a box and the two boxes differ in size. In the picture they hang the same |
| Mannequin: bone armour in three places | PASS |
| Food holder: two medicine bottles | PASS |
| Drying rack: two pieces | PASS |
| Garden: two aloe | PASS. Just planted they have size 0 and the replay leaves them out, as nobody can see them; half a minute later they are there with the run's size |
| Gate hit three times (by the test tool) | PASS, no part of it differs |

Animals, small sticks and stones of the ground differ, as before. No `goes without` and no `not in this game` in the log. Cabin hits and the falling wall passed with real axe hits at 9b17a2e09 and were not done again.

## Tools here
`g.py` and `lib.py` point at the worktree `priceless-goldwasser-342391`; change that path in `g.py`. Pictures and lists go to `tests/e2e/reports/t2`. `s7w.py` (rows both, then `s7wr.py` compares paused, 1x, half), `s7f.py` (on foot on a gliding raft), `land.py`, `s15b.py`, `s15c.py` (plants that grow), `s15d.py` (bow, food).

What was hard to find:
- Sea: stand at 690, 44, -320; `BuildProbe Make`, `Place`, `Build` put a raft or houseboat about 10 m further on, afloat. Oar: `RaftPush.GrabEnter`, then `press Take 3`; row with `hold Fire1`.
- `BuildProbe Make` / `Place` put a rack about 3.8 m nearer than its plot. Slot of the weapon rack: 1.2 m before it, 0.5 m over it; `_currentAddItem` 50 is the bow, then `press Craft 3`. Armour and food: from 4 m before the plot, `press Craft`.
- Sampling: clock, clock, then the list. The list takes 15 to 30 ms, so a clock read after it is late and shows 0.1 m that are not there.

## End
Game closed, copy 2 off, its lock free. Slot 5 equals the copy made at the start (`C:\ForestCopies\saves-backup-t48-start`), config unchanged, uploads off, speedrun.com key and site token empty.

## Next session
In this order: step 8, a plain fire by eye; step 11, WATCH to the first picture with `ReplayBuildingScene` on and off; step 16, five stones; step 4 beside a floating raft and houseboat (no other game, `alone` lock); step 14 if there is time.
