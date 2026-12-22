# PC tester-2, 2026-12-22 03:57 UTC on

Game copy 2 (C:\ForestCopies\2), Slot 4, bridge and a probe DLL only: no real input, no plugin code changed.
Follows `pc-2026-12-22k-tester2`. Steps are the list in docs/decisions.md *Replays: enemies, animals, the boss and breakables* (`claude/project-thread-8ylfrp`).

## Step 7: the boss: a copy plays all of it
- Reached by `SceneLoadTrigger.SetCanLoad true` + `ForceLoad` on `EndgameEntrance/LoadEndgame`, then `tp -398 -348 432 180` (she appears), `tp -398 -350 404 180` (cutscene starts). The rooms are not drawn that way; she is.
- **One object from the seat to her death:** `girlMutant(Clone)`, same instance, all 17 renderers on from the start; animator `girl_base`, `girlController`, 1 layer, 10 floats. The first plan's "three objects" is wrong for her body.
- **The swapped-clips doubt did not show:** `girlController` stays the same controller object, a plain RuntimeAnimatorController, from the seat to the fight. A copy of `setupGirlMutant.realPrefab` made while she sat played the 65 s `transform` state and the fight. A copy of the live one made in the fight has the same controller.
- Copy cost: 611 components, 172 removed, 0 left, 6-7 ms.
- Pose: 0.0 cm on 314 bones outside crossfades (8,350 + 4,223 frames, 18 states). In crossfades 0.0-0.8 cm mean with the corrected method, up to 46 cm mean with `PoseLayers`' method (columns 2 and 1 of the fading group). One fade into or out of `idle1` was 103 cm off for at least a frame; not explained.
- **Her animator speed is 1 to the end of the cutscene and 1.2 in the fight**: the fault the corrected fade is for.
- **Her look changes:** the toy plane is hidden 56.4 s after she appeared (24 s into `transform`), scale 1.00 seated and 1.25 in the fight, one blend shape of `Womb_low` was 6 in the fight. When the scale changes was not read. So the look has to be recorded over time, not once.
- 0.5 s late, 12 m to the side: 0.16 cm mean, 35 cm worst (a toe in a fade).
- **Death:** `EnemyHealth.Hit(1000)`: animator off, 0.04 s later `girlMutant(Clone)` is gone, `girlMutant_RAGDOLL(Clone)` and `girl_Pickup(Clone)` are there. No death state plays, so a copy has nothing to fall with.
- Files: `cmp_transform.txt`, `cmp_fight.txt`.

## Step 6 (partly): babies
- List `Scene.MutantControler.activeBabies`, prefab `mutant_baby`; none of them in `activeCannibals`. Animator `baby_ANIM_base`, `mutantBabyController`, 1 layer, 9 floats, one renderer (`Baby_Skin` + property block). Speed 0.88 on the one read.
- Copy: 90 components, 40 removed, 0 left, 2 ms; 0.0 cm over 4 states, fades too; 0.04 cm mean when 0.5 s late.

## Step 8: keeping live enemies out: the game's own calls work, and a restore brings them back
- `Cheats.NoEnemies = true` then `mutantController.removeAllEnemies()` (a coroutine): 13 cannibals and 6 babies gone within 1 s, 0 `mutantAI` awake, none came back in 21 s (camp of two 23 m away, on the surface, day). `set_NoEnemies` only writes a static field: nothing saved.
- `NoEnemies = false`: still 0 after 5 s, the counters stay stale (`numActiveCannibals` 13, `activeSkinnyCannibals` 13).
- `restore` of the savestate made before: 13 again, the same places, 6 world spawners; the same 15 s later. Left over: `activeSkinnyCannibals` 14 instead of 13. The boss's babies did not come back.
- **The four regular families' cannibals came back as `skinnyMale` / `skinnyFemale`** (were `regularMale` / `regularFemale`). **Not settled whether the restore alone does it**: every later reading was after another restore. Test: load Slot 4 fresh, `List activeCannibals`, `capture`, `restore`, list again. `EnemyKeeper` reads the kind from `storeSkinnyBool`, which was True on regular ones too (22k), so it is likely, and then a quick load has the same fault.
- The numbers, line by line: `enemies.txt`.
- NOT CHECKED: in a cave (cave cannibals), at night, a fight going on, the renderers-off way (not needed).

