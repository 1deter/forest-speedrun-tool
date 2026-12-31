# Small sessions A, B and C by script. "tester-2", 2026-12-31, from 00:38 UTC

Dev build of f6cec434b (it calls itself v0.24.530), test copy 2, slot 5, sends off. Every start through `tools/round-looked.py`: the round's own script, but nothing loads before the slot list was looked at. Each time ANONYMOUS, build id 12345678 (`slot-list.jpg`). Slot 1 showed a save at some starts and none at others: not this session's, only slot 5 was loaded. Whole output: `output-*.txt`.

| Step | Result | What was seen |
|---|---|---|
| A. 35 `7`, first play | PASS, T-1278 not told | copy of the boss alike at 8 moments (`boss.jpg`; out of view at the eighth in both), 0.19 m off at the most; no freeze with a turn of 45 degrees |
| A. 35 `7`, second play | alike in the pictures (`boss-2nd.jpg`); **line 7e FAIL** | she turned 163 degrees over the first freeze; her copy 0.56 m off at the most, limit 0.25, see below |
| B. 9 `3g`, twice | NOT READ | he flies, is cut loose, comes to rest by the same tree: no stagger, no high drag |
| B. 9 `2s` | first NOT READ (the axe did not come to the hand after `3g`), alone **FAIL as known** | the object is named, see below. The three pictures are black (`skull.jpg`): he counts as in a cave there |
| B. 10 `4e`, twice | NOT READ | the load of the save made in the lab never ends, see below |

## The boss's 0.56 m (T-1278)

`tools/boss-way.py` lists each reading (`boss-way-003804.txt`, `boss-way-004436.txt`). Right after the freeze with the turn the copy is 0.02 and 0.07 m off: it does not run on the old way. The 0.56 m comes 0.3 s later at 68 m/s, where it is 8 ms, and one reading takes 12 ms of the run's clock. With 6 ms (about a frame) taken off for all readings: 0.15 m there and 0.07 for the 0.34 at the sixth freeze; the first play gets smaller at most freezes too. The eighth keeps 0.31, its first reading spans 141 ms. So probably the script's clock. The offset was looked for after the result, so T-1278 is left open: a mend of the script (read place and clock in one frame) or a second opinion decides.

Beside it: a loose crate moved in the fight stands elsewhere in the replay than in the run (second play, moments 3 to 5).

## The skull on a stake (I-1653)

`C1_PROPS/C1_Entrance_Room/HeadOnStick_Camera`, scene `Cave_01_Props_Streaming`, tag BreakableWood, with `CutEffigy` and `spawnTimeout`. The swings take all its drawn parts (head, stick, two cloths, three rocks) and drop its `Loot` (sticks, cloth, rocks, skull). After RESTART its parts are not back; a skull and sticks to pick up still show.

## The save in the endgame (T-1408)

The step loads the lab by its trigger, saves at the lift and loads the slot. 25 s into the load: LOADING on black (`endgame-load.jpg`), `Scene.FinishGameLoad` false, he at (-711, -430.7, 967), `IsInEndgame` false, `EndgameEntrance/LoadEndgame` inactive; no more after 150 s. Not proved: the game waits for a lab that an inactive loader never loads, so the forced way in makes a save no runner has. A save made after a real walk in through the vault door would tell. The suite put the slot back both times.

## C, in part

| Step | Result | What was seen |
|---|---|---|
| 19 `6w` | water right; stairs in part; rope NOT READ | one run, 3.2 m up the stairs, 11.0 m down the rope, 11.2 m swum (`line.jpg`). Water: the line lies at the surface. Stairs: over the first boards (`line-near.jpg`), the upper steps are not in the picture. Rope: a slanting line in the dark, no rope in view, so nothing to compare it with |
| 58 `1`, 4 `4 4p` | NOT PLAYED | the session reached its size cap |

For the next play of `6w`: the stairs from further back, the rope with light and the rope in view.

Closed: T-1074 T-1075. Open with evidence: T-1278 T-1063 T-1408 T-1149. I-1653 has its object's name.

For the next tester: `tools/round-looked.py <round> --only ... --by tester-2 --slot 5 --wait 3000` in the background, `tools/look.sh <output> 45`, look at `slots-now.jpg`, then `play-hands.py ok`. `3g` before `2s` in one start spoils `2s`: play them apart. "The saved window size was 1920x1080" came at every start: the known reading from inside the app, not touched.
