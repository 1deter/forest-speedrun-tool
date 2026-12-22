# PC tester-2, 2026-12-22 from 12:16 UTC

Game copy 2, Slot 4, bridge and probe only. PR 138 at 4ecfbfe46 (holds PR 137 at 665d3f9b0) with main merged in locally.

## Handover (stopped at the context cap and the usage limit)
Next, in this order:
1. B3 birds, B4 geese / turtles, B5 traps.
2. PR 138's new head **87c3143d** (deploy it first): the line on the beach, a replay's trajectory view on the beach, name tags beside dot labels, one slope, one cave, then the full e2e. None of it started.
3. The rest of Part B: B8 to B11, B13, B14, then B6 and B7 (questions.md on claude/project-thread-8ylfrp).
4. Skinny test (steps in pc-2026-12-22zf-tester2/run.md).

State: game closed, lock game-2 free, config, spots and run folders back as before. The copy holds the Dev build of 4ecfbfe46. Saves backup `C:\ForestCopies\saves-backup-t30-start`.
Tools `C:\ForestCopies\t30\tools`, probe `t30\rprobe\R.cs` (last number 505; `ldr.py <n>`, then write n into `n.txt`), output `t30\out`. They name this session's checkout (great-blackwell-87237f): change it in `mcp.py` and `push.sh`.
- `python k.py <width>` runs bridge lines from stdin; `~X` = `call static:RD<n>X`.
- `python pb.py <type> <bool field|!field|any> <i> <file> <note> [cam metres]`: every field, animator, renderer and collider of one thing, then what changed 5 s later, and two pictures. `flt.py <file> <types>` shortens it. For birds `lb_Bird`, geese `newGooseAi`, traps `trapTrigger`.
- `~Pb Ctl <file>` lists the 162 `animalController`s; turtle spawner at (-1349.1, 36.9, 1440.9), shark (1092, 37, 1400), pond (722.8, 57.9, 401.9), cave fish (-660.4, 2.7, -81.2).
- `~Fm On / Clear / Starts <part> / Sum <file> / Off`: every FMOD start() with path, one-shot flag, place. `RDaFm.Mute` (a Transform) sets volume 0 on starts within `R` m of it: written for B13, never run.
- `BeginHudEdit` leaves the menu open and time stopped: call `_modules[mainwindow].CloseFromPause` after it. Close a finish screen with `_modules[runresults].Close`.
- `press Fire1` did not swing the spear (axe swings worked for the session before); cause not found.

## PR 137's three checks: PASS
- WATCH of the 4.280 run (best 3.667, last 5.247): the bar ends at 4.280, rows 0.38 (-0.42) and 4.28 (+0.61).
- Checkpoint box = finish box: one sound at a new best (`ui_complete`, 3.669, checkpoint 3.665) and one at a slower run (`ui_upgrade_success`, 6.173). Control, checkpoint 9 m in: two sounds 4.1 s apart.
- Long profile name with PRO typed: "A VERY LONG PROFILE NAME FOR T...", PRO lit. Letters given to the list's key method, no real keyboard.

## B1 Fish: read (`b1-fish.txt`, `b1-speared.txt`)
Pond spawner "fishSpawner (78)", amount 10, spawn distance 30.
- **Root moves**, no child: place and yaw on the root, no parent, height constant (57.92). Animator on the root, 1 layer, root motion off: `fishLargeController` / `fishController` (medium); float `Direction`, bool `Dead`, one unused trigger. Clips `swimForward`, `swimRight`, `Swim`, one looping state 117544668. Animator speed = `Speed` (0.8).
- **Look:** one SkinnedMeshRenderer (`temp_carp_normal` / `temp_cod_GEO`), its `bones` list is empty. Scale differs per kind or fish: large 1.00, medium 1.08, small 1.30 (one of each read), so record it.
- Off camera the animator is off, as the code says.
- **Killed with `Hit(100)`:** no new root object. Same object: `Dead`, kinematic off, gravity on, collider no longer a trigger, `destroyAfter` on, `GrabTrigger` on. It **sinks and rolls**: 57.92 to 53.85, roll to 270, at rest on the bottom within 4.7 s. Bool `Dead` of the animator stays False; it keeps the swim clip until its speed is 0 (within 14 s). `Blood_Around` leaves the fish at once and is gone within 5 s. It stays in the creatures pool list. Spawner: total 10 to 9, offset 1, queue 1.
- **Speared** (the weapon's own `OnTriggerEnter` called with the fish's collider; not a real stab): reparented to `.../rightHandHeld/spearHeld/collide`, local (0.01, 0.26, 0.16), animator `Dead` True, state 294320304 `flopDying`, looping, collider off, pickup prompt on. Total 9 to 8, offset 2.
- **68 m away:** total 0, `spawned` false, live list empty. **Back:** 9 new ones at new places, other kinds in the mix; no dead fish left in the pond.
- Small fish: only scale and place read, no full dump. Cave fish: not read.

## B2 Shark: read (`b2-shark.txt`), the bite itself not caught
- Root `shark_base(Clone)`, scale 8.60, moves and **pitches** (354 circling, 347 attacking) with a little roll (up to 3). Animator on the root, `sharkController`, 1 layer, **root motion True**; `Direction` runs past 1 (-5 to 1.4), so do not clamp it. One SkinnedMeshRenderer `temp_shark_mid`, `bones` empty.
- Root collider off while circling; two capsules `temp_head1` / `temp_spine1/bodyCollision` with `sharkHitReceiver` are on. More components than a fish: `CoopAnimalServer`, `CoopAnimal`, `CoopMecanimReplicator` (off).
- **Circling:** `Speed` 4, `rotateSpeed` 1, animator speed 0.5, `attack` False. **Attacking:** `Speed` 8, `rotateSpeed` 4, animator speed 1.0, `attack` True, seen 50 m from its spawner and 21 m from the player. Afterwards `attackCoolDown` True, then `home` True.
- **Killed with `Hit(200)`:** animator `Dead` True, state -884255253 `sharkDeath`, not looping, speed 0; within 2.8 s the object is **destroyed** and a new root `shark_RAGDOLL_base(Clone)` is there. The creatures pool's list and the spawner's `allFish` each keep a **null** entry; total 0, offset 1, queue 1.
- Not read: the `swimBite` state (the attack ended between two reads), the ragdoll.
