# PC tester-2, 2026-12-22 05:37 UTC on: animals and worms (PR 119 step 6), PR 117 at f5d41073

Game copy 2, Slot 4, bridge and a probe DLL only. Follows `pc-2026-12-22q-tester2`. No plugin code changed. All of this was sent to the coordinator.

## PR 119 step 6: answered (`animals-worms.txt`)
- **Animals:** `PoolManager.Pools["creatures"]._spawned` had all nine kinds. The SceneTracker lists have only deer, rabbits, raccoons, boar, squirrels (`allBoar` / `allSquirrel` keep the despawned one, off). `allAnimals` stays 0.
- Position and yaw are on the Animator's transform, the root does not turn. `animalAI.animatorTr` is the root for squirrel, lizard and turtle: use `GetComponentInChildren<Animator>`.
- One layer each, the turtle two. `speed` is not always 1.
- Death by `Hit(500)`: off in that frame, `*_RAGDOLL(Clone)` as a new root, health full again (the turtle kept -495).
- The rabbit had run past my 60 m, so its Animator path, controller and scale were NOT read. (I told the coordinator they were cut from my output: wrong.)
- **Worms:** `mutantControler.activeWorms` = the single `wormGo(Clone)`. The tree and the walker have a hidden mesh of their own; what is seen is worms parented to their joints.
- NOT CHECKED: fish, sharks, birds, the worm angel, a worm's death, animals the game spawned itself, a stripped animal copy, death by arrow, fire or trap.

## PR 117 at f5d41073
| Look | Result |
|---|---|
| 1 run 527's lighter | PASS in FIRST PERSON at 5 and 30 s (`r527-lighter.jpg`). CHASE: seen from behind only, the body hides the hand |
| 2 finished stairs | PASS: 10 of 10 shown parts within 0.6 cm; the 11th mesh is a hidden navCubeCutter. Wall, floor, fences, cabin within 0.8 cm |
| 2 big floor (67 half logs) | all within 0.8 cm; no frame over 25 ms, in a run or outside one (tester-1's game ran beside it) |
| 2 dock | **FAULT**: recorded as `placed Dock`, `built Stairs`. The finished parts are right (15/15), but the blueprint stays on over them (`dock-match.txt`, steps in `build-dock-steps.txt`). Placed and finished by the probe, not by hand |
| 3 preview | **FAULT**: not burnt out any more, but too dark (`preview-now-8.jpg`: 100 above, 50 below; CHASE, TOP, FIRST PERSON, FREE). Tried live: sun 1.6 / side 0.8 looks right (`preview-lights-1.3-1.6-2-2.5-3.jpg`) |
| 4 opacity 50 over water | whole and solid, hair and beard there, skin blue (`opacity-50-front.jpg`); the deer-skin armour and the spear show little or no blue |
| 4 opacity 50 in a cave | whole and solid, dark as the cave is (`cave-50-and-100.jpg`) |
| 4 an old run's wall keeps its box | NOT CHECKED: run 527 has no wall (its 88 boxes are `Swap_Floor`) |
| e2e without runmode | PASS 6/6 (launch, restart, timed, restores, tabs, inventory_fps; the suite's own report) |

## Next, in this order
1. Regular cannibals back skinny from a savestate (item 2 of 22q's list, on 7d0d739f; the probe's `RD<n>Kd Roster`). Slot 4 had 13 active cannibals, all in the skinny list, right after loading.
2. PR 119 at its new head **7d0d739f** (four copy faults fixed; deploy it: PR 117's build is in the copy), in this order:
   - `[Runs] ReplayClearsEnemies = true`: where live enemies return after a surface spot restart, a cave spot restart and with STAY DEAD (matters most).
   - The panel break at its time, whole after a seek back and at the end.
   - The eight kinds against their copies again (`RD<n>Kd LookTest`, as in 22q: skin, hair, props, the pale tint); a copy has its animator and is posed.
   - Record a NEW run with cannibals near (`RecordActors = true`) and WATCH it: the copies move as recorded. Runs from an older head have the old look format and are ignored.
   - Known and not built, no faults: burnt shading, the corpse that stays, no `dead` mark for virginia, a baby or a blown-up fireman.
3. PR 124 (d42645ba, on PR 118): WATCH at the title loads the game and plays in the real world; ended: at the spot's start, armed; the recordings list's Watch and the replay action at the title say "load a game first".
4. PR 117's next head: the dock, the preview light. Then the rest of its "not checked" list (22p).
5. T-1055 (sounds, candidates in 22n), T-1048, T-1017 (22q, items 7 and 8).

## Tools and state
- `C:\ForestCopies\t15\tools` (from t14; `mcp.py` line 3 names the checkout), probe `t15\rprobe\R.cs` = `probe-R.cs.txt`, last number 74. `ldr.py` leaves the actor classes out by itself on a build without PR 119.
- New: `new.py <file>` (what was added since the last call), `lit.py` (preview lights), `RD<n>An` (Spawn, Roster, KillAll, InPool, Worm, Worms), `RD<n>Rep` Face, Lit, `RD<n>Bu Real <name>`, `RD<n>Fr` On, Mark (slow frames).
- The preview redraws only every second or so when nothing changes: wait 2 s before a shot.
- WATCH from the probe does not go to a cave: `restart` the cave spot first, else the cave is not there.
- Test spot `s-7e572a000001` "t2 meadow", start (650, 95, -693), end box at z -640; its runs are `t15\runs\b72.run` and `big72.run`.
- Left: game closed, copy unbound, lock game-2 free, PR 117's Dev build in the copy, the test spot removed (its text is above, to add again), `ReplayOpacity` 1. Runs of the test spot are still in the copy's `runs/s-7e572a000001`. Saves backup: `C:\ForestCopies\saves-backup-t12-start`.
