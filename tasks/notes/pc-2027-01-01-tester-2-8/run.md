# T-2858 and a clean start: tester-2, 2027-01-01

Dev build of 673e4c7d5 (version 547; it calls itself v0.24.546), test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone` held, address a local site. All printed: `output.txt`; pieces: `tools/`, started by `tools/do.sh <piece>`. One start of the game.

## T-2858.md: PASS

| Step | Result | Seen |
|---|---|---|
| 1 | CAN'T BE PLAYED | `e2e-547-flames`, `-flames2`, `-flames4` are no longer in copy 2. So the old build's fault was not seen again here, and that it is the equal times that made it stays concluded; step 2 stands for it |
| 2 (decides) | PASS | Six runs, each lit at another moment. Nothing burns in any replay before the lighting (looked at about 2 s and 0.1 s before the light call), three flame parts after it, as in the run. **Two of the six have equal times** (below) |
| 3 | PASS | The first run (equal times): played over it, 0 flames at 7.03, 3 at 7.43 (lit at 7.425). Jumps: gone at 6.92, 7.39 and 0.1; there at 7.47 and 9.43. After ESC the watcher's own fire as before: once lit (still lit), once not lit (still not, no flame drawn) |
| 4 | PASS | A suitcase near (952, -596) opened by the game's own call at 8.4 s: shut before, open after, run and replay alike (`case.jpg`). Its `Interior`: off 8.405, on 8.434, not equal |
| 5 (wanted) | PASS | `RecordBuildings` off, the watcher's own fire there out, times equal (second try: 7.645, 1 then 0): burns at 0.05, 5.48 and 7.14 s, full size, out after it (`fire.jpg`, below). The setting was put back: on |
| 6 | PASS | Lit before the run: burns from 0.05 s on. What burnt there was the watcher's own fire, which was lit as well |

`fire.jpg`: above the first run's replay before and after the lighting, below the put-out one before and after.

| Run | `wk` of `FlamesAll`: off | on | |
|---|---|---|---|
| f1 | 7.425 | 7.425 | equal |
| f2 | 7.427 | 7.437 | |
| f3 | 7.904 | 7.904 | equal |
| f4 | 7.971 | 8.001 | |
| f5 | 8.294 | 8.300 | |
| f6 | 8.636 | 8.642 | |

Lit, put out and opened by the game's own calls over the bridge, not by hand.

## Start and loads: PASS

A clean start; one state by a Quick load (2.2 s with the wait) and a Full load (8.3 s): he stands at the captured place to the centimetre after both, nothing in the log of either. In the whole game's log no error of the plugin. One exception of the game's own, `ArgumentOutOfRangeException` in `List<GameObject>.get_Item`, as the script took him from the far crate back (scenes streaming, an asset unload running): the known one (docs/game-notes.md). Else the known warnings: Steam not ready, HarmonyX's `isBatchMode`, `FirstPersonCharacter not found yet`.