## The player's animator speed
- **1 in all 51,307 frames logged** (the cutscene's end, her fight with knock-backs, two teleports, jump and landing, a restore; clips in `plrspeed.txt`). Not logged: a swing, a sprint, a climb (they need input). IL: no player script writes `Animator.speed` (of 40 writers only enemies, animals, fish, birds, cutscene and the co-op replicator); the player's 6 PlayMaker FSMs (1,098 actions) hold no action that sets it.

## PR 118 at 7f18070b (T-0975): the six steps pass
main was already in it. Runs watched: `WatchAttempt` called over the bridge (what the WATCH button calls), with the Cave 5 recording of 22j. For the exit a `cave-exit` line was added to a copy of that file at 7.0 s: not a real exit.
1. WATCH while standing in the lab entrance (cave state on): start restored in 142 ms, daylight, plays from 0:00. PASS
2. Dark at 1.76 s (`current cave none -> cave05`), light at 7.00 s; seeks 0.3, 4, 0.5, 8, 3 all gave the right state within a second. PASS
3. Esc: back at (53.9, -386.8, 1319.0), look and cave state as before. PASS (`pr118-1.jpg`)
4. Armed spot, WATCH, end: armed again, no split, no run from the put-back; leaving the start box started the clock. PASS
5. First-input spot: WAITING FOR THE FIRST MOVE shown again after the replay. PASS
6. During a run WATCH answers "A run is going - finish or abort it first."; the replay key refuses too; the clock ran on. PASS (`pr118-2.jpg`)

**Seen, not one of the steps: the runner's own body stands in the picture.** The restore leaves the live player at the spot's start, so in CHASE the first moment of the replay shows their real body with the ghost inside it (`pr118-1.jpg`, top left, 0.3 s). Before this PR they stood wherever they had pressed WATCH. It should be hidden while the replay is on; with PR 117 there would be two people in one place.
The key's refusal during a run says "no comparison run yet" when the spot has none, not that a run is going.
- An endgame entry (a line added at 3.0 s) loaded the lab in the background: `endgame_streaming` and `endgame_animPrefabs` in, longest frame 685 ms; the put-back to the surface left the endgame. That the picture then shows the lab was not looked at (the path does not go there).
- **e2e, all but runmode: 6/6 passed** (launch, restart, timed, restores, tabs, inventory_fps), slot, config and uploads as before.

NOT CHECKED: a real click on WATCH, the real Esc key, a real cave exit, a start state in a cave or the lab, watching the comparison run.

## Next, in this order
1. **PR 117 at 5dd01b54** (player model, real building models, crossfade fix): the steps in its body, 10-14 new. Least certain 3 (see-through against sky and water), 7 and 12 (Views preview), 10 (buildings moving by themselves). Needs a recorded run that built a few things. Screenshots of the ghost standing, running and in a cave (the user asked). Step 14, the player's animator speed: above. e2e without runmode. Then T-0977 on the same build: the online run on the andromeda bridge spot by sxczurass, read only.
2. Enemies: step 3 (pale, painted, leader, fireman), 5 (a death watched), rest of 6 (worms; animals: `Scene.SceneTracker.allAnimals`, `allDeer`, `allRabbits`, `allBoar`, `allRaccoons`, `allSquirrel`), and the regular / skinny question in step 8.
3. T-0974. 4. T-1055. 5. PRs 103 + 108 and their e2e.

## Tools and state
- `C:\ForestCopies\t9\tools` (`mcp.py` has the checkout path at its top), `rprobe\R.cs` (`tools/R.cs` here), last number 22: `python ldr.py <n>`, class `RD<n>`.
  - `slot.py 4` loads the slot from the title (13 s). `bx.py <dist> <n>` faces the boss.
  - New in the probe: `RD<n>Bx` (boss look, hurt, lamp, follow), `RD<n>En To <tag> <file>` (enemy counts), `RD<n>Plr Log / Out` (player's animator speed), `RD<n>Rep Watch <file> <spot id|none>` / `Seek` / `Stop` / `State` (a replay without a click; `rp.py <n>`: `W <run> <spot>`, `SEEK`, `STOP`, `S`).
- `C:\ForestCopies\t9\runs`: `entry.run` (as recorded), `both.run` (exit added), `lab.run` (endgame entry added). `t9\keep`: the two Cave 5 test spots and their start states; copy them back, then `call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload`.
- Left: game closed, copy unbound (`game-copy.py off`), lock free, PR 118's Dev build in the copy, its spots and savestates as found. Saves backup: `C:\ForestCopies\saves-backup-t9-start`.
- `scripts/deploy.ps1` runs from the PowerShell tool, not from `powershell -File` in bash (execution policy).
- The session starts at a large context: boss, step 8 and PR 118 took it to the 250k cap.
