# PC tester-2, 2026-12-22 05:07-05:26 UTC: PR 122, PR 117, VirtualCursor

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22o-tester2`. No plugin code changed.

## PR 122 at 0f9350a1 (T-0970, T-1102): passes, e2e 6/6 (no runmode)
- Edit HUD in a replay: no "Replay ..." line. The bar's speed went 1x, 2x, 0.25x with Edit HUD open (through the clock's `Faster` / `Slower`).
- Playing replay: Inventory, SurvivalBook, Take, Use, Jump, Crouch, Lighter, Fire1 over the bridge did nothing. Paused one: Inventory, SurvivalBook, Jump. After it Jump, Inventory and
  the book worked and a second WATCH started.
- NOT CHECKED (tester-1): real keys, a real Esc (ended through `EndReplayCamera("Esc")`), the pause menu over a replay.

## PR 117 at dbe47bc6 (contains PR 118): three faults, e2e 6/6 (no runmode)
### Faults
1. **T-0977 is not fixed: run 527 still shows a raised empty fist** (`r527-lighter-missing.jpg`; 5, 30 and 60 s, at rest and playing, FIRST PERSON and CHASE).
   The lighter model is on, its holder `leftHandHeld` is off. Read at 5 and 30 s (`r527-left-arm.txt`): the copy's layer 3 plays `lighterIdle`, tag 1416100897,
   **and is in a transition to a state with the idle tag**. `ArmsReplica.LeftHand` takes "in transition to idle" from the copy's own Animator, so it switches the holder off.
   Likely, not proved: the copy's controller starts that transition by itself, because its parameters are not the run's.
   Fix idea: judge by the recorded layer (its state, and its next state only if the run recorded one), not by the copy's `IsInTransition`.
2. **Finished stairs keep the blueprint's logs.** The run has a `bp|` line for the placed stairs, none for the built ones. The game picks the planks at random again when it
   finishes, so in the replay 9 of 11 parts are another plank model (`Half_Log_01_low` where the real ones are `_02` / `_03`) and the 2 main logs are up to 3.9 cm off. Small to the eye.
   Cause (IL): `StairsArchitect2.OnDeserialized` calls `CreateStructure(false)` and only **then** puts `_stairsRoot` under the building, so
   `BuildWatch.PiecesPostfix` finds no logs. The dock, coaster and crane `OnDeserialized` have the same order (not tried in game).
   Fix idea: read a frame later, or read the class's own root.
3. **The Views > REPLAY preview is now too bright** (`preview-too-bright.jpg`): head, arms, shirt and cabin burnt out to white. It was too dark before.

### Steps
| Step | Result |
|---|---|
| 15 new run with wall, floor, stairs, two fence pieces, log cabin | drawn from their logs, no neighbour's logs. Nothing under "not found". Every part against the real building: wall 5/5, floor 7/7, fence 4/4 and 4/4, cabin 115/115, all within 0.8 cm; stairs: fault 2 |
| 15 an old run's wall keeps its box | the log says 88 of run 527's 175 buildings are boxes; not looked at |
| 3 opacity 50 | PASS by day: solid, blue tint, hair there, buildings tinted (`opacity-50.jpg`). Water, a cave, beard from the front: NOT CHECKED |
| 5 live ghost | shown at 10.3 m and 6.0 m, hidden at 4.2 m (`live-ghost.jpg`). The exact distance it comes back at: NOT CHECKED (the ghost had moved on) |
| 12 preview | FAIL, fault 3. Only CHASE, FIGURE, opacity 100 looked at |
| 16 run 527 | FAIL, fault 1 |
| 17 upright | PASS with the live body tilted 45 degrees by the probe just before WATCH. A real cannibal's hit: NOT CHECKED |
| 18 live body | PASS: 10 renderers on, 0 in the replay, 10 after the plugin's Esc path and after `restart` (F7's action) during a replay. Real keys: tester-1 |
| 19 exit to title | `cutSceneAxeSetup.OnDisable` came in neither exit (one each, by `LoadScene TitleScene`). With a replay: 3 FMOD "Failed to unload" lines; without: 1. Not reproduced, so where it comes from is open. The pause menu's own exit: NOT CHECKED |

- Seen, not asked: the game's own "GATHER LOGS" list is drawn under the replay bar's key row and the two overlap.
- The ghost beside a real wall, for the user: `ghost-wall.jpg`.
- How the run was made: `build-run-steps.txt`. The floor and the stairs got their points from the probe (`RDaBu Points`), the finishing was `Craft_Structure.Build`; the floor finished by itself on placing.
- A ghost in a live run needs `select <spot>` as well as `restart <spot>`.

## VirtualCursor: `virtualcursor.md`

## Next, in this order (none of it started)
1. PR 117's next head when it comes. 2. Enemies in replays: step 3 (pale, painted, leader), 5 (the body at death), the rest of 6 (worms, instant-spawned cannibals, animals).
3. Regular / skinny cannibals (22l, step 8). 4. T-1055 live (candidates in 22n).
- From IL, for step 5: `EnemyHealth.Die` has two ways. Four type checks (not read which) lead to `deathBool` + `goRagdollSafety` after 6 s, or `metgoragdoll` and an immediate
  `Despawn` from the pool "enemies" (else `Destroy`). All others only get the FSM event `toDeath` (`deathFinal` true), a stealth kill also `stealthDeathBool`.
- From IL, for 3: `storeSkinnyBool` is written in one place, `mutantTypeSetup.storeDefaultParams`, from the animator's `skinnyBool`, a few frames after `OnSpawned` (`initDefaultParams`).
  `setDefault` sets `skinnyBool` itself, after a wait of its own; `OnDespawned` does not reset it. So a regular one from the pool could store the last one's value: a guess, to be read live.

## Tools and state
- `C:\ForestCopies\t13\tools` (from t12; `mcp.py` line 3 names the checkout), probe `t13\rprobe\R.cs` = `probe-R.cs.txt` here, last number 54.
  New: `acts.py <label> <actions..>` (presses each, prints view, height, crouch), `RD<n>Bu` (Clear, Make, Points, Place, Build, Match = replay parts against real ones, Put, Yaw), `RD<n>Rep` L3, Tilt, Up, Views.
- `At`'s opacity is 0..1 (not 0..100). Views: Chase, FirstPerson, Trajectory, Free. A clear flat meadow: (650, 95, -693).
- Runs: `t13\runs\b15.run` is the building run.
- Views' pages: `OpenTabAt debugview 0 null`, then `set _modules[debugview]._page 0|1|2`.
- Left: game closed, copy unbound, lock game-2 free, PR 117's Dev build in the copy, the spots as found, my run and spot removed. Saves backup: `C:\ForestCopies\saves-backup-t12-start`.
- `ReplayOpacity` in the copy's config was 100 at the start (a leftover; the scale is 0..1) and is 1 now, the default.
