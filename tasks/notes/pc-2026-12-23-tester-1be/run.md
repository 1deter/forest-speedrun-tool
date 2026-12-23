# PC tester "tester-1", part 47, 2026-12-23

Goes on from `pc-2026-12-22-tester-1bd/run.md`. Main install, Slot 1, 1920x1080 window, build 22153e96 (Dev), local site of the same commit.

## RESTART shows the old place until the first input: cause found, live
**`ForceLocalPosZero` on `player/player_BASE`** (the body, which carries the camera). It is not a plain child: its `LateUpdate` puts it at its own world `pos`, moved to `target` (`followGo`) with `Vector3.SmoothDamp(pos, target, velRef, 0.06)`. At time scale 0 that does not move, so the body and the camera keep the old place. `camFollowHead` is fine: it follows the head joint, which is on the body.

**One call puts it right at scale 0, no key:** `ForceLocalPosZero.ForcedUpdate()` (pos = target, body placed there). Camera from z -11.56 to -4.18, player at -4. It leaves `velRef` (was (-0.47, 0.49, 48.08)); setting that to zero as well is what the game's own `forcePositionUpdate` branch does. Nothing in the game calls `ForcedUpdate`.

Shown from Practice > LOCAL too, not only ONLINE (`shots/waiting-fails.jpg`). Spot `zzo`, no start state.

| Question | Answer |
|---|---|
| 1 IL | `il/`: camFollowHead `LateUpdate` calls only `updateCamPosition`, `Update` calls only `doCamFollow`, no `FixedUpdate`; `LockView`, `UnLockView`; `ForceLocalPosZero` whole |
| 2 failing state (`restart-reads.txt`, first block) | player and Rigidbody (428, 78.48, -4); player_BASE (428.04, 75.91, -16.41); headJnt and LookObject (428.06, 80.21, -16.65); MainCamNew (428.06, 80.21, -16.60); camFollowHead enabled; path `player/player_BASE/LookObject/MainCamNew`; Animator enabled, Normal, AlwaysAnimate; scale 0; Rigidbody kinematic, no interpolation |
| 3a option off, scale 1, no key | The camera moves to the spawn at once: -4.31 at the first reading, -4.17 settled |
| 3b fresh failing state, `UnLockView` alone, scale 0 | Does not move (-15.57 in three readings over 0.6 s). `Locked` read true again after it: the plugin locks each frame |
| 4 option off from the start | Does not fail: -4.19 at the first reading, 1.2 s after the click |

## Loads of Slot 1 on 22153e96
1 load, no crash.
