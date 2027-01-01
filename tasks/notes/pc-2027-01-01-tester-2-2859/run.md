# T-1254's second mend and T-2859 in game: tester-2, 2027-01-01

Dev build of 577aacfb5 (the coming v0.24.548, calls itself v0.24.547), test copy 2, slot 5 (the list looked at each time: ANONYMOUS), `alone` held, local site. Three starts of the game; the second ended by a slip in a piece (`SystemExit`), nothing was decided in it. All printed: `output.txt`; pieces: `tools/` (the ones that only looked for a sleeping family are not kept, their output is).

| Step | Result | Seen |
|---|---|---|
| T-1254 R1 (decides) | **PASS with a family that comes back whole** | The first RESTART after the slot, and the first after a Full load four times: 5 of 5 times all four asleep and laid as captured while the world stood, the last one 1.7 to 1.8 s after the placement (`sleep-clean.jpg`: the first after the slot, a later one, the first after a Full load, and the one of A) |
| T-1254 R2 (decides) | **FAIL, rarely** | 21 of 22 later RESTARTs: 4 of 4 as captured, 0.9 to 1.0 s. **One, the second after a Full load: all four awake and on their feet in the wait**, and still in the run. See A |
| T-1254 R1, R2 with a captured member that does not come back | **FAIL, 3 of 5** | See B |
| T-1254 R3 | PASS, in part | Nobody within 200 m: the world stopped 1.22 s and 1.38 s of game time after the placement. Sleepers near by, later RESTARTs: 1.20, 1.21, 1.40 s. Sleepers captured more than 200 m off as the only ones: not played |
| T-1254 R4 | PASS, once | First RESTART after a Full load with forward held: the clock ran from the first reading, he walked, `timeScale` 1 in all of them, no `the world waits` line |
| T-2859 1 (decides) | force PASS, picture not the same | Run 0.956 at 239 to 243 frames a second; replay played 0.941 at 253, 1.6 % off. The stem stands a little further right in the replay (`sapling.jpg`: run, played, jumped and 6 s on, jumped while playing). See C |
| T-2859 2 (decides) | **FAIL** | Watched from about 100 m: the branches lie as they did in the replay before the mend (sitting 8a's `bush.jpg`), not as in the run (`bush.jpg`: run twice, played, jumped). Run 245 frames a second, replay 230. The force is right: 0.479 in a second run, 0.476 in its replay. See C |
| T-2859 3 (decides) | PASS | Sapling, jumped while paused 0.948, the same 6 s later; jumped while playing 0.944. Bush: the same picture played, jumped and 5 s later; 0.476 both ways |
| T-2859 4, 5, 7 | not played | |
| T-2859 6 | in part | After ESC the own bush stands upright, no `bushes stay upright` in the log |

## A. The whole family awake, 1 of 22

The log: `23 of 23 placed`, `10 sleep blocker(s) cleared`, `0 of 4 asleep on their spot (4 still awake, sent to sleep), 0 of 4 laid down as captured`, spawned in 0.06 s. In the wait three are in `walkToNoiseSource`, one in `stop2`.
Guess from the names of the states, not proved: they heard the noise pulse that comes every 0.5 s before they had gone to sleep. The next 22 RESTARTs, 9 of them after three more Full loads, didn't bring it back. Whether the version before does it too was not played; the last tester had none in 13.

## B. A captured member that is not spawned

First start: three sleepers put near him, one other captured cannibal never came back (`15 of 16 placed`, `1 not spawned`). The placement then waits its whole 1.5 s, and the new bodies stand awake meanwhile. States read in the wait:

| RESTART | In the wait | In the run |
|---|---|---|
| first after the slot | `randomWait`, `heardPlayer`; the pose as captured | one got up and came to him: `6 of 7 asleep, 1 still awake` |
| second | asleep | asleep |
| third | `stop2`, `walkToNoiseSource`; bodies half up | one half up 5.5 s in (`sleep-missing-one.jpg`: capture, second, third, third's run) |
| first after a Full load | asleep | asleep |
| second after it | `stop2`, `randomWait` | one left |

There the log says `laid down` for all three near him each time, also where they were not asleep: lying is not sleeping. The mend could wait for the sleeping state too, not only for the pose.
A state captured later in that same world had one sleeper near: asleep 4 of 4 times, also with `1 not spawned`.
The sleepers were put together by hand (`sleepPos`, `switchToSleep`, moved asleep), so how often a player has such a state is not known. Which member was missing was not looked at.

## C. Why the plants still look different: the plant is touched twice in the run

`touchBendingCollisionGS` read while he stands in it:

| | `intialTouchForce` | `doubletouched` | `intialTouchForce1` | `touchBending1` |
|---|---|---|---|---|
| bush, run | 0.479 | **True** | 0.507 | **1** |
| bush, replay played / jumped | 0.476 / 0.476 | **False** | 0.511 | **0** |
| sapling, walked into live, axe / empty hands | 0.956 / 0.946 | **True** | 0.965 / 0.960 | **1** |
| sapling, replay jumped | 0.937 | **False** | 0.956 | **0** |

The game bends it a second time, about 0.3 m further in (first touch at x 451.25, second at 450.94). Not the axe: with empty hands, and only the player's own listener within 4 m, it is the same. So probably a second collider of his body, not looked at which. The replay's visitor touches once.

## The PC afterwards

Game closed by the script each time, Steam running, not restarted. Save folder: 0 of 48 files had changed (`C:\ForestCopies\keep-tester2-0101-11`, kept). Window size put back and read: 2560x1664. Field of view and the game's other options not touched. Copy 2 holds both Dev files of 577aacfb5. The round's one `PROBLEM` line is the known one about 1920x1080.

## Left

T-2153 step 8, T-1223's mushroom from another camera, 8b (T-2296, T-1552): not begun. T-1254: R3 with sleepers only beyond 200 m, 5 (a cave). T-2859: 4, 5, 7.
