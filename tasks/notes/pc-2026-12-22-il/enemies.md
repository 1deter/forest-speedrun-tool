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

## A11, A12, the rest of A8: not written yet

Pointers found on the way (not answers):

- **A11.** `enemyAnimEvents` (`setup.enemyEvents`) holds the event paths as
  public strings (`walkFootstepEvent`, `runFootstepEvent`, `weaponSwooshEvent`,
  `sightedScreamEvent`, ...) and plays them in the private `playFMODEvent`.
  Callers may be the Mecanim event system rather than the clips:
  `MecanimEventEmitter`, `MecanimEventManager` (firstpass) and
  `mutantAI._mecanimEventPrefab`; `mutantVis` turns the emitter off beyond
  75 m (default). Creepies: `creepyAnimEvents`, `creepySfx`.
- **A12.** Start at `EnemyHealth`, `enemyParticleFireController`,
  `setupCreepyFire`, `mutantTransferFire`, `mutantPropManager.setSkinDamage1`
  to `4` and `bloodPropertyBlock`, `FireStick`, `propManager.lights`;
  bombs in `enemyAnimEvents.bombEquip` / `bombLight` / `bombThrow`.
- **A8.** `mutantTypeSetup.setBaby`: a baby has `pmCombat` and maybe no
  `pmBrain` (the code tests for it); `sleepOnAwake` and `bossBaby` are
  variables of its `pmCombat`. Next: `mutantBabyAnimatorControl`,
  `mutantTypeSetup.OnDespawned` / `removeFromSpawn` / `updateSpawnerAmounts`,
  `EnemyHealth.Die`.
