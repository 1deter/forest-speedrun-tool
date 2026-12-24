# PC tester-2, 2026-12-24 12:50 UTC on: v0.24.505's last gate on copy 2

54f640de1 (calls itself v0.24.504), Dev build, copy 2, folder 0 (slot list says ANONYMOUS, `GetUserPath` ends in `/0/`), slot 5, sends off, keys empty. Files `C:\ForestCopies\t68`, scripts in `tools/` here.

## T-2096 item 8, the seams: PASS

Run S recorded again (26.097 s, spot `zzs`): own lit fire with a steak, lit effigy, 6 pieces of meat in the bag; crafts an axe at 3.739 s, goes 1,630 m, stands in a bush to the end.

| Check | Seen |
|---|---|
| WATCH about 0.6 s after Take at the Cave 5 door, at the end of the run | trees, plants and the bush as in the run's own picture |
| The axe | mark on the bar at 3.739 s, its text `CRAFTED AXE` (read over the bridge, not hovered with a mouse); list `Crafted axe 00:03.739` |
| ESC and a real save in the same batch | stands outside at the door (went in from outside), surface, 0 of 1,688 plant zones differ from before WATCH |
| Meat | time left as at WATCH less the time since ESC, 0.19 s off on all 6 |
| Effigy | back to the start state's age at WATCH (0.17 s at the replay's end), lit, runs on after ESC |
| Steak | not set back (I-1207, known, not counted) |
| That save loaded | 0 of 1,688 zones differ; the meat loses as much age as in the control without a replay |
| WATCH, left by RESTART, moved (looked for 9 s, once more later; no full minute timed) | 0 plants or trees left at the runner's place from the first look (1.4 s) on, 0 zones differ, log `all places of the replay asked again` |
| WATCH, left by a Quick load (`restore`), moved | the same; notice `REPLAY ENDED a state was loaded` |
| Title and load | nothing missing but what the control load lacks too (one zone, 603, 948) |
| Exceptions, new problem reports | none |

Four pieces of camp art (bird shrines, bags, umbrella) of the zone (603, 948) went within the minute after a RESTART. The same without any replay (5 pieces), so not the replay's.

After a save the effigy's age is counted anew (7.15 to 2.33 s in the control without a replay): the save's doing, not the replay's.

## The effigy that read "not lit" after a RESTART: the test script's fault

`capstart` copied `zzs-src.fosave`, the FIRST capture of that name; later ones are `zzs-src-2`, `-3`. So the start state was an older one, taken before the effigy was lit.
With the newest file: lit at the capture, lit after RESTART (3 times), flame seen (`eff505`), also after a load. Fixed in `tools/z.py`. v0.24.504 not run for it: there is no fault to compare.

## T-2310: begun, not done

`nm.py` records spot `zzn` (226, -712): a wall and a log cabin built, a cannibal, a baby, the end 90 m up. Its last run (49.583 s, unpacked: `t68\zzn.run`) has `built Wall`, `built LogCabin`, two `hit`, one `death`.
- **A hit has no kind there**: the line is `e|23.306|hit|x|y|z|` with nothing after it, so step 5's "kinds seen" gives an empty one for the cannibal `mutant_male`. Not looked into (a cannibal spawned by hand).
- No kill and no baby: the cannibal hit me to death before the script set GodMode, the rest of the run is the black screen. Next time: GodMode on right after the first hit, health 100 before the baby.
- Spawning: only `Kd1 Spawn amount_male=1 x z` works (loads `instantMutantSpawner`; source in `tools/Kd1.cs.txt`, DLL in `t68\dll`), with `Cheats NoEnemies` and `Creative` off; it takes 3 to 4 s. `mutantController.spawnGo` stands there and spawns nothing.
- Then: kill (Health 1, `EnemyHealth.Hit 5`), the run file to the local site, steps 4 and 5. Local site: built in this checkout, `cd t67\site\t\tools`, `python lsite.py <checkout> 5086`; not started this time.
- After the death one `ArgumentOutOfRangeException` (`List<GameObject>.get_Item`, no plugin frame in the line): report `20261224_131050_000_532fedd0fc831831`, the same id as one held at 06:36 today, so not new; held on the PC, not read.

Not begun: I-1197 questions, T-2153 3's rest and 8.

## Set up again

Copy `t68` (tools, dll, slots), put the new checkout's name into `tools\*.py`, `python scripts/game-copy.py use C:\ForestCopies\2 --slot 5`, `import g; g.e2e.ensure_cli()`, `loop.py lock take game --by tester-2`, `launch.py`, `sl.py` (opens the slot list: look for ANONYMOUS), `z.load()`.
WATCH is refused while a run is going: `call ..._timer.Run.Abort` first (`_timer.Abort` does not exist and says so only in the reply). A bridge `shot` takes 1 s: never between Take and WATCH.

## End

Game closed, slot 5 equal to the start (my last save kept in `t68\slots\end`), lock game-2 free, no server started, Steam running, window set to 2560x1664 before closing. New in copy 2: spots `zzx505`, `zzn`, states `zzs-src-3`, `zzx505-src`, `zzqk` and their runs. No new ids used.
