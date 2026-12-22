# Missing kinds, part A (IL): A10 to A12, and the rest of A8

Read from the installed game's `Assembly-CSharp.dll`, `PlayMaker.dll` and the
FSM exports in `docs/fsm`; no game started. "Data" = set in a prefab, read it
over the bridge. Nothing here was proved live. "Cannibal" = regular, skinny,
pale, painted, male or female; "creepy" = armsy, virginia, cowman, baby, boss.

## A10. What a cannibal is doing

### (a) Where the answer sits

Four FSMs on the `_BASE` child, as fields of `mutantScriptSetup`:

| Field | FSM | Export (female the same) |
|---|---|---|
| `pmBrain` | `global_brainFSM`: the mood | `mutant-global_brainFSM.txt` |
| `pmCombat` | `action_combatFSM` | `mutant-action_combatFSM.txt` |
| `pmSleep` | `action_sleepingFSM`: asleep, eating, going home | `mutant-action_sleepingFSM.txt` |
| `pmEncounter` | `action_encounterFSM`: feeding, mourning, ritual, noose | `mutant-action_encounterFSM.txt` |

Searching and patrolling have **no FSM**: they are `pmSearchReplace`. The FSM
state alone does not say what the cannibal does; most combat states only start
a coroutine of `pmCombatReplace`, stopped again when the state is left.

**Read these for a recording** (all cheap, no strings built):

1. `pmBrain.ActiveStateName`: `setSleeping` / `gotoCave`, `searching`,
   `passive` (stalks), `aggressive`, `fearful`, `runAwayFromExplosion`,
   `dying`, `death`, `deathFinish`, `waitForReset` (noose).
2. `pmSearchScript._searchActive` (public bool): true = the search code runs.
3. `CurrentActiveRoutine` (public int) on `pmCombatScript` and
   `pmSearchScript`: which routine **started last**. It is not cleared when
   the routine stops, so use the search one only while `_searchActive`, and
   the combat one only while `pmCombat` is enabled and in a routine state.

| Combat | | Combat | | Search | |
|---|---|---|---|---|---|
| 1 | doReset | 23 | doFlank | 1 | goToStartSearch |
| 2 | gotHit | 24 | doRunAway | 2 | goToFollowLeader |
| 3 | doDeath | 25 | doTimeout | 3 | goToLastSighting |
| 4 | deathOnGround | 26 | goToSpawn | 4 | goToCloseBush |
| 5 | deathFinal | 27 | goToExplodeRun | 5 | goToCloseSearch |
| 6 | doDraggedRescue | 28 | goToNearbyPoint | 6 | goToLongSearch |
| 7 | runToAttack | 29 | goToBackAway | 7 | moveToSearchPoint |
| 8 | doCloseAttack | 30 | goToRescue | 8 | goToTrapTrigger |
| 9 | throwFireBomb | 31 | goToGuard | 9 | goToArtifact |
| 10 | doPostAttack | 32 | goToClimbWall | 10 | goToNoise |
| 11 | doCloseCombat | 33 | cancelClimbWall | 11 | goToPlaceArt |
| 12 | doKeepAway | 34 | goToAttackBelow | 12 | goToBurnStructure |
| 13 | doRunHide | 35 | goToStructure | 13 | goToStructure |
| 14 | doStalk | 36 | goToVisibleStructure | 14 | goToPatrol |
| 15 | doFear | 37 | goToBurnStructure | 15 | goToRunAway |
| 16 | doPrayToPlayer | 39 | goToEatBody | 16 | goToRandomPoint |
| 17 | doOnRock | 40 | goToFreakout | 17 | goToEatBody |
| 18 | doOnTree | 41 | goToRockJumpAttack | 18 | goToTargetFound |
| 19 | doTreeJumpDown | 42 | goToTreeAttack | 19 | goToTargetSpotted |
| 20 | doLowTreeAttack | 43 | goToExitWater | 20 | goToReset |
| 21 | doSideWalk | 44 | goToBurning | 21 | gotHit |
| 22 | goToRandomPoint | | (38 is not used) | 22 | goToActivate |

