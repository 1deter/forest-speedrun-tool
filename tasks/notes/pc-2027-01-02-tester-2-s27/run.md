# T-1255's run with the measurement (I-1284), and what was played of T-2331: tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at twice: ANONYMOUS), `alone`, two starts, 08:23 to about 08:42. Dev build of this branch: v0.24.556's sources, only notes and task files differ.
Pieces in `tools/`, what they printed in `output.txt`, every row of the measurement in `f1.json` and `f2.json`. The job was cut short by the coordinator: a release needed the PC.

## The slow reader: `SceneWatch.Read`, its search for buildings every 1.5 s

`c1`, one place (the lake's shore, 642, 61, 402.7), four windows of 7 s, one after the other; `_sweepNext` set far ahead holds the search off:

| Search | `SampleActors` worst | `SceneWatch.Read` worst | `ActorReader.Read` worst |
|---|---|---|---|
| on | 0.983 ms | 0.934 | 0.034 |
| held off | **0.100** | 0.005 | 0.032 |
| on | 0.994 | 0.941 | 0.048 |
| held off | **0.119** | 0.023 | 0.053 |

What was held off is the block after `_sweepNext` in `src/Game/SceneWatch.cs`: `LookNamedOnes` and `Physics.OverlapSphereNonAlloc` (50 m, every layer; 114 to 122 colliders found). Which of the two takes the time was not measured apart.

## The windows (ms; 7 s each; mean / worst)

The profiler's own report empties the table every 30 s, so a window with fewer calls was cut by it.

| Where | followed | `SampleActors` | `ActorReader.Read` | `SceneWatch.Read` worst | `TryTake` calls, worst |
|---|---|---|---|---|---|
| pond, under water (`f1`) | 13 | 0.0375 / 0.893 | 0.0051 / 0.069 | under 0.045, cut by the report | none |
| pond | 12 | 0.0386 / 0.914 | 0.0055 / 0.064 | 0.855 | none |
| pond | 11 | 0.0364 / 0.960 | 0.0047 / 0.070 | 0.880 | 1, 0.020 |
| `GEESE`, no goose there (`f1`) | 1 | 0.0246 / 0.581 | 0.0013 / 0.043 | 0.545 | 1, 0.026 |
| the same | 3 | 0.0267 / 0.621 | 0.0021 / 0.053 | 0.584 | 2, 0.024 |
| the same | 4 | 0.0291 / 0.570 | 0.0029 / 0.047 | 0.531 | 1, 0.022 |
| the same | 4 | 0.0296 / 0.617 | 0.0030 / 0.034 | 0.536 | none |
| the same | 1 | 0.0268 / 0.614 | 0.0021 / 0.041 | 0.562 | none |
| shore, 11 geese at 13 to 43 m (`f2`) | 10 | 0.0371 / 1.014 | 0.0044 / 0.037 | 0.951 | 1, 0.038 |
| the same | 12 | 0.0380 / 1.039 | 0.0049 / 0.089 | 0.986 | 1, 0.025 |
| the same | 14 | 0.0398 / 1.013 | 0.0054 / 0.059 | 0.994 | 2, 0.023 |
| the same | 16 | 0.0413 / 1.038 | 0.0059 / 0.060 | 0.974 | 1, 0.021 |
| the same | 15 | 0.0418 / 0.999 | 0.0060 / 0.054 | 0.936 | none |

- Limits: mean 0.05 met by all. Worst 0.3: met by the animals' own reader (0.089 at most), **missed by `SampleActors`** (0.57 to 1.04).
- `Membership`: 0.067 at worst. Every other reader: 0.127 at worst.
- `FindGeese`: the search took 21.6 ms. Read by making it search again (`_gooseCtrls` null), not at the launch's first time; 15 to 25 was expected.

## T-1255, step by step

| Step | Result | Seen |
|---|---|---|
| 1 | done | 352 rows; `overlay::Read` hooks 80 or so |
| 2 | PASS | back to the fish: `Fish.animator.enabled` False on 6 of 7 |
| 3 | 21.6 ms | above |
| 4 | animals PASS, `SampleActors` FAIL | above |
| 5 | PASS | a cod killed from above and a carp under water |
| 5a | answered | above |
| 6 | PASS, by a trick | a crow on the stones, its script off and its body held for the picture, else it flies off in under a second; then on again and `Hit 5`. No bird came in to land, so none was filmed |
| 7 | PASS | read in the replay, not in the file: at 14.2 s, four seconds before the turn, seven fish copies are there |
| 8 | PASS | live cod `temp_cod1`, carp `temp_carp_normal`, four small kinds: the copies have the same seven names. The killed cod ends at (724.71, 53.86, 400.91) in the run, (724.7, 53.9, 400.9) in the replay, 1 s and 5 s later (upright: known). The crow's copy is there before the hit and gone after it; the run has no body there either. `fish.jpg`, `bird.jpg`: run left, replay right |

Also seen: the feathers of a hit bird and the blood in the water are not in the replay (both known: decisions.md, I-1244). A plant at his feet on the shore stands differently in the replay than in the run (`bird.jpg`); not looked into.

## T-2331, motion blur: no fault seen, one clean picture of the deciding case

10 frames a second, MOTION BLUR High in memory, both put back (-1, None).
- The blur works: a turn with High has streaks, with None not; a live crow flying across has them too (`blur.jpg`, rows 1 and 2).
- In the replay with High a live crow, switched on and moving (646.42, 61.91, 403.29 just before the picture), is not drawn: no smear, no hole (`blur.jpg`, row 3 left).
- Row 3 right (None) does not count: that crow had been switched off by the game.
- A dark patch on the shore in the paused replay is not the hidden bird's shadow: with the bird at a second place or 180 m up not one pixel differs (`m3`).
One moving picture only, so the task is left open.

## Not played

T-1598 with the run file alone; the large raft with two oars (T-1214).

## Script

`f1` asked for the fish 1 s after the jump: they need some seconds, it waits for them now. `f2` is the second film: right after a load the geese are on the lake, later they are in the air and the debug values do not bring them down within a minute.
