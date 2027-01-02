# T-2891's measurement and blueprints, a clean start: tester-2, 2027-01-02

Test copy 2, slot 5 (each list looked at: ANONYMOUS), `alone`. Dev build of 136a4f6a6 with the testers' notes merged in (no source differs); it still calls itself v0.24.557.
Pieces in `tools/`, what they printed in `output.txt`; `blueprints.md` is the script's report.

## T-2891 step 1, the cost: PASS

Windows of 7 s in one run, ms. "Before" is sitting 27's reading at the same places (`../pc-2027-01-02-tester-2-s27/run.md`).

| Where | `SampleActors` mean / worst | `SceneWatch.Read` worst | X, one question | Y, the names | met | `Things.Count` |
|---|---|---|---|---|---|---|
| shore, before | - / 0.983, 0.994 | 0.934, 0.941 | | | 114 to 122 | 9 |
| shore, search on | 0.025 / **0.258** | **0.072** | 0.066 | 0.009 | 293 | 9 |
| shore, held off | 0.023 / 0.109 | 0.008 | 0 | 0 | | 9 |
| shore, search on | 0.031 / **6.045** (see below) | 0.060 | 0.073 | 0.010 | 294 | 9 |
| shore, held off | 0.027 / **0.436** | 0.005 | 0 | 0 | | 9 |
| shore, 200 m away and back in the window | 0.029 / 0.221 | 0.087 | 0.061 | 0.010 | 297 | 9 |
| shore, a second run, four windows | 0.026 / 0.117, 0.132, 0.116, 0.140 | 0.061, 0.060, 0.059, 0.074 | 0.056 to 0.063 | 0.010 | 297 to 299 | 9 |
| pond, before | 0.037 / 0.893 to 0.960 | 0.855, 0.880 | | | | |
| pond, search on | 0.034 / 0.162, 0.165 | 0.073, 0.073 | 0.066, 0.069 | 0.010, 0.011 | 339, 340 | 9 |
| pond, held off | 0.033 / 0.155 | 0.012 | 0 | 0 | | 9 |

- The search: 0.93 ms at worst before, 0.06 to 0.09 now. `_knownReach` 42 everywhere. X is six times Y; neither is large. Which of the two it was before is not measured: with the old question gone only the new one can be read.
- Two windows of eleven were over 0.3 for a reason that is not the search: one reading of 6.045 (2.164 of it in `ActorReader.Read`, `SceneWatch.Read` 0.060 at worst in that window, and a fifth fewer calls in the 7 s),
  and 0.436 with the search held off. Neither came back in four more windows. What it was is not known.

## T-2891 step 2, nothing missed: PASS, `FoodHolder` not built

`all-blueprints.py --only Cross Wall Raft FoodHolder TrapDeadfall Fire`: 22 kinds, 21 built, used and broken. **Every building and every part of one is in the replay.** The recorder in that run: worst reading 0.422 ms, none over 0.5
(23 December, v0.24.496: 4.869, 4 over 0.5); sweep 130 met, asked 0.041, names 0.042.

Against the last such report (`../pc-2026-12-23h-tester2/report-short.md`), read part by part from the lists (`tools/cmp.py`):
- The nameless "missing" ones are the game's pick-up icons and prompts (`BillBoardStickSheen`, `BillboardPushRaft`, `BillBoardDoorLockPickup`, `BillBoardDangerZone`), not buildings.
- `RaftEx`: 14 ropes turned 8 to 10 degrees, as then; then also 157 parts too much, now none. `FireStand`, `TrapDeadfall`: fewer or none.
- New lines: `WallDoorway` after a blow: logs 2 to 3 degrees off (then the blow did nothing to it); `FirePlace`: two tortoises' shells and water quads (live animals); `WallEx`, `WallDefensive`: leaves, a pine's far and near model. None is a building not met.
- `WallDefensiveReinforcement` not built: the same exception as then.
- No blueprint has `FoodHolder` in its name (the game calls them `SnackHolder`, `MedicineCabinet`): the page's line was wrong.

## A clean start: PASS

No exception, no error and no warning of the plugin's but `FirstPersonCharacter not found yet` at the title; Unity's `SteamAPI_Init() failed` (a copy). An ordinary spot from 180 m off: RESTART 194 ms, Quick load 263 ms, nothing not found, axe in the hand, he walks 6.3 m (`restart-quick.jpg`).