### (b) Putting it into a state from outside

- **No public call sets a state by name.** This PlayMaker has no `SetState`;
  `ChangeState(string)` is only `SendEvent`. `Fsm.SwitchState(FsmState)` does
  it (leaves the old state, enters the new one) but is **private**: by
  reflection, with `Fsm.GetState(name)`. Prefer events.
- `PlayMakerFSM.SendEvent(string)` does **nothing** when the FSM component is
  disabled, its object inactive or the FSM finished. The combat FSM is
  disabled while the cannibal sleeps or searches. With the default
  `RestartOnEnable` (true in code; the prefab may differ) disabling wipes the
  state and enabling starts at the start state.
- A global event works from any state. Go through the brain first, then the
  combat FSM once it has left `disabled`:

| Wanted | Send |
|---|---|
| Attack mood | `pmBrain` `toSetAggressive` (enables combat). Then `pmCombat`: `goToAttack`, `toCloseCombat`, `initCloseAttack` |
| Stalk | `pmBrain` `toSetPassive`, then `pmCombat` `toBaseStalk` |
| Flee | `pmCombat` `goToRunAway`; from an explosion `pmBrain` `toSetRunAway` |
| Fear | `pmBrain` `toSetFearful` (goes to searching instead unless `targetSeenBool` is true); then `pmCombat` `toFear` |
| Search | `pmBrain` `toSetSearching` |
| Tree, rock | `pmCombat` `goToTree`, `goToRock` |
| Eat a body | `pmCombat` `goToEatBody` (needs `currentMemberGo`) |
| **Walk home and sleep** | `pmBrain` `toSetSleep`: it runs to its cave first |
| **Sleep where it is** | `pmBrain` `toReset`: `base`, 0.5 s, `setSleeping`, then `action_sleepingFSM`. This is how a spawned one starts. Eating instead: `doEating` true on `pmSleep` before |

- `base` also sets the body collider and "target up" again, and goes to
  `death` if `deadBool` is set.
- **The AI chooses again soon.** Every routine ends in a roll, and sight is
  its own loop (`mutantSearchFunctions` `toLook` / `toTrack`): without
  `targetSeenBool` on `pmBrain` the next `toActivateFSM` goes to searching.
  So a state put back is a start, not a replay of what followed. Which
  waypoint or timer a routine had reached is a local of the coroutine and
  cannot be put back.
- **To hold it still:** `mutantScriptSetup.disableForDebug()` (public) turns
  off all its FSMs, `mutantAI` and the animator scripts. There is no call that
  undoes it, it leaves the coroutines of `pmCombatReplace` / `pmSearchReplace`
  running, and it writes a log line per FSM.

### (c) Target and weapon

Target, on `mutantSearchFunctions` (`setup.search`) and `mutantAI`
(`setup.ai`):

| Member | Meaning |
|---|---|
| `search.currentTarget` (property) | who it hunts: the player, another enemy (`enemyRoot`), a structure |
| `search.lastTarget`, `lastSighting` (object placed where it last saw one) | |
| `search.playerAware`, `startedLook`, `startedTrack` | aware for 30 s; looking; following |
| `ai.target` (Transform) | where it walks: the target, or `currentWaypoint` |
| `pmCombat` variables `target`, `currentAttackerGo` | copies, rewritten each frame by `mutantAI.Update` |

- Set one with `search.switchToNewTarget(GameObject)` (public): sets all of
  them and starts `toTrack`. Nothing for a baby.
- Moving: `ai.startedRun` / `startedMove` / `startedSearch`, `ai.movingBool`;
  coroutines `toRun`, `toWalk`, `toSearch`, `toStop` started **by name** on
  `mutantAI` (they stop each other by name).

Weapon: no field names it; it is **which object under
`setup.charLeftWeaponGo` is active**, on `mutantPropManager`
(`setup.propManager`):

