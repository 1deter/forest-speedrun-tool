# PC tester-2, 2026-12-22 03:41 UTC on

Game copy 2 (C:\ForestCopies\2), Slot 4, the Dev build tester-2 left there (PR 103 + 108 with main merged). Bridge and a probe DLL only: no real input, no plugin code changed.
Follows `pc-2026-12-22j-tester2`. Steps are the list in docs/decisions.md *Replays: enemies, animals, the boss and breakables* (`claude/project-thread-8ylfrp`).

**Done: steps 2, 4 and 9 (gaps listed under each). Partly: 3 and 5. Not started: everything else, see *Next*.**

## Step 2: a live cannibal
- The Animator is on the child `mutant_male_BASE` / `mutant_female_BASE`, local position (0, 0, 0) and never off the root while moving. The **root carries the position, the animator's object the yaw** (root yaw stayed 0; up to 131 degrees apart).
- One controller for all 14 seen, male and female: `maleMutantController`, 2 layers (Base Layer, ClientPredictionLayer), **19 floats**, 68 bools, 16 ints, 8 triggers. 445 clips, **no AnimationEvent on any**: events come from the `MecanimEventEmitter` script, which a strip removes.
- **`Animator.speed` was 1.2** on the male measured (the only one read), see step 4.
- Reading layers + floats: 0.002 ms per cannibal a frame, worst 0.05 (probe, rough).

## Step 4: a copy without AI: works, with one change to the plan
- Source `mutant_male` / `mutant_female` from the pool. Removed 186 of 481 (male) and 144 of 305 components, **0 left**; 7-18 ms per copy. Unity logs `Can't remove Seeker / Rigidbody because ...` when the order is wrong: use `ArmsReplica.Strip`'s order.
- No other error or warning in the log. `fireEvents` was off on the copy. Nobody listened for sound.
- Outside a crossfade hips and legs match to 0.0-0.2 cm. Spine, head and arms differ by ~5 cm on average in idle and scream states, up to 29 cm at the eyes: probably the game's scripted head-look (not read in IL); accepted in the plan.
- **Crossfades were wrong with `ArmsReplica.PoseLayers`' method: up to 43 cm mean per state.** Cause: the recorded clip length has the live animator's speed (1.2) in it, the copy runs at 1, so the next state's start time in seconds is 1.2 times too early.
  Fix, proved: put `Anim.speed = 1` before the `Update(0)`, read the copy's own `GetCurrentAnimatorStateInfo(l).length`, then `CrossFade(next, Step / p / length, l, NextTime - Step * NextRate)`. Same frames, legs and hips: **0.0-0.5 cm mean, 1 cm worst, over 15 states** (`crossfade.txt`, second number of each group; the first is the old method).
  With speed 0 the length reads as infinite and the fade snaps.
- **The player's copy has the same code**, so it has the same fault whenever the player's animator speed is not 1. Read in the code only; worth a look in PR 117 and T-0977.
- Posing costs 0.32-0.36 ms per copy a frame (rough), so 3 attackers are ~1 ms. 16 would be ~5 ms.
- Picture: `copies.jpg` (each pair is a live male and its copy).

## Step 9: breaking a panel from outside: works
- `CutDown` by reflection with `PickupKeeper.Armed` and a `PanelKeeper.Snapshot`: 0.2 ms (1.3 the first time), three pieces fly, `event:/physics/wood/wood_small_break` started and PLAYING.
- `Restore(snapshot, true)` 0.6 ms: panel back at the same place, health 50, same list index, colliders and renderers; pieces gone. Break and restore 5 times over, same result (`panel.jpg`).
- **36 panels are not in `CoopWoodPlanks.Planks`** (`CIE_Props/CIE_LowerRoom/Plank2 ...`, around (-1297, -181, 1225), health 0). `Snapshot` and `Restore` only walk that list, so one of these **stays broken** (tried on one). The replay needs its own put-back for them; the savestates' quick load uses the same keeper, so it should have the same gap (not tried).
- A panel has no index there: record place, index -1.
- Other breakables loaded at that spot: `BreakCrate` 171, `BreakStoneSimple` 81 (breaks by `Explosion`; under `CS_Props/CS_FinalStretch`, `C8_Props`, `C6_Props`). Which of them runs use was not read.

## Seen on the way
- **Step 3 (partly):** kinds seen were skinny and regular only. Same prefab and mesh; differences are in the material (`EnemySkin_MaleSkinny`, `EnemySkin_FemaleSkinny`), a property block, 28 blend shapes (values differ per cannibal), a held weapon, hair on females. Scale 1.03 male, 1.05 female (`looks.txt`). **`storeSkinnyBool` was True on all 14, also the regular ones: do not use it for the kind.**
- Far cannibals show no renderer at all (off at 421 m, on at 8 m; the distance between was not looked for). Read the look when they are near, not when they enter the list.
- **Step 5 (partly):** `EnemyHealth.Hit(1)` on three sleeping cannibals left them at -57 / -57 / -62 and out of `activeCannibals`. Why one point does that was not read. The body swap was not watched.
- **Step 8, IL only:** `mutantController.removeAllEnemies()` exists; `Cheats.NoEnemies` and `disableAllEnemies` are read by `setupFamilies`, `updateSpawns`, `updateCaveSpawns`. Not tried.

## NOT CHECKED in steps 2, 4, 9
- A female moving or fighting (the one copied was 421 m away with no renderers); pale, painted, leader, fireman; animator speed of others.
- The corrected fade on the 0.5 s late copy: it was proved in the same frame as the live one. The late copy was measured with the old method only.
- Layer 1 in use (its weight was 0). A break while a replay is on. Listening to any sound.

## Next, in this order
1. **Step 7, the boss.** Slot 4 loads in the lab at (53.9, -386.8, 1319); no `setupGirlMutant` and no boss were loaded there, so go nearer her room first (scene `endgame_animPrefabs`, she appears within 350 m of `girlTransformPrefab1`). The probe has it ready, untried: `RD<n>Boss` `Where`, `Log <file>`, `Dump <file>`, `RealPrefab`, `CopyLive`, `Dress`, `Compare`, `SameController`, `UseController`.
2. **PR 117 at 042f89bc** (T-0979, coordinator 03:51): the nine steps in its body, least certain 3 (see-through against sky and water) and 7 (the figure in the Views preview); screenshots of the ghost standing, running and in a cave (the user asked); e2e without runmode. On the same build T-0977: play the online run on the andromeda bridge spot by sxczurass and say what looks wrong in the animations; upload nothing.
3. Steps 8, 3, 5, 6. 4. T-0974. 5. T-1055. 6. PRs 103 + 108 and their e2e (not run).

## Tools
- `C:\ForestCopies\t8\tools`, `rprobe`, `out` (copies in `tools/` here). `ldr.py <n>` builds `R.cs` as class `RD<n>` and loads it; take a new number each time (last: 11). `mcp.py` has the checkout path at its top.
- `go.py activeCannibals <i> <dist> RD<n>`; `RD<n> Wake activeCannibals` wakes those within 60 m and gives them 100,000 health; `CopyPrefab`, `DressAs`, `Follow`, `StatTo`; `RD<n>Cmp Begin / Out`; `RD<n>Pan Find / Snap / Break / Back / Lamp / Listen / Playing`.
- `Cmp` and `Follow` set the live animator to AlwaysAnimate: off screen its bones freeze and the comparison is worthless.
- The panel row used: `tp 45 83.5 668.9 270 10`, panel (39.47, 82.01, 668.9).
- The session starts with a large context: these three steps took it to the 250k cap.
