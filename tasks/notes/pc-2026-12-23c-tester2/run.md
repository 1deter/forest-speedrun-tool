# PC tester-2, 2026-12-23 from 00:30 UTC

Follows `pc-2026-12-23b-tester2`. Game copy 2, Slot 4, Dev build 22153e96.

## T-1226, the four live reads (22153e96): done
Measured by a probe each 0.25 s: "wrong" = placeholders (`LOD_Base`) within 60 m of the **replay camera** whose view is not the one their ranges ask for at that distance; frames over 22 ms.

1. `Scene.WorkScheduler`: `GridWorldSize` 250, `GridSize` 15, `MaxMilliseconds` 0.65, `TargetFPS` 60, `CaveScene` false. As read from the files.
2. **Moving the body alone brings in nothing.** The replay switches `PlayerCamLocation` off (`DebugViews.cs:819`, `PausedScripts`), so `PlayerLoc` stays where the watcher's camera was. Body put at the runner from 180 m: 61 of 61 still wrong 10 s later. The note's idea that the camera already counts as near is not so in this build.
   With `PlayerLoc` set to the replay camera every frame (`far180.jpg`):

| Watcher | What is moved | Wrong before | Near views right after | Longest frame |
|---|---|---|---|---|
| 180 m | body and `PlayerLoc` | - | 0.45 s | 78 ms |
| 180 m | `PlayerLoc` only | 22 of 29 | 0.55 s | under 22 ms |
| 600 m west | body and `PlayerLoc` | - | 0.4 s | 146, 121, 135 ms in a row |
| 600 m west | `PlayerLoc` only | 19 of 31 | 0.4 s | under 22 ms |
| 600 m east | `PlayerLoc` only | 22 of 22 | never (11 s) | under 22 ms |
| 600 m east | `PlayerLoc` and `ShouldDoFullCycle` once | 22 of 22 | at once, but wrong again as the camera walks on (14 of 30) | under 22 ms |

   So the bush and the plants need only `PlayerLoc`. The body adds the loose stones (`Pool_Greebles` Rock and SmallRock, 39 of them): those are missing without it.
3. Run of 1,000 m to the west at 16 m/s, watched from its start. `PlayerLoc` only: everything right until the body was about 480 m behind, then wrong up to 100 %; no frame over 22 ms in 65 s. With a body step at 375 m as well: two steps in 1,000 m, never more than 2 wrong within 60 m at the readings; each step cost frames of 81 / 104 / 64 / 37 ms and 118 / 84 / 32 ms, spread over 0.3 s (second time 86 / 112 / 55 / 30 and 136 / 100 / 27).
4. After ESC, fresh start of the game, the same long run:
   - As it is today: bag, stats and all 1,688 plant zones the same (thirst went on by 0.0013).
   - With `PlayerLoc` and the body moving: bag and stats the same, **60 plant zones changed in what a save holds**: 21 got a seed they had not, all went from `FE` (not used yet) to `FD` / `FC` (standing). `FF` (taken) stayed at 133, so nothing counts as taken. It is what walking there does. Not measured: which part `PlayerLoc` alone would change (zones show by it, so likely the same).
   - Enemies: the body held 5 m from three cannibals for 9 s: health unchanged, none hit it; they stood or walked off. No world enemies existed in this save, so waking sleepers was not seen.
   - The body stays where it was last put: ESC does not bring it back when the replay did not move it itself (expected, the probe moved it).

### Follow-ups the coordinator asked for (00:52 UTC)
1. `PlayerLoc` alone, long run, fresh start, then ESC: **23 plant zones changed** (x 130 to 561; 6 got a new seed), all of them among the 60 of body and `PlayerLoc`. `FF` stays 133. 48 s after ESC they had **not** changed back (0 changes).
2. Written back once the zones are away, do the same plants stand, also after a save and load: **OPEN, not tried**.
3. Who reads `PlayerLoc`, by IL: not read again here. `tasks/notes/pc-2026-12-22-il/far-things.md` (040902c07), section 1, lists 13 reading classes and the one writer. **OPEN** if a fresh check is wanted.

## Step 8, the rest (22153e96): started, no result
Water collector, rock thrower, crane, trip wire (molotov) and a whole zipline can be built before a run (`bld8.py`). The one run made was no good and was not watched: it ended at 4.7 s.
- Collector: `AddWater` fills it (3.5); a held Take from (650, -690.6) with pitch 35 did not visibly drink (3.5 to 2.96 may be the drink; the picture shows no water).
- Crane: Take locks the runner (`_state` Locked), but the bridge's `axis Vertical` then walked them off with the state back at Idle, platform at 0. Perhaps the `press` lets Take count twice, or the axis moves the body itself: not found out. Try `CraneTrigger.TryMove 1` by call each frame.
- The spot's end box lies at z -664, too near to the crane: use a spot with its end elsewhere.
- Zipline: `~Z Gates x1 z1 x2 z2` puts both gates of the ghost; the ride (Take at 690, -735) was not reached. Sap collector not built (needs a tree). Lab doors and slide show not started.

## Handover
Next, in order: follow-ups 2 (and 3), the rest of step 8, step 13, 12d with a bow and other held items watched empty-handed. If a newer build is named, change to it first.
- Tools `C:\ForestCopies\t45\tools` (a copy of t44's) name the checkout beautiful-pascal-e92a37, where BridgeMcp and ILScan are built; replace that name in `*.py`, `*.sh`, then `game-copy.py use C:\ForestCopies\2 --slot 4`. Last probe number 724.
- Start as in the last handover; `cfgset.py dead` now empties the speedrun.com key too.
- New: `far1.py rec|long|watch <x> <name> body|loc|both|full|longwatch <name> <step m>`, `fs.py` (reads its log), `snapw.py <name> none|0|375` with `snapd.py a b` (what a save holds, before and after), `wake2.py`, `bld8.py`, `s8c.py run|watch`. Probe: `~Far On/LocFollow/ToCam/Move/Snap/Off`, `~Go Go x z speed` (long runs), `~Go Gy x z`.
- The runs fA (15 s) and fB (1 km) are in `t45\made\runs`; put them back under copy 2's `runs` before `far1.py watch`.
- A tester's session starts near 100k context and the 250k cap came after one item and a half.

State: game closed, no other game running, plugins, patchers, config and spots of copy 2 put back and compared, my runs moved to `t45\made`, Slot4 copy unchanged and removed, lock game-2 free. Window size written back to 2560x1664 in the registry from inside the app, which may be the app's private copy: check it at the next normal start of the game. `runner.txt` not touched.