| Object | Who |
|---|---|
| `Club` | regular and painted males, leaders |
| `FireStick` | firemen (`enableFiremanProps`) |
| `regularStick` | skinny males, 4 in 10; the animator bool `skinnyHasStick` must match |
| `regularWeapons[0..2]` | instead of the club, `hasRegularWeapon` true |
| `advancedWeapons[0..2]` | `enableAdvancedWeapon` has no caller in that class and is private: looks unused |
| none | pale and pale skinny |

- **A regular weapon only appears if the player owns that item**
  (`enableRegularWeapon` checks `Inventory.Owns`), after day 15 (painted: any
  day), about 1 time in 3 for non leaders.
- No "equip one" call that takes a name. To copy: set the same objects active.
  The `enable...Props` / `setRegularMale` calls **roll the look again**
  (`regularMaleDice`, `LeaderDice`); the dice argument counts only with
  `dummySetup`, i.e. on dead bodies.
- The hand itself (`charLeftWeaponGo`) is switched off while it sleeps or
  feeds, so weapon shown = both active. `setup.heldMeat` is switched every
  frame from the feeding pose; `setup.fireBombGo` is a bomb in hand.
- Females: their variant is `setupBodyVariation` (`femaleDice`, `FireDice`);
  what they hold is data.

### (d) The pose

- **`Animator.Play(hash, layer, time)` is enough to show it, not to keep it.**
  Nothing in the cannibal code plays a state by name: every change comes from
  the animator's **parameters**, so the next transition is taken from those.
  Put back parameters first, then `Play` on each layer.
- Rewritten by code all the time, no use restoring: `TargetDir`,
  `playerAngle`, the four go-forward / left / right / back bools (from
  `ai.targetAngle`), `Speed` (every 0.3 s while walking or running),
  `sleepBOOL` and `randInt1` (each frame while asleep), `animator.speed`
  (each frame from `ai.animSpeed`).
- Everything else stays as last set. The four that make the *kind* move right
  are what the game itself keeps (`mutantTypeSetup.storeDefaultParams` /
  `setDefaultParams`): `onCeilingBool`, `skinnyBool`, `paleMutantBool`,
  `mutantType` (float).
- **Two traps.** `mutantVis` turns the animator off beyond 220 m, or beyond
  180 m when not on screen. Turned on again it fires `resetTrigger`, one frame
  after enabling, which can throw a pose away. It also starts every enabled
  cannibal as "off" for the first second (`initDisable`), so a pose set right
  after a spawn is lost; wait until `mutantVis.animEnabled` is true.
- A copy for a replay has none of these scripts, so there `Play` alone holds,
  with `animator.speed` 0 or the recorded time played each frame.
- Between 30 and 180 m off screen only the renderers and props are hidden
  (`animReduced`); beyond 30 m the low body is shown (`lowRendererGo`,
  `lowSkinnyGo`) in place of the main one.

## A12. Effects on a cannibal

`EnemyHealth` (on the `_BASE` child) holds nearly all of it.

| Effect | On when | Shown by |
|---|---|---|
| Flames | `Fire[i].activeSelf` (public `GameObject[]`), also `onFire` (public bool) | a **separate, parentless** object per entry, see below |
| Burnt skin | `alreadyBurnt` (public bool) | material `Burnt` on `MySkin` and both low bodies |
| Wounds | `_Damage1` to `_Damage4` in `MySkin`'s property block | same values are animator floats `skinDamage1` to `4` |
| Poisoned | `poisoned` (public bool) | `_Color` in the same property block |
| Blood spurt | each hit, no flag | two pooled particles |
| Arrows stuck in it | `arrowStickToTarget.stuckArrows` (public, `Dictionary<Transform,int>`) | real child objects of the joints |
| Torch | `mutantPropManager.FireStick.activeSelf` (= `setup.fireWeapon`) | child object |
| Leader's lights | `mutantPropManager.lights[i].activeSelf` | child objects |
| Fire bomb in hand | `setup.fireBombGo.activeSelf`; lit = its `mutantFireBombSetup.fireGo.activeSelf` | child objects |

### Flames

