# The large raft, the moving bird, sitting 23 in part: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`. Dev build of 9de3f07d0 (136a4f6a6's sources); it still calls itself v0.24.557. Pieces in `tools/`, what they printed in `output.txt`.

## T-1210 look 6 (T-1214), a large raft with two oars: PASS

`RaftEx` put up on the water at (690, -320) is one raft with two oars already (`LargeRaftBuilt`, `_oarId` 0 and 1, one body); no `RaftOarEx` needed. It is in the start state, so from before the run.
Rowed from oar 0: (690.1, -309.7) to (684.8, -286.8), turned 97 degrees. Then from oar 1: to (662.4, -284.4). `large-raft.jpg`, run left, replay right of each pair: rowing and standing, both oars, the same picture; last one third person.
At both rests 97 half logs in the run and 97 in the replay, 144 things in each: one raft, nothing missing, nothing twice. 14 ropes turned 8 to 10 degrees, as many and as much as on 23 December; not seen by eye.
The watcher's own raft: where it was after ESC, to the centimetre. No warning.
How to row it: an oar's trigger is not at the oar but at `SphereCollider.bounds.center`, 5 m inboard. Stand there, then `GrabEnter` and E. Standing at `_driverPos` (a3, a4) or at the wait for the first move (a6) does nothing.
With looks 1 to 5 seen before (`-s24`, `-s25`), T-1214 is closed.

## T-2331, motion blur on, the replay PLAYING: PASS

A run at the shore (642, 61, 402.7), he stands still; its one recorded actor is not in the view. Motion blur High and active, 10 frames a second. `bird-blur-playing.jpg`, left to right, top to bottom: live, bird, empty, bird, empty, bird, empty.
- Live, an own bird moved 0.3 m a frame 5 m before him: drawn with long streaks.
- Replay playing, the same way: nothing. In the first of the three the bird's place was read after the picture, (647, 62.9, 402.8), in the middle of the view; in the other two the game had taken the bird back by then, so they count for less. `c-re2` (3 m/s by its body, place read on both sides): nothing either.
- `feather-smear.jpg`, left with, right without: in one picture of a bird moved by its body a small dark streak, smeared downwards. In another there, at the same place, two sharp feathers. So most likely a falling feather of the watcher's own world, as sitting 29 saw; not proved. Not the bird: that moved sideways.
Steps 3 and 4 of `T-2331.md` are seen with `-s27` and `-s29`. Closed.

## T-2251, real cannibals at him: PASS

- Round 35 step 6 is no proof as written: its "before" picture is taken with cannibals about and noclip not yet on, its "after" one second after noclip ended. He was bloody in it, and killed after the step. Its FAIL "nearest 3.4 m, want under 3" counts the height; flat it is 2.6 m.
- Noclip (`e7`): called after noclip was on, God mode off. One stood 2.6 m from him for 8 s (`noclip-cannibal.jpg`, left). `_Damage1` to `_Damage4` 0, health 100, no red in every reading and in the frames right after noclip ended. Within the next 3 s the same one took him to 20 and then 0, skin 0.8: it was really after him.
- Replay (`e8`): two at 2.6 and 5.2 m before WATCH, 7 s played: 0, 100, 0 in every reading; after ESC the same, no cannibal let in meanwhile (`after-esc-clean.jpg`). With them let in (`e7`, right) he is hit in the seconds after the replay, as he should be.
With steps 1 to 4 of 24 December, closed.

## Not played

T-2252 (a run in which a real one hits him), T-2297 (begins in Cave 2, first death in it), sitting 24. Room ran out.
For T-2252: `e7`'s `come()` and `F35.angry` bring a hit within 3 s; God mode off, health put back often.

## A fault a runner would notice

None found.

