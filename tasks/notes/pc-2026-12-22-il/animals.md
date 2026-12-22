# Missing kinds, part A (IL): A1 to A9

The questions: project file `enemies/missing-kinds-questions.md`. Read from
the readable listing of `Assembly-CSharp.dll`; no order here was re-checked
with `tools/ILScan`, nothing was proved live. "Data" = prefab value.
**A10, A11, A12: not started.**

"Creatures pool" = `PoolManager.Pools["creatures"]`.

## A1. Fish: `Fish` (one type for fish and sharks)

`FishMovements`, `FishZone` and `fishPosFix` are small helpers; `Fish` does
the swimming.

- **Place and heading:** the root's own Transform. `LateUpdate` moves it by
  `forward * Speed * deltaTime` and turns it. No child carries the place.
- **Fields:** public `Speed`, `rotateSpeed`, `Dead`, `Flee`, `home`,
  `attack`, `attackCoolDown`, `spearedBool`, `health`, `typeShark`,
  `typeCaveFish`, `spawner` (GameObject), `controlScript` /
  `controller` (property), both `animalController`. Private: `direction`
  (wanted heading), `oceanCheck`.
- **Its look must be recorded:** `setupFishType()` picks a random
  `fishTypeInt` (public) at `Start` and on every enable, and sets
  `mySkin.sharedMesh / sharedMaterial` from `fishTypeMesh[]` /
  `fishTypeMat[]`. Not for cave fish and sharks. A cave fish instead gets a
  random `localScale` of 0.35 to 0.5 in `Start`.
- **Animator:** yes, on the root (`animator`). Parameters set: float
  `Direction`, bool `Dead`; its speed is `Speed` (cave fish x 2.3). It is
  **switched off while the fish is off camera**; a fish with a spawner then
  also stands still (its place is only written when on camera). Not sharks.
- **Spawner:** `animalController`, one per pond / sea area / cave pool.
  - Fields (public): `fishGo` (prefab array), `fishAmount`, `fishSpawnDist`,
    `fishSpawnRange`, `oceanFish`, `caveFish`, `sharkFish`, `allFish` (the
    live ones), `totalFish`, `fishCountOffset`, `fishSpawned`,
    `FishSpawnBackCounter` (`Queue<float>` of game times), `fishPlayerDist`.
  - Every 4 s: nearest player within `fishSpawnDist` and not `fishSpawned` ->
    spawns one a frame until `totalFish + fishCountOffset` reaches
    `fishAmount * GameSettings.Animals.FishMaxAmountRatio`, at a random place
    5 m to `fishSpawnRange` from itself, at its own height.
  - Beyond that distance: despawns all of `allFish`, clears it, `totalFish`
    0, `fishSpawned` false. So coming back gives **new** fish at new places.
  - A death or spearing queues `ElapsedGameTime + FishRespawnDelay` and adds
    1 to `fishCountOffset`; it is taken off again when that time passes.
- **Spawn one at a place:** private
  `SpawnAnimal(GameObject prefab, Vector3 pos, AnimalType type)` with
  `Fish` = 4. It does the pool spawn, `startFish(controller object)`,
  `setOcean`, `setCave`, `totalFish++`, `allFish.Add`, `Fish.controller`.
  It adds a random -0.4 to 0 m to the height, so set the place afterwards.
- **Despawn one:** creatures pool `Despawn(transform)`, plus
  `allFish.Remove` and `totalFish - 1` by hand (`Fish` does neither on
  despawn).
- **Killed (`Hit` / `HitReal` / `Explosion` -> private `Die()`):** no new
  body. The **same object** becomes the pickup: `Dead`, `Blood` switched on
  and unparented, `MyTrigger` (the pickup trigger) switched on (5 s later
  after a blast), its Rigidbody gets gravity, `destroyAfter` is enabled, and
  it keeps gliding to a stop over 10 s. It plays `dieEvent`.
- **Speared (`weaponInfo.OnTriggerEnter` -> `DieSpear`):** the fish is
  parented to the weapon at `SpearTip` (cave fish `SpearTip2`), added to
  `weaponInfo.spearedFish`; `weaponInfo.MyFish` (public getter) is the fish
  on the spear. `spearedBool` true, collider off, kinematic, out of
  `allFish`, `MyTrigger` on.

## A2. Sharks: the same `Fish`, `typeShark` true

- **State:** circling = `attack` false; attacking = `attack` true (12 s at
  most); `home` = turning back. No target field: it always takes the player
  nearest to itself.
- **Attack starts** (checked every 3 s) when the player's
  `targetStats.inWater`, no `attackCoolDown`, shark under 70 m from its
  spawner and player under 40 m away: `Speed + 4`, `rotateSpeed + 3`.