- `Fire[i]` is only a marker under a bone. Its `spawnParticleController`
  makes the flame when enabled: `Instantiate(go)`, no parent, then
  `enemyParticleFireController` copies the marker's **position** each frame.
  The live flame is its public `spawnedPrefab`.
- **The flame outlives `onFire` by about 7 s.** `disableBurn` switches the
  markers off, but on a cannibal that does not remove the flame
  (`spawnParticleController.animal` false); it ends by its own duration, set
  to burn time + 7 s. On animals (`animal` true) it goes at once. So record
  "`spawnedPrefab` exists", not only `onFire`.
- Burn time: **4 s** when not doused (`singeBurn`). Doused with fuel: 7 to
  14 s random, 10 s for `creepy_fat`, 5 s for a fireman or the boss. A
  damage tick each second from the 2nd. The boss does not burn before she has
  transformed.
- **On a copy:** `Instantiate` the marker's `spawnParticleController.go` at
  the copy's bone, `SendMessage("setFollowTarget", bone)`, and destroy it
  yourself. If the copy keeps that script, switching the marker on makes a
  flame by itself, but destroying the copy leaves the flame in the world
  until its `destroyTimer` ends (`setFireDuration(seconds)` on the marker
  sets both). Nothing in these scripts does damage (other
  scripts on the flame prefab are data).
- At death the flames move to the ragdoll
  (`mutantTransferFire.transferFireToTarget`), same objects, new parent.
- Burning loop: `StartOnFireEvent` runs **only for a creepy that was doused**.
  A regular cannibal starts no fire loop in code; an emitter on the flame
  prefab is possible (data).

### Wounds, burnt skin, poison

- Regular cannibals: each hit adds 0.5 up to 1 to one region and to
  `_Damage4` (all over). Region by the hit point: above 1.1 m `_Damage1`, one
  side `_Damage3`, the other `_Damage2`. `_Damage2` never passes 0.5 (the game
  forgets to read its old value).
- Creepies: all four = 1 - `Health` / `maxHealth`; a baby: all four 1.
- They never heal; `OnEnable` sets them to 0. Burning and explosions add them
  too.
- **To read:** `MySkin.GetPropertyBlock(block)`, `block.GetFloat`. The
  animator floats are cheaper if the animator is read anyway, but the
  prefab's controller must have them (data). **To show:** set the block on
  the copy's main skin. The low body beyond 30 m never gets wounds.
- Burnt skin also comes from an explosion, without any flame. It stays until
  the cannibal is disabled (`defaultMat` back).
- Poison colour: `Scene.SceneTracker.poisonedColor`; normal
  `regularMutantColor`, pale and not skinned `paleMutantColor`. 30 s (20 s
  for `creepy_fat`). Reading `_Color` from the block covers all three.

### Blood, water, arrows

- Blood: `BloodActual()` (public), 0.1 s after a hit: `PoolManager
  .Pools["Particles"].Spawn` of `Prefabs.Instance.BloodHitPSPrefabs[0]` and
  `[1]` at `BloodPos.position`, held there 0.2 s. Do not call it on a live
  one for show: it can drop a tooth pickup. For a copy
  `Prefabs.Instance.SpawnBloodHitPS(index, place, rotation)` (public) does
  the same without the tooth.
- To see it while recording: patch `BloodActual`; the player's weapon hits
  spawn their own in `weaponInfo` (same two prefabs).
- Water: `enemyAnimEvents.doWaterSplash`, `doWalkSplash`, `doRunSplash` and
  `creepyAnimEvents.doWalkSplash` spawn `waterSplash...` from the same pool.
  `doRunSplash` uses the walk one.
- Arrows: the dictionary's value is the index into `stickToJoints`, place and
  turn are local to that joint; the kind is in `stuckArrowsTypeList` (0 plain,
  1 bone, 2 modern, 3 bolt; models `fakeArrow...Pickup`, `fakeBoltPickup`).
  Cleared on spawn.
- `EatenTorso` and `TorsoBlood` are only ever switched off: nothing to record.

### Torch, lights, bombs

