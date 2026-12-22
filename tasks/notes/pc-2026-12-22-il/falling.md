# Falling, landing and the held start (IL)

Read with `tools/ILScan` from the installed `Assembly-CSharp.dll`, 2026-12-22.
**Nothing here was proved live**, and the game was not started. Written for "Fix
first input start and zone touch". Short pseudo-code of the IL; what is inferred
is marked. The class is `FirstPersonCharacter` unless named.

## The answers

1. **`Grounded` is cleared every fixed step** (the end of `FixedUpdate`, in
   `ResetVariables`) and set again only from a collision. Not cleared while
   `SailingRaft` (returns early) or `Diving`.
2. **Neither `Locked` nor `isKinematic` skips the clear.** `FixedUpdate` never
   reads `isKinematic`. `Locked` skips the start / land / movement block, except
   on `Grounded && !prevGrounded`: a landing can happen while locked, a start
   can't. `MovementLocked` skips the block always.
3. **`HandleStartJumping` sets no layer and no sound**, only `jumpBool`, 0.2 s
   later. Layers change only on a hard landing. The landing sound is in
   `FirstPersonHeadBob`.

## FixedUpdate (order kept)

```
if (!swimming) allowWaterJump = false
rb.drag / angularDrag = 10 / 10 if multisledContact || enforceHighDrag, else 0 / 0.05
multisledContact = false
checkGrounded = Grounded;  prevYPos = rb.position.y;  checkSwimming = swimming
targetInfo.onRaft = standingOnRaft
CheckStandingOnExtremeSlope()     // sets extremeAngleGroundedLimit
ExitOnVSyncNotReady()             // returns from itself only: skips nothing here
HandleHeightAdjustments()
if (SailingRaft) return           // no ResetVariables
if (!MovementLocked && (!Locked || (Grounded && !prevGrounded))) {
    if (Grounded) {
        if (!prevGrounded) HandleLanded()
        allowFallDamage = false;  prevGrounded = true;  jumping = false
    } else {
        if (prevGrounded) HandleStartJumping()
        prevGrounded = false
    }
    if (AnimControl.swimming) animator jumpBool = false
    ... velocity change (x and z zeroed if Locked), swim / ground / jump speed, run / walk
}
if (Diving) ApplySwimmingForce()
else { rb.AddForce(0, -gravity * mass, 0);  ResetVariables() }
```

`ResetVariables`: `if (Grounded) fauxGroundedTimer = time + 0.21`, then
`Grounded`, `standingOnRaft`, `terrainContact`, `onSlipperySlope`,
`StandingOnDynamicObject`, `targetInfo.onStructure` = false.

## HandleStartJumping

```
jumping = true
Invoke("disableAllowJump", 0.25)   // allowJump = false
Invoke("fallDamageTimer", 0.35)    // allowFallDamage = true
StartCoroutine("startJumpTimer")
if (none of: AnimControl.useRootMotion, doSledPushMode, onRope, fsmClimbBool, Diving, crouching)
    Invoke("setAnimatorJump", 0.2) // animator jumpBool = true
```

The invoked methods check nothing, `Locked` included.

`startJumpTimer`: ends at once if `jumpTimerStarted`; else `jumpingTimer = 0`,
`jumpTimerStarted = true`, then `jumpingTimer += deltaTime` every frame, forever.

## HandleLanded

```
CamFollowHead.stopAllCameraShake();  fallShakeBlock = false
StopCoroutine("startJumpTimer");  jumpTimerStarted = false   // jumpingTimer keeps its value
if (prevVelocity > 28 && !(shell or glider, prevVelocityXZ > 32) && allowFallDamage && jumpingTimer > 0.75) {
    if (!jumpLand && !Clock.planecrash) {
        jumpCoolDown = jumpLand = true
        damage = prevVelocity * 0.9 * (prevVelocity / 27.5)
                 1000 if jumpingTimer > 3.8 (shell 5; not on the glider); else 17 on the shell;
                 12 when disconnectFromGlider (also drops it, high drag for 0.65 s)
        Stats.Hit(damage, true, 0);  jumpBool = false
        if (Health > 0 && !doingJumpAttack && !doShellRideMode) {
            jumpType = 1;  trigger landHeavyTrigger;  jumpBool = false;  CanJump = false
            HitReactions.doHardfallRoutine       // 1 s: clampInputVal 0, velocity 0
            MainRotator.rotationSpeed = 0.55
            layer weights: 0 -> 1;  1, 2, 3, 4 -> 0
            Invoke("resetAnimSpine", 1)
        } else jumpLand = jumpCoolDown = false
    }
    blockJumpAttack()                            // pmControl allowJumpAttack = false
}
jumping = false
CancelInvoke("setAnimatorJump")
if (!jumpCoolDown) { jumpType = 0;  jumpBool = false;  pmControl.SendEvent("toWait");  blockJumpAttack() }
CancelInvoke("fallDamageTimer");  allowFallDamage = false
```

`resetAnimSpine`: `jumpLand = false`, starts `smoothEnableSpine`: over 0.5 s
layer 1 (and 4, unless `drawBowBool`) goes 0 to 1, then `jumpCoolDown = false`,
`CanJump = true`, `rotationSpeed = 5`. It does not touch layers 2 and 3.

## What sets and clears it