- **Bite:** under 8.7 m: animator trigger `attackTrigger`, sound
  `sharkAttackEvent`, cool-down 7 s. The collider is only on during the
  state `swimBite`, normalized time 0.09 to 0.19.
- **Damage:** `OnTriggerEnter` with the player sends `getHitDirection` and
  **`HitShark(55)`** up from the collider hit. A copy must lose `Fish` or
  its collider.
- **Spawner:** `animalController` with `sharkFish` true; everything in A1
  (caps, `allFish`, distances) applies.
- **Animator:** always on, speed `Speed / 8`, plus bool `hit` for 0.5 s.
- **Death:** bool `Dead`, glides on, and after **3.3 s** private
  `doRagDoll()`: `clsragdollify.metgoragdoll` (a separate ragdoll object)
  and `Object.Destroy(gameObject)`, not a pool despawn.
- `sharkGoRagdoll` / `coopDeadSharkSetup` belong to dead sharks lying in the
  world: a touch of the player or a weapon swaps one for its `ragDoll`.

## A3. Birds: `lb_Bird`, `lb_BirdController`

- **The controller:** `Scene.SceneTracker.birdController`.
- **Live birds:** `myBirds` (public `GameObject[]`), made once: size
  `maximumNumberOfBirds`, instantiated in turn from `birdPrefabs`, then
  switched off. **Alive = `activeSelf`.** No pool manager; the array never
  changes, so an index names a bird for the whole session.
- **How many:** public `idealNumberOfBirds`, `maximumNumberOfBirds`; at
  night a third. Their base is `initIdealBirds` / `initMaxBirds` (public):
  each death takes 1 off, 1 comes back every 120 s. Hard survival: 4 ideal.
- **Spawn (private `SpawnBird(GameObject player)`, every 5 s when short):**
  picks a switched-off one, puts it 60 to 70 m **behind** the player and 30 m
  up, `SetActive(true)`, private `activeBirds + 1`,
  `BirdFindTarget(bird)` (public).
- **Despawn: `Unspawn(GameObject)` (public):** to (0,0,0), switched off,
  `activeBirds - 1`. Done beyond `unspawnDistance` (one bird checked a
  second) and for all of them in caves.
- To put one back at a place: do the four steps of the spawn by hand. No
  method takes a place.
- **One type for all:** public bools `typeSeagull`, `typeSparrow`,
  `typeCrow`, `typeRedBird`, `typeBlueBird`. Seagulls only spawn within
  120 m of a `beachMarkers` entry; the other four only away from them.
- **State (public bools):** `flying`, `landing`, `onGround`, `perched`,
  `takeoff`, `fleeing`, `flyingToPerch`; `target` (Vector3),
  `currentPerchTarget`, `distanceToTarget`. During the landing glide both
  `flying` and `landing` are true. `perched` is never set back to false in
  this class, so trust it only with `onGround`.
- **What moves it:** in the air its own code (coroutine `FlyToTarget`, on
  the root, `flyingSpeed * Time.deltaTime`, root motion off); on the ground
  the Animator's root motion (hops). Animator on the root: bools `flying`,
  `landing`, int `hop`, triggers `sing` `peck` `ruffle` `preen`, floats
  `IdleAgitated`, `flyingDirectionX`.
- **Death (`Hit`, `Explosion`, `Burn`):** `DieEvent`, a ragdoll from
  `clsragdollify.metgoragdoll` (burning if by fire), then `Unspawn`: the
  same object flies again later.
- **Feather:** not on death: 1 in 10 when it flies away (`FlyAway` ->
  `MyFeather` instantiated).
- **Sounds:** `SongEvent`, `FlyAwayEvent`, `HitEvent`, `DieEvent`,
  `StartleEvent` (public strings).

**Bats** (not asked) are outside all of this: `batHealth` / `batController`,
an old `Animation` component, despawned from the creatures pool if there.

## A4. Geese: `newGooseAi`, `gooseHealth`, `gooseController`

- `gooseAi` is an unused older type (nothing refers to it).
- **Flock:** `gooseController.spawnedGeese` (public `List<GameObject>`),
  `leader` (public Transform), `spawnAmount`, `lakes`, `landingPoints`,
  `currLandingPoint`. The console finds the controllers under the object
  `gooseControllerGo`.
- **Not pooled:** `Object.Instantiate(goose)`, `Object.Destroy`. Each new one
  must get `startGoose(controller object)` a fixed step later, or its
  `Update` returns at once.
- In a cave: the whole flock is destroyed (`disableGeese()`, public);
  coming out spawns a new one. A dead goose is replaced one at a time, at
  least 50 s apart, only while the first one is not flying.