- The fireman's torch is on from spawn (`enableFiremanProps`), off while he
  eats (`setupFeedingProps`), on again in `dropHeldMeat`. No code lights or
  puts out its flame: the flame and light are part of the object (data).
- `lights`: a regular leader in the open at night only, checked every 5 s
  (`mutantDayCycle.setNightMutant` / `setDayMutant`).
- All of these sit under `mutantVis` hiding: off screen beyond 30 m `props`
  and `hideGo` go inactive while `activeSelf` of the children stays. **Read
  `activeSelf` of the item**, as for weapons.
- Fire bomb, from animation events: `bombEquip` (shown), `bombLight` (lit),
  `bombThrow` (hidden, and a new `setup.thrownFireBombGo` flies), `bombDisable`.
  A dynamite man shows no bomb in hand; the belt is
  `mutantPropManager.dynamiteBelt`. The thrown one breaks on its first
  collision (`mutantFireBombSetup.doBreak`), unless it touched water.

### Creepies and the boss

- Same fields. `setupCreepyFire` is on their **ragdoll**, not the live one.
- Armsy, virginia, cowman steps shake the view: `creepyAnimEvents.footStomp`
  within 26 m, `LocalPlayer.HitReactions.enableFootShake(distance, 0.3)`
  (`footStompFast` 0.15). No particle in that code.
- Not found in code: any other effect object for armsy or virginia, so it
  would be part of the prefab or its animation. The boss's births are in A8.

## A11. Enemy and animal sounds

`f-sound.md` says how a sound is seen and played back. Here: who plays, what
loops, how to silence a hidden live one.

### Who plays what

| Who | Through | Fields with the paths (values are data) |
|---|---|---|
| Cannibals | `enemyAnimEvents`, methods called by animation events: steps, swing, falls, landings, screams | its public `...Event` strings |
| Cannibals and creepies | `EnemyHealth` | `HurtEvent`, `DieEvent`, `DieByFireEvent`, `OnFireEvent` |
| Their hits | `enemyWeaponMelee` | `weaponHitEvent`, `parryEvent` |
| Creepies | `creepySfx.PlayerSighted`, `creepyAnimEvents.playerSighted` | `playerSightedEvent`, `playerSightedSound` |
| Boss | `creepyAnimEvents` | `girlIdleEmitter`, `bossFightMusic` |
| Anything with `FMOD_AnimationEventHandler` | `playFMODEvent(path)`, path written in the clip | none |
| Animals | `animalAI`, `animalHealth`, `boarEvents` | `startleEvent`, `onFireEvent`, `attackEvent` |
| Fish, shark | `Fish` | `dieEvent`, `sharkAttackEvent` |
| Birds | `lb_Bird.PlayEvent` | `SongEvent`, `DieEvent`, ... |
| Worms | `wormSingleController`, `wormAnimEvents`, `wormExplosionTrigger` | `event:/mutants/creepies/Worm/worm_idle`, `.../worm_fall_impact` in code; `wingFlapEvent` |

- Cannibal sounds carry two parameters: `type` (0 female, 1 skinny female, 2
  male, 3 skinny male, 4 fireman, 5 leader, 6 pale, 7 creepy, 8 armsy, 9 baby,
  10 none) and `actor` (0 or 1, private, rolled in `Start`). Play back with
  both, or the voice may be another one. **Not** given to footsteps, which go
  through `PlayOneShot` and only within 40 m of the player.
- Sounds triggered by the Mecanim events stop beyond 75 m (`mutantVis`).

### What loops

Known from code: the worm's idle, the burning loop, the boss's idle emitter,
the boss music. Every other `enemyAnimEvents` or
`FMOD_AnimationEventHandler` sound may loop: both ask `isOneshot`, and end a
loop **when layer 0 leaves the state it started in**. Which paths loop is
data: `EventDescription.isOneshot` on each path settles it.

### Silencing one live enemy, and back

- **No bus or VCA for enemies in the code**: only `vca:/SFX` (everything) and
  `bus:/Music`. So it has to be per sound.
