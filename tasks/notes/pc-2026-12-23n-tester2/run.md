# PC tester-2, 2026-12-23 23:30 to 23:55 UTC: T-1588 on 4f14356a9, T-1770 on 35bcedacd (Dev), copy 2, slot 5

Build id 12345678, saves folder 0, uploads off, speedrun.com key and site token empty, `RecordActors = true`, 1920x1080. Another game was open beside it, so times are rough.
New ids (not filed in the task file yet): I-0930, I-0931.

**Verdict: T-1770 PASS, all five. T-1588 steps 8, 11, 16 and 18 after a load PASS, with two faults on fires lit before the run. NOT TESTED: T-1588 step 14 (whole test) and step 4 on water; all of T-1551's rest.** Stopped by the context cap.

## T-1588 (4f14356a9)
| Step | Result |
|---|---|
| 8 fire by eye | **PASS** (`fires-at-night.jpg`; rows 1 and 3 the run, 2 and 4 the replay; clock set to night): Fire and FireRockPit lit in the run have flames, light and smoke in the replay, the logs once |
| 11 WATCH time | one long frame, 17 buildings, three each: 421, 322, 311 ms with `ReplayBuildingScene` on, 305, 421, 292 ms off: no difference beyond the noise. The buildings: 21 ms, once 129 |
| 11 / 14 size | 28.8 KB for 53.7 s with four buildings broken. Not comparable with 835 or 1287 KB; the whole test was not run |
| 16 stones | **PASS**: five dropped (`Inventory.FakeDrop 53 null`, not by hand) within 5 m; five at WATCH, at the end of the whole replay at 1x and after ESC |
| 18 after a load, with I-0666 | **PASS** for the pieces: fire, pit, skull lamp, shelter built, the fires lit, saved, loaded, then broken in a run. 170 pieces looked at with the watcher's own gone and 170 with their own standing: none without its like in the run (mesh, vertices, size, within 1 m), materials the same. Only the layer differs in the first look, known |

### Two faults, both for a fire lit before the run and broken in it (`q4.py`)
- **I-0930**: the watcher's own no longer stands: the replay shows the logs, but no flames, smoke or light, played from 3.9 s before the break (`lit-before-the-run.jpg`, run left, replay right). Same for Fire and FireRockPit.
- **I-0931**: the watcher's own still stands: flames and light are there up to the break and gone in the same frame (0 from +0.00 s on). In the run they are there up to between 0.6 and 1.0 s (Fire), 1.0 and 1.9 s (FireRockPit) after it.
- Not looked into in the code. In this run the fires were already lit after the load and `Action_LightFire` was called on them once more.

## T-1770 (35bcedacd)
Start state: 4 bombs (`BombTimed`, id 29) StickyProjectile, 50 arrows (id 83) ModernAmmo. Own upgrades set with the view's `set_ActiveBonus`, not crafted. The replay was ended by `ToggleReplayCamera`, not the ESC key.

| Case | Own | In the replay | After |
|---|---|---|---|
| 1 one of 2 bombs burning | Burning, none | 4 sticky | Burning, none; "2 item upgrade(s) set back" |
| 2 bow in hand, 3 poison arrows | 3 Poisonned, `BowPoisonMat` | none, `BowMat` | 3 Poisonned, `BowPoisonMat`, bow in hand |
| 3 no upgrades | none, none | 4 sticky | none, none |
| 4 saved and loaded after WATCH | 1 burning, 3 poison | as above | 1 burning, 3 poison |
| 5 Go during the replay, to a spot without a start state | Burning, none | 4 sticky | Burning, none |

- The material was read from the views; by eye the arrow in the bow looks the same with either.
- Case 4: after the load one of the 3 poison arrows is at place 48 of the list, not 2 (seen with a WATCH before the save; the one save without a WATCH kept 0, 1, 2). Its material was not read. Why: not looked into.

No `playFMODEvent` exception, no I-0667, no other exception in the logs.

## For the next session
- **T-1551 on 4ebaf8157, left:** a group and its slide, a flag, SHOW OVERLAY ICONS off, the own Esc menu during the replay (steps 3, 6, 7, 9). The Dev build of it is in copy 2 already; nothing of it was started. The last session's two huts never became one: they need the same kind AND colour (`_color`) and `PlayerPreferences.OverlayIconsGrouping` on, within 70 m, seen from more than 25 m + the group's reach.
- `python scripts/game-copy.py use C:\ForestCopies\2 --slot 5` first (it is off now), then `e2e.ensure_cli()` once; deploy with the PowerShell tool (`powershell -File` is refused by the execution policy).
- Tools: `C:\ForestCopies\t52\tools` (your checkout's path in `g.py`). `ld.py` does NOT reload when a game is open; `ld2.py` does. `ab.SPOT` has a new time stamp in each process: set it from `spot.txt` to go on with a spot. A WATCH takes the current spot: `select` alone does not change it, `go` or `restart` does.
- Saving over the bridge works and stays in `TheForest\0` (see `q1.py`): `Stats.JustSave`, 1.5 s, `SaveSlotSelectionScreen.OnSlotSelection Slot5`. It also leaves `__RESUME__prev` and `difficultyprev`.
- A look downwards for pictures: `axis "Mouse Y" -1 0.07`; 0.4 looks at the feet. Night: `set static:TheForest.Utils.Scene Atmosphere.TimeOfDay 130`.
- The runs are kept in `C:\ForestCopies\t52\runs`.

## End
Game closed, lock free, copy off. Saves of folder 0 equal the start (compared by bytes), copy 2's config file put back, its test spots, runs and savestates taken out. The registry was not compared; no game option was changed.
