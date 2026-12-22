# PC tester-2, 2026-12-22 from 13:32 UTC

Game copy 2, Slot 4, bridge and probe only. Follows `pc-2026-12-22zg-tester2`.

## Handover (stopped at the session's context cap)
Next, in this order:
1. **PR 143, head ed68366b** (= PR 138 + the keycap fix; one build covers both, the copy holds it already). NOT STARTED in game. The line on the beach, a replay's trajectory view on the beach, name tags beside dot labels, one slope, one cave. Then the finish screen at 1920x1080 windowed with the HUD's reference size 1440 (scale 0.75): all four edges of R RESTART and F3 HIDE, read from the pixels of a full-size shot, and a few other keycaps and HUD frames. Then the full e2e: a pass counts for both PRs.
2. **PR 144, head 2fe59ed9**: steps in `tasks/notes/T-1250.md` on its branch: one OVERLAY FEATURES tick off at a time (Views off and Timing off matter most), look for anything still shown that does nothing or sticks, then all on with the e2e.
3. The rest of Part B: B8 to B11, B13, B14, then B6 and B7, and the shark's bite (`swimBite`). Not started.

State: game closed, lock game-2 free, config, spots, states and run folders as before. Saves backup `C:\ForestCopies\saves-backup-t30-start` (the game was never saved in this session).
Tools `C:\ForestCopies\t31\tools`, probe `t31\rprobe\R.cs` (last number 604: `ldr.py <n>`, then write n into `n.txt`; in bash `echo "604" > n.txt`, a bare `echo 604>n.txt` writes nothing). They name this session's checkout (beautiful-cray-36cf2a): change it in `mcp.py` and `push.sh`.
- Start: in the old checkout `game-copy.py off`, in the new one `game-copy.py use C:\ForestCopies\2 --slot 4`, `build-mcp.py`, `loop.py lock take game --by tester-2`, `setup.py on`, `mcp.py game action=launch`, `slot.py 4`, `spots.py`, `ldr.py 604`.
- `kill.py <type> <flag> <i> <file> <component> <method> <damage> <picture> [cam]` hits one and lists what is new; `catch.py <prefab> <file>` puts a new animal into the nearest trap; `~Pb Kinds <part>` lists building names, `~Pb Call <type> <method> <arg>` calls a method on the picked thing, `~En Sk` checks the skinny list.

## Skinny test: PASS, one small leftover (build 87c3143d)
Thirteen skinny cannibals the game spawned itself on the surface; two stood 42 m away (state `skq2`, place 1048 72 390).
| | before | quick load | full load |
|---|---|---|---|
| the two near | skinnyMale, 43 hp, scale 1.03, speed 1.20, animator `skinnyBool` 1, `storeSkinny` True | same | same |
| `activeCannibals` / `activeWorldCannibals` | 13 / 13 | 13 / 13 | 13 / 13 |
| `activeSkinnyCannibals` | 13 | **26** | 13 |
- **Leftover:** after a quick load `activeSkinnyCannibals` holds 26 different objects, only 13 of them switched on (the 13 of before are pooled and off). A second and a third quick load leave it at 26, so it does not grow. By IL the list is read by `sendEatMeEvent` / `cancelEatMeEvent` and `mutantTypeSetup`; no effect was seen.
- `NotInACave` must be sent, then the teleport, with the height taken from the terrain (`~Rep Ground x z`); 543 46 -240 of the older notes is under the ground (it is 49.1 there). A state's name must be new: `restore` takes the oldest file of that name.

