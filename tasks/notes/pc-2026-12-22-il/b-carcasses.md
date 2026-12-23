# B. Carcasses (IL)

From the readable listing; order not re-checked with `tools/ILScan`, nothing
proved live. "Data" = prefab value.

## 1. `clsragdollify.metgoragdoll`

- `public Transform metgoragdoll(Vector3 velocity)`, instance. Returns the
  **root Transform of the new body**.
- Prefab: public `Transform vargamragdoll`. Made with `Object.Instantiate` at
  the component's own place and turn, no parent; `localScale` copied unless
  public `ignoreScale`.
- Pose: private `metcopytransforms(source, dest, velocity)` sets world
  position and rotation, then for each child of the **ragdoll** looks up the
  child with the same name under the source and repeats. So it is bone by
  bone, by name; a ragdoll child with no namesake keeps its prefab pose, and
  so does everything below it. Scale is not copied. With `hackVelocity` true
  only the root is copied.
- Velocity: only when it isn't zero **and** `hitTr` is set, each copied bone
  with a Rigidbody gets `velocity * 1.5` plus a random sideways push. Animals
  pass zero: they fall by gravity alone.
- Then the look, by SendMessage to the ragdoll root: `setSkin(Material)`,
  `setSkinDamageProperty(MaterialPropertyBlock)`, `enableFire`,
  `enableBurntSkin`, `doSkinSetup(int)` (fish), and stuck arrows / flames are
  moved over. For animals the material is
  `animalSpawnFunctions.meshRenderer.sharedMaterial`; the blood is floats
  `_Damage1` to `_Damage4` in the block.

A postfix on `metgoragdoll` therefore sees both ends: `__instance` (the dying
animal) and `__result` (the body, posed and dressed).

## 2. Animals

- **Death:** `animalHealth.Die()` (private) -> `animalAI.goRagdoll()`
  (public) -> `ragdoll.metgoragdoll(zero)`, then the live root is despawned
  to the creatures pool (or destroyed), same call.
- **Bodies that do not come from `metgoragdoll`:**
  - `animalAI.goBurntRagdoll()` instantiates `BurntRagdoll` (no pose copied).
    No direct caller in this assembly.
  - `animalHealth.Explosion()` instantiates `explodedGo` if set (no pose),
    else `goRagdoll()`.
  - Geese use their own `gooseRagdollify.metgoragdoll`.
- **On the body:** `animalSkinSetup` (public `SkinnedMeshRenderer skin`; the
  `setSkin` / `setSkinDamageProperty` receiver), `destroyAfter`, and the
  skinning script `SkinAnimal`. `SkinAnimal` takes `transform.root` as the
  animal and is destroyed by itself at the end, so expect it on a child.
- **`SkinAnimal`**, public fields: `Renderer MyBody`, `Material SkinnedMat`,
  `GameObject FleshTrigger`, `Sheen`, `MyPickUp`,
  `Renderer disableAfterPickupRenderer`, `enableAfterPickupRenderer`,
  `int _itemId`, and one bool per kind (`Croc`, `Lizard`, `Rabbit`, `Deer`,
  `turtle`, `boar`, `raccoon`, `creepy`, `stewardess`).

**Skinning in single player**, from the end of the hold (0.5 s, `Take`):

| Time | What |
|---|---|
| 0 | private `startedSkinning` true, a whoosh, `skinAnimalRoutine` starts on the player |
| 1.25 s | public **`SetSkinned()`**: `MyBody.material = SkinnedMat`, `FleshTrigger` on. No mesh change |
| 3.0 s | the two `...AfterPickupRenderer`s are switched (off / on; only for kinds that give an item), the item is added, the `SkinAnimal` object is destroyed. The body stays |

Hook `SetSkinned` for the moment the body changes. It has no other effect, so
a copy can do the same two things itself.

