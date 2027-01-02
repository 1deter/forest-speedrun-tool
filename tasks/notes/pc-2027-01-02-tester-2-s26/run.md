# T-2889's readings (I-1754, I-1756): tester-2, 2027-01-02

Test copy 2, slot 5 (the list looked at: ANONYMOUS), `alone`, one start, 08:01 to 08:13. Dev build of 06f1c62c6 (e72a50f4c with 1e118497c and 316eab6e5).
Pieces in `tools/` (`do.sh <piece>`; `a1` runs sitting 25's `c0.py`), what they printed in `output.txt`. "Code" = read from the game's IL, not seen live.

## 1. The chair (`activateBench`, no namespace)

- `Sitting` is its own Boolean field there, written only in its `Update`. `PlayerSitAction` and `FirstPersonCharacter` have their own.
- E sits down (code, in order): `Sitting` True, then `useTriggerHeight` and `SitOnBench(its transform)` sent to SpecialActions, icon off. Asks first: no wall close, no one else there, idle or walking, within 4.75 m, grounded.
- E, Crouch, Jump or forward gets up (code): `UpFromBench` sent, then `Sitting` False, `Player` null, script off. `GrabEnter` switches it on again; `GrabExit` does nothing while `Sitting` is True.
- `UpFromBench` and `forceDisableBench` never touch the chair's script. `UpFromBench` does nothing when the FSM's `seatedBool` is False; `forceDisableBench` does not clear `seatedBool`.

| Live (`a1`, `a2`) | Sitting | enabled | Player | E then |
|---|---|---|---|---|
| seated | True | True | set | gets up |
| up by E, on the spot | False | False | null | nothing, until away and back |
| `UpFromBench` by the bridge | True | True | set | clears it only, then nothing until away and back |
| after a Quick load, far off and back at it | True | True | set | the same |
| after a Quick load, `Sitting` set False | False | True | set | sits down at once (once tried) |

The E icon shows while E does nothing (`chair-icon.jpg`). The occupied fields stayed False throughout.
Which chair (code): `PlayerSitAction.currentChair` (Transform) is the chair's own trigger, set by `SitOnBench`, never cleared. The chair holds no reference to the action.

## 2. The crane

- `playerCraneClimbAction` (no namespace): `EnterCraneClimb` sets `_onCrane`, `_triggerTr`; `StickToCrane` sets x, z and the turn every frame (y free, no parent, not kinematic), walking off. It ends by itself once `_onCrane` is False.
- `ExitCraneClimb()` undoes that, `_onCrane` False, `_triggerTr` null. Sent by `CraneTrigger.UnlockPlayer`, which also sets `_state` Idle and `Grabber.Filter` (static GameObject) null.
- `ForceCraneReset()`: no parameters; asks only for `_triggerTr`, then sends it `UnlockPlayer`.
- `UnlockPlayer` comes from E, a view other than the world, and the platform meeting something or its end.

Live (`b5`, `b6`): Quick load, RESTART and Go while on it: FAIL, each once: back at the crane, Locked, walking off. `ForceCraneReset` first: PASS for all three, at the spot, free, the crane usable again.
Given by the bridge: the platform lifted out of the ground, `_floor` on, `GrabEnter`. A ride down of some metres was not played. `_onCrane` and `_triggerTr` were not read live.

## 3. The rock thrower

- `playerEnterRockThrowerAction` (no namespace), `exitThrower()`: no parameters, asks nothing that stops it. Undoes kinematic, gravity, walking, grabber, hands, `onRockThrower`; sets `AnimControl.onRope` False (`doThrower` never sets it True); the trigger back after 1 s.
- `doThrower` ends by itself once `onRockThrower` is False or `currentThrowerGo` is null.
- Held: `AnimControl.onRockThrower`, and `currentThrowerGo` (null after the exit). `currentTriggerGo` is never cleared; `activateRockThrower.activated` is written by nothing.

Live (`r1` to `r3`): Quick load, RESTART and Go at the seat: FAIL, each once, still held; E then lets go. `exitThrower` first: PASS for all three, and for RESTART 0.3 s after E; usable again.
With a rock in it: Quick load still holds, `exitThrower` then RESTART frees; both put the rocks back as in the state. `thrower-seat.jpg`.

## Not played

T-1255's run: its piece `tools/f1.py` is written, never run (needs a fresh start and sitting 25's `c0.py`). `tools/g1.py` reads the names above live, never run. T-1598 with the run file alone.
The second start waited for the `alone` lock, held by tester-1 since 08:13:30, and was ended before a game started.
