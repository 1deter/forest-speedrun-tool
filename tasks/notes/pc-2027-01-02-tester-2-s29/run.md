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

## T-2891 step 2, nothing missed: PASS

`all-blueprints.py --only Cross Wall Raft FoodHolder TrapDeadfall Fire`: 22 kinds, 21 built, used and broken. **Every building and every part of one is in the replay.** The recorder in that run: worst reading 0.422 ms, none over 0.5
(23 December, v0.24.496: 4.869, 4 over 0.5); sweep 130 met, asked 0.041, names 0.042.

Against the last such report (`../pc-2026-12-23h-tester2/report-short.md`), read part by part from the lists (`tools/cmp.py`):
- The nameless "missing" ones are the game's pick-up icons and prompts (`BillBoardStickSheen`, `BillboardPushRaft`, `BillBoardDoorLockPickup`, `BillBoardDangerZone`), not buildings.
- `RaftEx`: 14 ropes turned 8 to 10 degrees, as then; then also 157 parts too much, now none. `FireStand`, `TrapDeadfall`: fewer or none.
- New lines: `WallDoorway` after a blow: logs 2 to 3 degrees off (then the blow did nothing to it); `FirePlace`: two tortoises' shells and water quads (live animals); `WallEx`, `WallDefensive`: leaves, a pine's far and near model. None is a building not met.
- `WallDefensiveReinforcement` not built: the same exception as then.
- No blueprint has `FoodHolder` in its name (the game calls them `SnackHolder`, `MedicineCabinet`): the page's line was wrong. Both played afterwards (`blueprints2.md`): `MedicineCabinet` the same in every look, `SnackHolder` one nameless part too much after its use; the blow changed nothing on it.

## A clean start: PASS

No exception, no error and no warning of the plugin's but `FirstPersonCharacter not found yet` at the title; Unity's `SteamAPI_Init() failed` (a copy). An ordinary spot from 180 m off: RESTART 194 ms, Quick load 263 ms, nothing not found, axe in the hand, he walks 6.3 m (`restart-quick.jpg`).

## T-2891 step 3, the save's base: PASS

A run begun at the lake, 1100 m off (`Things.Count` 0), then `tp` to (645, 95, -703) and 4 s: 9 buildings, `_knownReach` 42, all nine of the save's. The gate 30 m away broken with `BuildingHealth.Collapse` at 11.95 s.
Its five spiked logs drawn there, run: 5 before, 0 at 21.0 s. Replay: 5 at 11.80, 1 at 12.20, 0 at 13.4 and 21.0; in the own game they stood (5), so the replay hides them. `gate-broken.jpg` (run left): the gate itself is behind leaves, the lists decide.

## T-1258, a bird that lands: PASS

`b5`, `b6`. A bluebird came down by itself 15 m in front of him, its script and body not touched. For the picture's sake the grass was off (`Terrain.detailObjectDistance` 0) and the game at a tenth of its speed from the moment it came down.
`landing.jpg`, run left, replay right of each pair: in the air, lower, touching down, standing 1 s later. Same bird, same wings, same place.
Run: (665.93, 94.31, -671.70) at 13.06 s ... `onGround` at 22.64 s, standing at (666.55, 92.70, -671.03). Replay at 24.38 s: (666.55, 92.70, -671.03), 0.00 m off. Played at 1x: comes down the same line (read ten times a second).
The places "off" by 0.7 to 0.1 m in `output.txt` are the 1.4 s between the picture and the reading, while it still sank.
Step 4's dark thing: the other way round here, in the replay and not in the run: a `Feather_High(Clone)` of the watcher's own world, falling (I-entry filed).

## T-2331, motion blur on: no fault proved, left open

- Replay paused, High, an own bird moved 0.3 m a frame across the view: picture with the bird and without it, **not one pixel differs** (`w-re2` / `w-empty2`); with None the same. The same bird live with High is drawn with streaks. `blur-paused.jpg`: live, empty, bird, bird.
  Whether the game works out any blur while it is paused was not proved.
- Replay playing, High, the bird at 3 m a second (`blur-playing.jpg`): in the first picture a faint grey smear right of the axe, near where the bird is. The run's own crow flies through that stretch (it is in the last picture, with no own bird there), so it does not tell.
Left: the playing case once more at a moment of a run with no bird near, e.g. a run at the lake's shore (642, 61, 402.7); birds are only there by day and after a while, ask for one first.

## Not played

The large raft with two oars (T-1214); sitting 23.

## Script

`look.py`'s film took 1 to 3 s a reading: too slow; `b5` asks for all in one go. A picture takes 1.4 s, so slow the game first. In a paused replay a body's velocity moves nothing (`m1`): set its place each frame (`m4`). `all-blueprints.py` leaves the game open: close it before `play-hands.py`.

## The PC

Game closed by the script, Steam running, not restarted. 0 of 48 save files changed (`C:\ForestCopies\saves-kept-s29`, kept). Window 2560x1664. Motion blur None and frame rate -1 as before. Both plugin files of 136a4f6a6's Dev build are in copy 2.