- **Take-off:** `doTakeOff` 60 to 120 s after a spawn, later 120 to 200 s.
- **State:** public `flying`, `takeOff`, `following`, `leader`, `Flee`,
  `Speed`, `currLake`, `currLandingPoint`; private `landing`, `onWater`,
  `headingToLanding`.
- **Place:** root Transform, own code. The **bank in flight** is on the
  Animator's child (`rotateTr.localEulerAngles.z`), so record that too. When
  neither flying nor visible it does not move at all.
- **Animator:** on a child; float `Direction`, int `idleType`, trigger
  `idleVarTrigger`, bools `fly`, `landing`, `glide`. Two meshes:
  `highMesh` under 45 m, `lowMesh` beyond (one renderer on at a time).
- **Death:** `gooseRagdollify.metgoragdoll`, then the root is destroyed.
  No sound call in `gooseHealth`. `gooseAnimEvents` makes a splash particle
  per foot while running on water.

## A5. Sea turtles and tortoises

- **Sea turtle:** `animalController` (the type that spawns fish) with
  `turtleAmount` > 0. Fields: `turtleGo`, `turtleAmount` (1 in hard
  survival), `turtleSpawnDist`, private `currTurtleAmount`, public
  `setSpawnDelay`, `addSpawnDelay`. One at a time, 5 to 20 m from the
  controller. Not while the player is in a cave.
- **Why no `AnimalDespawner`:** that component is only added by
  `AnimalSpawnController.AttachAnimalToNetwork`, on the animal zones' path
  (and by a trap, only when hosting). `animalController` never adds it.
- **What despawns it instead:** its own `animalSpawnFunctions.updateSpawn`,
  every 2 s: nearest player over `despawnDistance` or over 100 m ->
  `animalSpawnFunctions.despawn()` (public): pool despawn and
  `controller.seCurrTurtleAmount(-1)`. **Use this call for a turtle**; a bare
  pool despawn leaves the count too high and the beach spawns fewer.
- **To put one back:** `animalController.SpawnAnimal(turtleGo, pos, Turtle = 1)`
  (private): sets the count and `animalSpawnFunctions.controller`.
- A killed turtle adds 120 s to `addSpawnDelay` **each time** (it adds up).
- **Tortoise:** `animalSpawnFunctions.tortoise` true. `animalController`
  still has code for it (`tortoiseAmount`), and so has the zone path; which
  one a placed controller uses is data. A pooled one with an
  `AnimalDespawner` came from a zone.
- **Turtle's place:** the root (`Rigidbody.MovePosition` in
  `turtleAnimatorControl.OnAnimatorMove`); animator bool `swimming`.

## A6. Trapped and caged animals

