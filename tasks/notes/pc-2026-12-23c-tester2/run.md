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