**The player's side**, `PlayerSkinAnimalAction.skinAnimalRoutine(Vector3)`:
moves the player to 1.3 m from the body (3 m for `creepy`), hides the held
items, plays the full-body state `fullBodyActions.skinAnimal` on layer 2, and
shows `planeAxeHeldGo` (public) for its length. From normalized time 0.46 to
the end one of `heldMeatGo` (0), `lizardSkinGo` (1), `rabbitSkinGo` (2),
`deerSkinGo` (3), `turtleMeatGo` (4), `creepySkinGo` (5), `boarSkinGo` (6),
`raccoonSkinGo` (7), `clothingGo` (8) is shown; the number is private
`animalType`. A replay of the player's body needs these two objects as well
as the animation. For `creepy`, at 0.4 the body turns bloody
(`setupCreepySkin.setRagdollBloody`: `_Damage1..4` = 1).
While it runs the body's first gravity Rigidbody is made kinematic.

**Removal:** `destroyAfter` on the body: with `destroyDistance` above 0 it
first tries after `destroyTime` and then every 10 s, and only goes when the
player is further than that; else once at `destroyTime`. Both are data. Taking
the meat is an ordinary pickup, and what it destroys is data.

## 3. Cannibals: `mutant_*_Dummy(Clone)`

- **Prefab:** public `GameObject dummyMutant` on `getAnimatorParams` (and the
  same name on `mutantTypeSetup`; the one instantiated is
  `getAnimatorParams`').
- **It is not a ragdoll at the moment of death.** The live cannibal plays its
  death animation, with its own ragdoll parts switched on
  (`mutantRagdollSetup.setupRagDollParts(true)`). Private coroutine
  `mutantTypeSetup.doSpawnDummy` waits for the death state, then its end (5 s
  at most), then **2.5 s more**, and starts
  `getAnimatorParams.spawnDummy(DummyParams)`.
- **`spawnDummy`:** instantiates the dummy with its renderers **off**, copies
  the animator state and parameters, scale, type and props (by messages such
  as `setRegularMale`, `setFemaleSkinny`, `enablePaleProps`), burnt / poisoned
  look, blood block and material, arrows, and sends `syncRagDollJoints` the
  local rotations of `mutantRagdollSetup.jointsToSync` (public `Transform[]`).
  Not in a trap. After 5 fixed updates, in one frame: place set, renderers
  on, live one despawned. So the swap is meant to be invisible.
- **Pose afterwards:** `CoopMutantDummy` (public `Transform[] ragDollJoints`,
  `List<Quaternion> jointRotations`, `bool doSync`) writes those local
  rotations every `LateUpdate` while `doSync`. `dummyAnimatorControl` lays the
  root on the ground, and after 5 s turns the Animator and `ragDollParts` off.
  It wakes again when the player comes back from beyond 65 m, when it is
  dropped, or when the ground under it goes.
- For a copy: root place and turn, scale, and `ragDollJoints`' local rotations
  are the pose.
- **Others:** creepies and babies do use `metgoragdoll` (with
  `doCreepySkin`: `setupCreepySkin`), from `EnemyHealth.Die`,
  `EnemyHealth.goRagdollSafety` (6 s after a big one's death at the latest)
  or the animation event `enableRagDoll`. An explosive death makes
  `EnemyHealth.RagDollExploded` instead (`dieExplode`), no pose copied.

**Cutting up: `DamageCorpse`**, one per body part.
- Private `Hit(int)` -> public `DoLocalCut(int health)`: below 20 it spawns
  `BloodSplat` (0.5 s) and shows `MyGore` (and `MyGoreSkinny`); at 0 or less
  private `CutDown()`.
- `CutDown()`: `MyPart` and `MyPartSkinny` off, the part's `props` off, and
  the loose piece appears: either `MyCut` is switched on (already in the body)
  or, with `instantiateCutPrefab`, `spawnRegular` / `spawnSkinny` is
  instantiated at `instantiatePivot` or `MyCut`. The piece then gets the
  body's material, colour and `_Damage` values.
- To record: which `DamageCorpse` (index in the body) and when `CutDown` ran.
- `CutUpEnemy` is a different small script (swaps the whole body for
  `RagDollExploded`); not checked whether any object uses it.
- Carrying a body off: `mutantPickUp`, a `Take` hold of 2 s (default).
