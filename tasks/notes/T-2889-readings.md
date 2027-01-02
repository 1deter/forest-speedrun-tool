# Readings wanted: the chair after a load, the crane, the rock thrower (I-1754)

About 20 min, one start, Dev build of 1e118497c or later. IL with `tools/ILScan`, answers in words, no listings in git.
Nothing waits for it. Without 1 and 2 no mend is written: what the chair's own script remembers is not known.

## 1. The chair (`activateBench`)
IL:
- All fields and methods. `Update`: what it asks before Take sits the player down, and what before it sends `UpFromBench`.
- What it writes when it sits them down and when it lets them up, in order; which of that `UpFromBench` or
  `forceDisableBench` (called by us, past this script) does not undo.
- `GrabEnter` / `GrabExit` (or the trigger's own enter and exit): what they set. Does the script switch itself off?

Live, a chair in the state, sit down by Take, Quick load, walk back to it:
- every field of that chair's `activateBench`, and `enabled`: before sitting, seated, right after the load, back at it with E doing
  nothing, and after stepping away and back. Which one differs?
- the same with `UpFromBench` called by the bridge, no load: does E do nothing then too?
- the same after a normal E to get up: is stepping away needed there as well?
- does the E icon show at the chair while E does nothing?

## 2. The crane (`CraneTrigger`, `playerCraneClimbAction`)
IL:
- what `EnterCraneClimb` and `StickToCrane` hold: parent, kinematic, place each frame, flags; which call ends it
  (`ExitCraneClimb`? its parameters?), sent by whom, what it asks first, where it puts the player.
- what `CraneTrigger` itself remembers (`_state` Locked), and what sets it back to Idle.

Live: a state on land with the crane in it, Take at the crane, go down some metres, then RESTART; Quick load; Go. At the spot? Free
to walk? `_state`, parent, kinematic. Then the exit call by the bridge first and RESTART in the next line: the same readings; can the
crane be used again?

## 3. The rock thrower (`playerEnterRockThrowerAction`, `activateRockThrower`)
IL: `doThrower` holds the player kinematic at the seat, Take leaves by `exitThrower` (known). What does `exitThrower` undo, does it
ask anything, does `doThrower` go on if it is called from outside, and what does `activateRockThrower` remember?

Live: the same as for the crane, at the seat, with and without a loaded rock.