- **Suggested, not proved live:** in the patch on `EventInstance.start()`,
  when the sound belongs to a hidden enemy, call `setVolume(0)` on that
  instance and let `start()` run. At the hide, do the same for loops already
  running; at the end `setVolume(1)` on those still valid. The game's own
  bookkeeping then stays right and a loop comes back where it is.
- **Do not skip `start()`** for loops: an emitter thinks it has started and
  never tries again, and an animation loop stays blocked until the state
  changes. For a one-shot, skipping is harmless (cleaned up as stopped).
- **Whose sound is it?** The instance does not say. Running loops are in
  private lists `loopingEvents` (`enemyAnimEvents`,
  `FMOD_AnimationEventHandler`), `FMOD_StudioEventEmitter.evt`,
  `EnemyHealth.onFireEventInstance`, `wormSingleController.wormLoopInstance`,
  `lb_Bird.eventInstances`. For a new one, compare its place with the hidden
  enemies' places at `start()`, or set a flag around the methods above.
- Switching the enemy's object off also silences it: `OnDisable` stops its
  loops and emitters; `enemyAnimEvents` one-shots play out (10 s at most).
  On again, emitters with `startEventOnAwake` restart, animation loops only
  at their next event, a worm's only by `setWormIdleLoop(true)` (public). But
  it also resets its FSMs (A10).
- Turning off `mutantVis.mecanimEmitter` alone does not hold: `mutantVis`
  turns it on again each frame within 75 m.
- **A replay copy** without these scripts makes no sound. Set its
  `Animator.fireEvents` to false, else Unity logs an error per clip event
  that finds no receiver.

## A8, the rest: babies

- **Health:** `EnemyHealth.Health` (public int), as for all others;
  `maxHealth` is data. Low health shows no steps: a hurt baby is fully
  bloody.
- **Removal without a body, one call:**
  `mutantTypeSetup.removeFromSpawnAndExplode()` (public, on the root). It
  leaves the spawner's `allMembers`, takes it out of `activeBabies`, lowers
  `amount_baby`, and despawns from pool `enemies` (destroys it if it is not
  from the pool). Despite the name it makes no explosion or ragdoll.
- **Trap, for cannibals too: taking out the last member destroys the
  spawner.** Both `removeFromSpawn` calls then run `updateSpawnManagers`:
  `Destroy(spawner.gameObject)`, `mutantController.numActiveSpawns` one down,
  after day 1 also that kind's `numActive...Spawns` and the spawn manager's
  `desired...` / `offset...` (not for babies), and the next wave in horde
  mode. A restore that needs the spawner must not empty it this way: put the
  new ones in first, or use the plain `Despawn` below and set `allMembers`
  and the amounts itself.
- `removeFromSpawn()` does the same **without** despawning, and ignores a
  second call for 15 s. A plain `Despawn` clears the lists (`OnDespawned`)
  but leaves `amount_baby` and `allMembers` as they were.
- **Death:** `EnemyHealth.Die()`: sound, `removeFromSpawn`, ragdoll thrown
  from the attacker, despawn. If it is on fire it stops after
  `removeFromSpawn`; ragdoll and despawn are then in
  `babyAnimEvents.enableRagDoll`, which nothing in code calls by name, so
  expect an animation event at the end of the burning clip.
- **Boss's babies:** `creepyAnimEvents.birthLeft` / `birthRight` do
  `Instantiate(babySpawnPrefab)` and list that object in
  `girlMutantAiManager.spawnedBabies`. A spawner with `bossBabySpawn` marks
  its babies `mutantTypeSetup.bossBaby`; those die by themselves 300 s after
  spawn, and run at animator speed 1.35 instead of 1.18.
- **FSMs, open:** `pmCombat` is there; the state names are not in the code
  and `docs/fsm` has no export of a baby. Read over the bridge:
  `mutantScriptSetup.pmCombat.FsmStates` names on a live baby, and which of
  `pmBrain`, `pmSleep`, `pmEncounter`, `pmMotor` are null.

## Not read

- `mutantBabyAnimatorControl` (movement and idle choice of a baby).
