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

## Sitting 7, what was left

| Task | Result | Seen |
|---|---|---|
| T-0953 | PASS for the long frames; the reload after a death can't be played in a spot | Run `e2e-58-perf2`, 42 s, sent to the round's own local site: on foot into Cave 5, then the game's own first death there (woken in Cave 2). The log's `Spikes` name six frames of 30 ms or more: 76, 181, 60, 488, 160, 230 ms. The summary's rows over 30 ms are the same six: 76.2, 181.0, 59.9, 487.5, 159.7, 229.6, in their areas (surface, cave05, cave02); `Load timing: hitch` 488 and 230 the same. Log and site both 23 hitches, 2 loads |
| T-2329 6 | PASS | Two Virginias, no armour, God mode off, his health read beside the run's clock all the time. Two marks at one moment: 100 to 16 (84) at 4.05, 6.60, 17.10, 18.05, 20.60. One mark: 42 each (7.55, 8.74, 10.08, 12.65). So it falls twice for two marks, **both are right**. An armsy's hits were single (45 each) |
| T-1179 | the wait PASS, **a sleeper stands: seen** | Two cannibals put to sleep where they were, 7 and 16 m off (`sleepPos`, `switchToSleep`; state `sleeping`; they crouch, heads down). Captured, RESTART: the log `the world waits with you (time scale 0)`; over 15 s places, turns and the picture the same (5 points of it differ). W: scale 1, the clock runs. But from the first picture of the wait on **the far one stands and the near one kneels, turned round**, with the state still `sleeping`; 4.7 s into the run the far one is bent over, going down. That is T-1254, open and seen again (`sleep.jpg`: before the capture, the wait, 15 s later, the run) |

T-0953, two things to know. The loads in the summary are `cave` 4.8 ms at 10.48 s and `cave` 492 ms at 22.90 s. The first is the crossing into Cave 5 alone: the 488 ms freeze of its unloading comes 2.1 s later and is a hitch row, not in the load's length. And no reload after a death can be in a spot's run: a reload ends the attempt (docs/areas/plugin-concepts.md, *Deaths*), so a `restart` load needs a run from a new game. The overlay's tick with and without the summary was not read.

T-1355's RESTART on ONLINE was not played (not possible here).

## The scripts

- `SendPerformance` is off in the copy, so a run holds no summary until `run_report.sending(r)` and `_perfOn` are set (13). What `r.set` changes goes back only when the hands end.
- Hit marks are in the run's file (`e|...|hit|`); the log says a hit once in 2 s. A packed run is read with `RunPack.Unpack` of the built `ForestOverlay.Data.dll`.
- Cannibals near him: round 35's `call` takes the distance; after `BB.clean` no family of the world is about. Pieces 12, 15 and 16 are first tries (no summary; health read with gaps).

## Left

T-1254 (open). T-0953: a run from a new game with a reload, the overlay's tick. T-1355's ONLINE click. Sitting 8: not begun.

## The PC afterwards

Game closed by the script, Steam running, not restarted. Saves the same as `C:\ForestCopies\keep-tester2-0101-8` (kept). Window size put back and read: 2560x1664. Field of view and the game's other options not touched. Copy 2 holds both Dev files of 673e4c7d5; sends off, tokens empty, the local site's line gone from the kept runners. The round's one `PROBLEM` line (exit code 1) is the known one about 1920x1080.