| Thing | Set | Cleared |
|---|---|---|
| `jumpBool` | `setAnimatorJump`; `Update` on a real jump | `HandleLanded`; `FixedUpdate` when swimming (inside the block); `Update` when `allowJump`, Jump not held and not `jumping`; cliff / rope / wall climb, sled, cutscene, death code (listed by string search, values not read one by one) |
| `jumpType` | 1, hard landing | 0, the next landing with `jumpCoolDown` false. No other writer |
| `landHeavyTrigger` | hard landing | nothing in code (inferred: the animator uses it up) |
| `jumping` | `HandleStartJumping`, `Update` on a jump | `HandleLanded`, `FixedUpdate` when grounded |

`Update` can't clear `jumpBool` after a fall starts: `jumping` is true.

## LockView / UnLockView

```
LockView(rigidbodyLock):
  if (!BoltNetwork.isRunning && rigidbodyLock && Grounded) { rb.Sleep(); isKinematic = true; useGravity = false }
  Locked = true;  CanJump = false;  Input.UnLockMouse()
UnLockView():
  Locked = false;  CanJump = true;  Input.LockMouse();  isKinematic = false;  useGravity = true;  rb.WakeUp()
```

## Collisions

There is no `OnCollisionStay` or `OnCollisionExit` on `FirstPersonCharacter`. A component
`TheForest.Utils.Physics.OnCollisionStayProxy` gets Unity's message and calls
`OnCollisionStayProxied` on every client on the object. The character has only
the Enter and Stay handlers, so **leaving the ground is never an event**: it is
one fixed step without a Stay. `RigidBodyCollisionFlags` (`collFlags`) does
handle the exit: it drops the object from `collCheck` and counts down.

`OnCollisionStayProxied` for each contact: `multisledContact` (client only), slope
from `getWalkableSurface`, `terrainContact`, `allowWaterJump`; and for a
**CapsuleCollider** touched with its normal over 45 degrees and `groundAngleVal` under the
limit (airborne also `velocity.y <= 3`): `CancelInvoke("disableAllowJump")`,
`Grounded = true`, `allowJump = true`. Then once:

- `collFlags.anyPointBelow`: `setGroundedParams` unless `Diving`; when
  `!prevGrounded` also needs `velocity.y <= 3 || terrainContact`.
- else, `collisionFlags == Below` (4): the first contact made by the player's
  own capsule grounds him unless `Diving`; after the loop the same test as above,
  and not `allowFauxGrounded` (head sphere contact, airborne under 3.5 s).

`setGroundedParams`: `onStructure`, `StandingOnDynamicObject`, `standingOnRaft`,
`CancelInvoke("disableAllowJump")`, `allowJump = true`, `Grounded = true`.

`OnCollisionEnterProxied` stores `relativeVelocity.y` in `prevVelocity`, x / z in `prevVelocityXZ`.

## Every writer (Assembly-CSharp)

- `Grounded`: true in `Awake`, `OnCollisionStayProxied`, `setGroundedParams`, `OffRaft`; false in `ResetVariables`, `OnRaft`.
- `prevGrounded`: true in `.ctor`; both ways in `FixedUpdate`. Nowhere else.
- `jumpTimerStarted`: true in `startJumpTimer`; false in `HandleLanded`. Nowhere else.
- `startJumpTimer` is started by `HandleStartJumping`, `Update` (a jump) and
  `playerZipLineAction.ExitZipLine` (stops, then starts), stopped by `HandleLanded`.
  After `ExitZipLine` alone `jumpTimerStarted` may still be true, and then the new one ends at once.

A write by a PlayMaker action through reflection would not show in this search.

## The landing sound

`FirstPersonHeadBob.FixedUpdate`, **skipped whole while `Locked`**. Its own
`prevGrounded`: in the air it stores `airborneStartTime = Time.time` on the edge;
on the ground again, more than `airTimeThreshold` later (0.4 *default*), it plays
the land event for the surface (`depth`, `gore`) and `PlayLandVocals` (`fall`,
from `PrevVelocity`). Swimming and rafts count as not grounded here.

## What this means for our hold

Read in our code: `PracticeRunModule.RestartHold` calls `PlayerTeleport.HoldBody` in
the restore's own frame, which sets `isKinematic`. Its comment says the hold's
first frame runs before the host's lock. `HoldBody` keeps `jumpingTimer` for the
end, and never touches `prevGrounded`, `jumping`, `jumpBool` or the invokes.

Inferred, to prove over the bridge:

- A kinematic or sleeping body gets no Stay from the ground, so `Grounded` is
  false for the whole hold.
- **Likely cause:** kinematic already, `Locked` not yet. One fixed step in that gap sees
  `!Grounded && prevGrounded` and runs `HandleStartJumping`, even on flat ground.
  Then `Locked` stops nothing: `jumpBool` comes on 0.2 s later, and without a contact
  `HandleLanded` never comes. A fall from before the hold does the same.
- If `Locked` is on first, no fall starts during the hold, but the first unlocked
  step has the same edge: `HandleStartJumping` runs once, and the next contact lands
  him, normally before the 0.2 s pose.
- `airborneStartTime` from before the hold is still there after it: a hold over
  0.4 s can end in a landing sound and voice.

To look at live: `Locked`, `isKinematic`, `Grounded`, `prevGrounded`, `jumping`,
`jumpTimerStarted` and the animator's `jumpBool` on the first frames of a hold.