- **Rabbit trap and fish trap: `trapTrigger`** (`rabbitTrap` / `fishTrap`,
  public bools).
  - **Which animal:** `TrappedName` (string, the pool object's name, empty
    when none) and `TrappedGo` (public property). Sprung: `sprung` (public)
    and `SprungTag` (property; the building's tag is `trapSprung`).
  - **A catch replaces the animal:** the one that walked in is despawned and
    a **new one of the same prefab** is spawned by private
    `SpawnTrappedAnimal(string name)` (`Prefabname` cuts "(Clone)" off), so
    **a caught animal is in the creatures pool**. A fish gets a new random
    look then.
  - `SpawnTrappedAnimal` is also the call to put one in: it sends
    `setTrapped(trap)`, sets `trappedGo` and saves the name. It does not
    spring the trap; private `TriggerRabbitTrap(bool skipAnimation)` does.
  - Land animal: `animalHealth.Trapped` / `Trap`, the FSM event `toTrapped`,
    kinematic, not reparented. Fish: `Fish.setTrapped` **parents it to the
    trap** and runs `DieSpear` (dead, `controller` null).
  - Far from the player it is despawned and `TrappedName` kept; near again a
    new one is spawned.
  - **Release:** `releaseAnimal()` (public) clears the name and sends
    `releaseFromTrap`. Died: `setAnimalAsDead()`. Fish taken:
    `removeFishFromTrap()`.
- **Rabbit cage: `RabbitCage`.** No animals, only a number: private
  `Rabbits` (saved), property `RabbitsReal`, at most 7. The first n of
  `RabbitRender` (public `GameObject[]`) are switched on; those are only
  pictures (`cagedRabbitController`, an Animator with int `idleType`). Set
  the number and switch the objects; `AddRabbit()` / `TakeRabbit()` are
  private and the second one also gives the runner a rabbit.
- `CoopAnimal` holds nothing: it is the snow skin (`isSnow`), smoothing and
  multiplayer blood.

## A7. Who spawns from the creatures pool

By name in code, all of them:

| Caller | For |
|---|---|
| `AnimalSpawnController.SpawnOneAnimalForZoneOfType` | the zones |
| `animalController.SpawnAnimal` | fish, sharks, sea turtles (and lizard, rabbit, tortoise, raccoon, deer when a controller asks for them), **no zone** |
| `trapTrigger.SpawnTrappedAnimal` | caught animals, **no zone** |
| `DebugConsole` (spawn an animal) | the console |

`TheForest.Items.World.PickUp` also names the pool, but only as the default
of `_poolManagerPool`. Prefabs with a spawn helper component of their own,
or an FSM that spawns, are data and not covered.

Not in any pool: geese, birds. `BundledPrefabSpawnPoolManager` is a second
way for zone animals, reached only from
`AnimalSpawnController.SpawnFromAssetBundle`, which nothing calls by name.

## A8. Babies

- **Spawned by** `spawnMutants`, private coroutine `spawnBaby()`:
  `amount_baby` (public) babies from the pool **`enemies`**, prefab `baby`
  (public), 2 m to `range` from the spawner. The count of a family with a
  Virginia is random, 2 to 5 (`mutantController`), and only half the time.
- **After the pool spawn** each gets, in this order: `setFollower(leaderGo)`
  if there is a leader, `setInstantSpawn`, `setBossBaby`, `setOldMutant`,
  `setBaby(spawner)`, `setInCave`, (`setInCave(true)` for a sinkhole),
  `setSleeping`, `addToSpawn(spawner)`. Its place is held by
  `fixMutantPosition`.
- **No call spawns one at a place.** The console's way: make a spawner
  object, set `amount_baby = 1` and the others 0. Moving that spawner is how
  to choose the place (still 2 m or more off).
- `mutantTypeSetup` adds it to `mutantController.activeBabies` and, on
  removal, takes it off and lowers `spawner.amount_baby`.
- Not read: the baby's FSM names, its health field, the exact removing call.

## A9. Worms

`wormHiveController`, all fields public unless said:

| Field | What |
|---|---|
| `activeWormSingle` | **every** living worm, attached ones too |
| `activeWormTrees`, `activeWormWalkers`, `activeWormAngels` | the forms standing now |
| `wormPrefab`, `WormTreePrefab`, `WormWalkerPrefab`, `WormAngelPrefab` | prefabs |
| `spawnFormCoolDown` | `Time.time` before which no new form starts (4 to 5 s after one ends) |
| `anyFormSpawned` | any form standing |
| `minWorms` 12, `maxWorms` 35, `maxRespawnAmount` 80 | defaults |
| `respawnCount`, `currentWorms`, private `init` | |

- **The hive is spawned** by `girlWormSpawner` (the boss's remains): it
  instantiates `wormSpawn` and sets `minWorms` 1, `maxWorms` 34. No other
  code makes one; hives placed in caves are data.
- `Start` + 0.25 s: `minWorms` worms, all at the hive's own place.
  `SpawnWorm(Vector3)` (public) makes one **at a place**. Not pooled.
- **Removed:** the hive destroys itself once `activeWormSingle` is empty.
  A loose worm over 300 m from the player dies by itself.
- **A form is chosen by the worms** (`wormSingleController`), not by the
  hive: by the count (`minAngelFormAmount`, `minWalkerFormAmount`,
  `minTreeFormAmount`), the distance to the player (walker 45 to 100 m, tree
  under 15 m) and chance.
- **A worm's place:** alone, its own root Transform (a Rigidbody). Attached:
  it glides to the joint for 2 s, unparented, and **then** its
  `transform.parent` is the form's joint; `Detach()` (public) unparents it.
  So `transform.position / rotation` (world) is right in every case.
  - Fields: `attached`, `currentAttachJoint` (index), `currentJointPos`,
    `currentAttachController` (`wormAttachController`), `currentFormSpawn`.
    There is no field with the joint's name; it is `transform.parent`.
  - The body is also shifted by `offsetTr.localPosition` (public child), and
    its two ends are pulled by `ConnectorJointTop` / `ConnectorJointBottom`,
    which are **reparented to anchors on a neighbour**. A copy must record
    those joints in world space, or its ends stay behind.
  - Its world rotation is needed: attached, it is the joint's rotation
    turned by 90 degrees and by a random pitch and roll.

## Traps for the build

1. A fish's and a trapped fish's look is random on each enable: record
   `fishTypeInt` (and the scale of cave fish).
2. Copies of sharks bite: strip `Fish` first.
3. Turtles and fish have counts on their `animalController`; use the calls
   above, not a bare pool despawn.
4. Birds are never new objects, geese always are.
