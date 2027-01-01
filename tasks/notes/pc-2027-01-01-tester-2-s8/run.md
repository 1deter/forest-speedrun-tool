# Sitting 8a: tester-2, 2027-01-01

Dev build of 9fc1e6214 (version 547; it calls itself v0.24.546), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, local site. One start of the game, about 50 minutes. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>` from `tools/`.

| Task | Result | Seen |
|---|---|---|
| T-1630 | PASS, confirmed | Round 33 `1g`: head effigy and skull lamp, 0 meshes, flames or lights differ at four moments (`glow.jpg`; the run's dust is missing, particles are in no run since T-2608). A raft with a lit fire on it, the raft broken in the run (`BuildingHealth.Collapse`): the fire goes 1.04 to 1.08 s **after** the break in the run, its three flame parts 1.08 to 1.12 s after it in the replay (looked at every 0.04 s), none later (`raft-fire.jpg`) |
| T-1369 | PASS, confirmed | Spot with `start = item 57 change`, a stick taken by a real E: the watcher's own stick stands before WATCH and after ESC, not drawn at 0, 0.2 and 3.1 s (`stick.jpg`: wait, taken, replay at 0, at 3.1). A tree struck three times with the axe before the run: the same notch from three sides at 5 m (`tree5.jpg`: the tree at the capture twice, then run and replay) |
| T-1223 | in part, open | One liberty cap and one stick, WATCHed from 17 m, 60 m and beside: each stands until its take, gone after (`caps.jpg`: run, 17, 60, beside). Nothing was found by its scene object (0; "not here yet" for both). Owed: a second mushroom, a pot |
| T-2153 | 4, 5 (the end) and 6 seen, open | 4: WATCH from 99 m into the standing part: after 2 s the bush is pushed aside, and stays so; its branches spread otherwise than in the run (`bush.jpg`: run twice, replay at 2 and 3.5 s, own bush before and after). **An eye on that is owed**: does it count as "lies as in the run"? 5: ended while he stands in it: own bush upright, not cut. 6: a rabbit trap set on the way of a run without a start state: the runner passes 0.53 m from it, `sprung` stays false, the cage doesn't move. Owed: a Quick load during the replay, 3's rest, 8 |

## Seen beside it

- A rabbit trap put up by the probe has its cage at y 92.89. After a WATCH of a spot with a start state (the world is put back from a state) the same trap's cage stands 0.31 m higher and is tilted (`trap.jpg`), `sprung` false both times. Without a start state nothing moves. Which of the two is the trap as a player builds it was not looked at.
- A first try without room for sticks (`CAN'T CARRY ANY MORE STICKS`) doesn't start an item spot: 8 sticks were taken out of the bag first.

## The scripts

- `film()` waits for a first move; an item spot has no such wait. Piece 20 goes round it.
- Sticks lie elsewhere after a RESTART: look for one then, not before.
- `TreeHealth.Hit` by call brings the chopped model with no notch to be seen; three real swings do (21).
- Liberty caps in slot 5: (-399.9, 128.0, 1415.1) is taken by a real E of 1.2 s; (-399.7, 130.8, 1388.4) lies by a rock, no side tried reached it; (-435.4, 124.8, 1444.7) not tried.
- While the world waits for the first move, `tp` moves him but nothing can be built.

## Left

8b whole (T-2296, T-1552): not begun. Of 8a: T-1223's second mushroom and pot, T-2153's three above.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Save folder: 0 of 48 files had changed (`C:\ForestCopies\keep-tester2-0101-9`, kept). Window size put back and read: 2560x1664. Field of view and the game's other options not touched. Copy 2 holds both Dev files of 9fc1e6214. The round's one `PROBLEM` line (exit code 1) is the known one about 1920x1080.
