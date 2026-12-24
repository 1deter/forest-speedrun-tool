# PC tester "tester-1", part 65, 2026-12-23: b3065355 (Dev), gates, doors and traps built in a run

Main install, a copy of Slot 1, 1920x1080, started from `TheForest.exe`. Goes on from part 64 (`pc-2026-12-23-tester-1bv`, on claude/project-thread-isok9q). Stopped at the 250k context cap with item 1 of the order nearly done and item 2 only begun. The task file is not touched: evidence is still to be recorded from here.
Buildings were placed and finished with the probe (`~Bu`), used with real game input (Take, walking) over the bridge. Two new runs: `ra` (gate, doors; 47.1 s) and `tr` (traps; 25.3 s), each watched with all still standing and again after a title load without them.

## T-1210 step 15 (T-1580)
| What | Result |
|---|---|
| Gate, one leaf, built in the run | PASS, both ways: absent before it is built, shut at the finish, opens by itself over the next second as in the run, one gate. First `wp` line 9.282 s, built 9.283 s |
| Spike trap | PASS, both ways: drawn back until sprung by walking in, then up and stays up (`traps.jpg`) |
| Deadfall by `SprungTrap` alone | PASS, both ways: falls and stays down; `wp` line of `trapTrigger` `anim` at 21.400 |
| Noose, rabbit trap (not sprung) | PASS after the load. **While they still stand they are seen too early**: at 7.07 s the noose is there, built at 9.69 s (`traps.jpg`, picture 2) |
| Built door, built in the run | **FAIL**, both ways (`door.jpg`, run left, replay right). Shut, the leaf shows two shades of plank and the bar is shorter; at 36.0 s, pushed open in the run, the replay has no open leaf, only one plank on edge by the left post |
| The same door while it still stands | also seen too early: two door frames at 8.0 s, it was built at 18.89 s |
| Built door from before the run | the file has the same gap as the new one (below). In the replay with it standing it hung open at 2.0, 2.2, 2.6 and 5.5 s; I did not look before the push at about 1.5 s |
| After ESC | both doors at 21.09 and 68.92 degrees after WATCH of `ra` and again after WATCH of `tr`, bodies not kinematic. The old door's angle was not read before the first WATCH. Pushing them afterwards NOT TESTED |

### The door's cause, as far as read
- The run file has only the two sticks of the bar for either door: `wp ... WallDoor|_target/%r#0` and `#1`. There is no `_targetRb/%r` line at all.
- Live tree of a built door (`~Q RendsOf WallDoor 0 1`): `_targetRb` is `CabinDoor`; what is drawn hangs under `ExLog_WallDoorBuilt(Clone)/rendersConstraint/Renderers`: `Handle/Stick` x2, `Stick (1)`, `Stick (2)`, `HalfLog:HalfLog (1)` to `(3)`. So the planks are not below `_targetRb`. That this is why they are not recorded is my reading of the table row in `PartTable.cs:105`, no fix was tried.

### Not tested in step 15
- A gate with two leaves: none of my four tries (a gate alone, a defensive wall's 4.5 m chunk turned into a gate) gave `_target2`. `_2SidedGateMinSize` is 8 logs. Whether a runner can build one was not settled.
- Using the gate in the run: I stood too far off, Take did nothing. It works from (663.9, 95.3, -693.8) facing 270 for a gate made from (672, -697).
- Locking the pushed door: the same, too far off. Taking the lock works from about 1.5 m in front of it.
- A noose or rabbit trap sprung, a real victim, a deadfall walked into, the frame time as a building is finished.

## T-1552
- A, the log lists, only copied: `Replay cards: watching 993 piece(s), 23 part(s) of the HUD found by what they stand on.` with no `not found:`. No `a key on the HUD is not recorded` line in the log I read (after the last start, to 12:02).
- `HudGui's fields on no card:` names no DryingRackWidget, RackWidgets, GardenWidgets, StewWidget, FireWidget or Multi*Widget. World-side names on it: PlaneBodiesMsg, BuildMissionWidget, StorageFill, StoryMapIcons, SupportPlacementGizmo, MultipointShapeGizmo, UpgradePlacementGizmo, RangedWeaponTrajectory, RangedWeaponHitTarget, RangedWeaponHitGroundTarget. What each is and where the widgets' `UiFollowTarget` hangs: NOT TESTED.
- B and C: NOT STARTED.

## Not started
Items 3 to 6 of the order: T-1570, T-1565, T-1590, T-1033 steps 17 and 18, `scripts/e2e.py`.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\627960196980\scratchpad\t\tools` (part 64's) and `..\..\t44\tools` (part 62's, with the probe `..\rprobe`, number 719). Copy `t` and `t44` whole, replace that id and `pensive-williams-6912a5`, delete `t44\rprobe\b719`, put the new Dev build in `t\dll\new` and `t\dll\dev`. `t\dll\rel` = v0.24.493, `..\..\bak` = its starting copy.
- Order: lock, `reset.sh`, `setup.sh`, `zzspots.py`, Slot1 into `0\SinglePlayer`, `rm.sh prac` (24 s), `t44\tools\up.py` (18 s). `title.py` in `t\tools` = title and load again (25 s), then `ldr.py 719` in `t44\tools`.
- New, also here: `ra.py` + `ra2.py` (gate and doors), `tr1.py` (traps), `wt.py` (watch, run above replay), `un.sh <tag>` (unpacks a run; build `tools/RunUnpack`). `ra2.py` writes over `ra.py`'s pictures and times: give it its own tag.
- A wall takes real input: `~Bu Make WallEx`, Fire1, move 5 m, Build, then `WallChunkArchitect.UpdateAddition Door1`, `~Bu Build`. A new door is unlocked. `type WallDoor` lists gates too.
- `realreg.ps1` as a file is refused by the shell here; the same lines typed into the PowerShell tool work.

## End
Game closed, lock free. v0.24.493 (its released files) on the main install; config, plugins, patchers, log, saves and runner.txt equal my starting copy; the slot copy is gone. Real registry: all 94 values as before, 2560x1664 windowed; nothing imported. Uploads were off, the site address dead, the speedrun.com key empty. Tokens: never printed.
