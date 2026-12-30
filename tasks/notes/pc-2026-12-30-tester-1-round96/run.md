# Round 96, round 7 2b, the window size. "tester-1", 2026-12-30, 03:33 to 04:00 UTC

Dev build of 36398a180, main install, `alone` held from 03:36 to the end. No release, no tag. That commit calls itself **v0.24.526**: neither b600f7a4a (v0.24.527) nor f576bb532 is in it.
Exe starts with Steam closed, test settings read back before the first start, slot list ANONYMOUS seen by real clicks before the first load, slot 1 of saves folder 0 a copy of its slot 5, removed again.

| Step | Result |
|---|---|
| 1. Window size before any start | 1920x1080, windowed (real registry, `winsize-start.txt`) |
| 2. Round 96 | **FAIL: the fault is there**, in two plays of two, and its state is found (below). The round's own numbers all pass: they do not see it |
| 3. T-2646: round 7 2b without the line that hides it | **PASS**: both old runs end as `.run.fpk` |
| 4. Round 7 `--only 2b` | the same play: 4 pass, 0 FAIL, 1 look |
| 4. Line 2d | the lines of the kept log, below; not played |
| 5. Window size | read 1920x1080 again after the rounds; **set to 2560x1664 in the game's own Options**, closed by EXIT TO WINDOWS, read 2560x1664 (`winsize-end.txt`) |

## 2. Round 96 (T-2647, I-1619)

**Its first play felled no tree** (NOT READ): it threw both bombs from the northern place, where no tree stands within 40 m. Round 7 falls back to the southern one. Mended: the bomb is thrown from there, the picture looks at the trees.
Then two whole plays: the first bomb fells MappleTreeBig_279, PineTreeMoss_173, PineTreeThin_57, the second none.

| When | The three trees |
|---|---|
| the run's start loaded in the same world, WATCH | all stand |
| a new start, nothing loaded, WATCH | all stand |
| a new start, the later state loaded, then the run's start | **missing: three of three in the first play, two of three in the second** (`round96-first-play-1k.jpg`, `round96-second-play.jpg`) |

**They are missing in the world itself, before any replay** (`round96-second-play.jpg`, lower left). WATCH only shows the watcher's world.

**What decides it** (`trees-fields.txt`; the tree's own LOD_Trees fields, second play):

    never cut:        enabled = True; isSpawned = True;  currentLOD = 1; nextLod = 1; CurrentLodTransform = #-98314 'MappleBig_Mid(Clone)003'
    felled, is back:  enabled = True; isSpawned = True;  currentLOD = 1; nextLod = 1; CurrentLodTransform = #-112444 'MappleBig_Mid(Clone)036'
    felled, missing:  enabled = True; isSpawned = False; currentLOD = 1; nextLod = 1; CurrentLodTransform = null

The object lives and is on, and it holds "distance step 1 shown" with nothing shown. The load's own line says `trees: 3 regrown (not cut at capture)` in both plays: it counts what it switched on, not what is seen.

- **The theory in T-2647.md is not it here:** `gone` was empty at every reading, so no tree lost its object. The save's list grew by 2838, 5237 and 5394, positive: the stumps stand.
- **By the code** a wrong step can stay so: `SetLOD` writes `currentLOD` whether or not the pool gave a view, `isSpawned` only if it did; the game's own refresh then does nothing while the step is the same and `isSpawned` is off.
- **Not proved, why the pool gave none:** when a load cuts a tree, `MassDestructionSaveManager.Update` destroys the tree's view itself, a view that belongs to the pool, and then switches the tree off. A pool that hands a destroyed view on would explain it, and why it needs a new start (in the same world the trees were felled by the bomb, not by a load).
- For the mend, untested: `RegrowTrees` could look after its refresh whether a view came, and if not ask again from `currentLOD` = -1.
- A shorter play (`tools/96_probe.py`, no run, no replay): one tree felled, and it came back in all cases. So it does not come each time.

### The three questions about the code, in words

1. `ExplodeTreeStump`: `Finalize` destroys the LOD_Trees component and the stump. An explosion reaches it by the message `lookAtExplosion` (from `Explode.RunExplode` among others): any stump within 3.5 m, measured flat, goes at once, whatever its strength. The 250 of strength counts for hits only, and those only once the tree is down and a second has passed.
   In the game: the blast that felled the three left their stumps, and so did the second bomb: `one bomb` and `two bombs` both `'gone': []`. No bomb was laid beside a stump, so a stump blown up was not seen.
2. `MassDestructionSaveManager`: `OnDeserialized` only switches it on; its next `Update` does the work once. A negative number: the tree's LOD_Base is destroyed. A positive one: the shown view is destroyed, the stump made, LOD_Trees switched off. The table from number to tree is made new in that `Update` from all `CoopTreeId`, and not kept.
3. `LOD_Base.Awake` reads the draw distance. `OnEnable` empties the view, enters the tree in its billboard (`CustomBillboard`) and in `WorkScheduler`; `OnDisable` takes it out of `WorkScheduler`, gives the view back to the pool and sets the step to -1. It has no `OnDestroy`. `CoopTreeId.Awake` finds its LOD_Trees and switches itself off; its `OnDestroy` only empties its fields. None of these enters the tree in `TreeLodGrid`.

## 3 and 4. Round 7 2b

    pass 2ba  a run of 12 s, the pause menu open for up to 20 s: its files | read ['20261230_034713_12.842.run.fpk']
    pass 2bb  two text runs of 22 December: attempts loaded, files read in, ms | read [2, 13]
    pass 2bc  WATCH of the better of the two old runs: seconds its clock went on in 3 s | read 3
    pass 2be  the two old runs, the pause menu open for up to 20 s: its files | read ['20261222_083808_11.822.run.fpk', '20261222_084054_8.732.run.fpk']

A play before it stopped at 2bc: the typed `watch` finds the old runs' spot by its name, not its id. tester-2's mend of that line (claude/project-thread-eblxku) is taken over; its line "out of the wait for the first move" is not.
2bd, looked at: he stands on the path with his axe, the bar and the replay's head are there.

## 4. Line 2d on f576bb532: `round7-step2-finish-lines.txt`, whole

The finish frame was 24.1 ms, the longest after it in its own second 6.2 ms. The 39 ms of 2d is frame 156565 and a 35 ms one is 155866, about 7750 and 7050 frames after the finish: not the finish frame.

## The PC afterwards

v0.24.527's released files and updater, config equal to the start (117 files), saves equal, slot 1 gone, `runner.txt` lists the live site's line only; game closed, Steam runs, started through explorer.exe, locks free, no hold taken. Nothing went to speedrun.com or the live site. No evidence recorded in the task file.