## B3 Birds: read (`b3.txt` flying then landed, `b3g.txt` seagull, `b3k.txt` killed)
- 6 wanted, 16 at most, 2 to 4 seen alive. **Root moves**, scale 1.30 (sparrow, bluebird), 3.00 (seagull): record it. Animator on the root, 1 layer: `birdAnimatorControllerMike` / `seagullAnimatorController`, same parameters (`flying`, `landing`, `perched`, `hop`, `IdleAgitated`, `flyingDirectionX / Y`, triggers `peck ruffle preen worried sing`).
- One SkinnedMeshRenderer. The mesh name does not name the bird (a bluebird's renderer is `charBird_redBird`, material `birdBlue`).
- **Flying:** root motion False, clip `flyLeft`, pitch 31 on the root. **5 s later, landed:** root motion True, clip `idle`, pitch 0, field `perched` True with `onGround` True. The animator's own `perched` stayed False: use the field.
- **Killed with `Hit(5)`:** the same object goes to (0,0,0) and off, health -4; new roots `lb_blueBird_RAGDOLL(Clone)` and **three `Feather_High`**. The code reading said no feather on death; whether these three come from the death or the ragdoll was not looked at.

## B4 Geese, sea turtle, tortoise: read
**Goose** (`b4g.txt` on water to take-off, `b4f.txt` flying, `b4k.txt` killed)
- 11 geese under two controllers at (671.9, 62.2, 402.8); read from 366 m away, and they still swam and took off.
- **Root moves** and pitches (339, 328 climbing). Animator on the child `goose_BASE`, `gooseAnimController`, 1 layer, root motion off; its local place and turn read 0 both times, and a roll of 355 was on the **root**. The bank the code puts on `goose_BASE` was not seen in these two reads.
- Two renderers, one on: at 366 m `temp_goose1` on, `temp_gooseLow` off. The field `lowMesh` holds `temp_goose1` and `highMesh` holds `temp_gooseLow`, so go by which is on, not by the name.
- `flying` and `takeOff` turn True while it still swims (clip `idleLake`); the animator's `fly` follows. In the air `Speed` 15 to 19, clip `flapForward`, animator speed 1.05.
- **Killed with `Hit(100)`:** the object is destroyed, one new root `goose_RAGDOLL(Clone)`.

**Sea turtle** (`b4t.txt`, `b4tk.txt`)
- Owner `turtleSpawner (5)` at (-1349.1, 36.9, 1440.9), `turtleAmount` 4, spawn distance 100; 4 stood there after about 20 s. `animalSpawnFunctions.controller` names it; despawn distance 200.
- Root moves with a little pitch (355). Animator on the root, `turtleNewController`, **2 layers**, root motion on, **off when read (off camera)**, so its parameters were not read. `isSwimming` True at depth 2.0. FSMs `aiBaseFSM` `moveTo`, `moveFSM` `moving`. One SkinnedMeshRenderer, `bones` empty. Off camera it stood still between two reads.
- **Killed with `Hit(500)`:** the object goes off (pooled), new root `turtleRAGDOLL 1(Clone)`; 4 s later it lay just under the surface.

**Tortoise** (`b4o.txt`; made with a pool spawn, so its natural owner was not read)
- Animator on the child `tortoise_ANIM_base` (`tortoiseController`, 1 layer, root motion on; `Speed`, `Direction`, `inShell`, `idleFloat`). Root moves, the child stays at local 0. Despawn distance 65, `controller` null.

## B5 Traps and cage: read
- Built in the meadow (650 -693) with the game's own Create: `RabbitTrap`, `Cage`, `FishTrap`. A new animal's place was set into the trigger; the game did the rest.
- **Rabbit trap** (`b5r.txt`, `b5rab.txt`): `sprung` False to True, `TrappedName` null to `rabbitGo(Clone)001`, `trappedGo` = `rabbitGo(Clone)002` (**a new object with another number**, in the creatures pool, no parent). The rabbit: `animalHealth.trapped` True, `trap` set, `aiBaseFSM` `trapped`, kinematic, `rabbitController` bool `trapped` True.
- **290 m away:** no trapped rabbit. **Back:** a new one (`...004`) sits in it. `releaseAnimal()`: no trapped rabbit left, `...004` ran free 13 m away. The trap's own fields after the release: not read (my handle was refused).
- **Fish trap** (`b5f.txt`, `b5fish.txt`): the same fields; the fish is **parented to the trigger**, `Dead` and `spearedBool` True, clip `flopDying` looping, collider off, pickup prompt on, `controller` null. Its speed was still falling 3 s later (1.66 to 0.74).
- **Cage** (`b5cage.txt`): two `AddRabbit()` calls: only `Rabbits` 0 to 2 changed on the trigger; two of the seven `rabbitIdle1..7` show in the picture.
