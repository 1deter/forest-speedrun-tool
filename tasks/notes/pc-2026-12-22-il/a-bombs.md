# A. Thrown bombs and blasts (IL)

## 1. The types

**`Bomb`** : `EntityBehaviour<IRigidbodyState>` (the fuse; draws and plays
nothing itself)
- public fields: `GameObject Explosion`, `GameObject reactTrigger`,
  `int WaitTime`, `bool SkipAttach`, `bool SkipDestroyIfNotOwner`,
  `GameObject DestroyTarget`.
- **`Start()`** (private) starts the fuse: `Invoke("Explode", WaitTime)`.
  Not Awake or OnEnable, so a disabled `Bomb` component has no fuse until it
  is enabled. It is a game-time Invoke.
- `Explode()` (private): `Explosion` is unparented to the scene root **first**,
  then `SetActive(true)`; `reactTrigger` is activated, then unparented;
  then `Destroy` of `DestroyTarget` (0.25 s) or of its own object (0.05 s);
  then the player event `TfEvent.UsedBomb`.
- `setWaitTime(int)` (private, by SendMessage) overrides the wait. It only
  works before `Start`.

**`Explode`** : `EntityBehaviour` (the blast)
- public fields: `float radius` (default 15), `power` (10000), `damage` (400),
  `bool wormDamageSetup`, `disableClientCleanUp`, `useRealisticDamage`.
- **`Start()`** (private): `Invoke("RunExplode", 0.1)` and
  `Invoke("CleanUp", 7)`, which destroys the object.
- `RunExplode()` (private): `Physics.OverlapSphere`, then messages to what it
  finds (`Explosion`, `lookAtExplosion`, `OnExplode`, `OnTripped`),
  `AddExplosionForce`, and `enableExplodeShake(distance)` on the local player.
- So the harm is all in this component's `Start`. A copy must have `Explode`
  removed **before its first activation**.

**Other things that hold a fuse or a blast**

| Type | What it does |
|---|---|
| `StickyBomb` | Not a bomb: a helper `ThrowProjectile` adds at run time. On contact it adds `FollowTarget` and makes the body kinematic. Enemies and animals are followed by the nearest joint, with rotation; other things by an offset. The object is **not** reparented. |
| `TripWireTrigger` | `BombScript` (`Bomb`). `OnTripped()` enables that `Bomb` and unparents it, so a set trap holds a `Bomb` with its component off (inferred from the enabling). |
| `nitrogenExplode` | Barrel: shows `flameGo`, instantiates `ExplodeGo`, sends it `setWaitTime(waitTime)` (default 4) and moves it along each `Update`. |
| `MultiThrowerProjectile` | `InitProjectile`: if the ammo's renderer has `enableGoReceiver`, it calls `doEnableGo()`, which activates the objects listed in `enableGo`. That is how `MTP_BombTimed` gets lit. |
| `wormExplosionTrigger` | Instantiates `ExplosionPrefab` (has an `Explode`) at `explodePoints`, and plays `event:/mutants/creepies/Worm/worm_fall_impact`. |
| `dynamiteBeltSetup` | `enableBeltExplosion()` activates the objects in `enableGo`. No caller by name in this assembly. |
| `mutantFireBombSetup`, `Molotov` | Fire, no `Explode`. |
| `fatCreepyCharger`, `thrownRockDamage`, `trapHit`, `enemyWeaponMelee`, `weaponInfo` | Send `Explosion` for the knock-back. No blast visual. |

There is no head-bomb type. `Explosive`, `ExplosionFireAndDebris` and
`ExplosionPhysicsForce` are Unity's sample scripts; not checked whether any
game object uses them.

## 2. Is `Bomb` on something that is not thrown?

IL shows one case, the trip-wire trap (component off until tripped). IL can't
rule out others (prefab data). Safe test for "a lit bomb": active in the
hierarchy, `Bomb.enabled`, and `IsInvoking("Explode")` true. `IsInvoking` is
the exact answer: true from `Start` until the blast.

The fuse's **remaining** time is not stored anywhere. Record the moment
`Start` ran, plus `WaitTime`.

## 3. What shows and what sounds

- **Visual:** `Bomb.Explosion` is activated, never instantiated or pooled.
  It is unparented without being instantiated, so it is a scene object
  already under the bomb.
- **Sound of the blast:** no code plays it by path. `Explode.Start` only
  enables the `FMOD_StudioEventEmitter` on the same object, and only when
  `wormDamageSetup` is on. So the sound is an emitter component on the
  explosion object, which starts by itself when activated
  (`startEventOnAwake`, on by default). Its `path` is data.
- **Sound of the fuse:** no code either; expect an emitter on the bomb.
- **Camera shake:** `playerHitReactions.enableExplodeShake(dist)`: weight 1
  under 20 m, `20 / dist` up to 100 m, none beyond. It plays `explodeShake`
  on `camAnimation` for 1.2 s. It is a call to the real player, so a copy
  without `Explode` does not shake.
- **Cost of keeping the emitter on a copy:** none for the player's state; it
  only plays sound. It would sound in real time (see `f-sound.md`).

## 4. From an item id to the prefab

Two routes, chosen by the item's type:

- **Thrown by hand** (`_type` has Projectile, 64):
  `PlayerInventory.ThrowProjectile()` (private) instantiates
  `view._worldPrefab`, or `view._altWorldPrefab` when `UseAltWorldPrefab`
  (public property) is true, at `view._held.transform`. `view` is the
  `InventoryItemView` in slot 0.
  With no bomb in the bag:
  `LocalPlayer.Inventory.InventoryItemViewsCache[itemId][0]._worldPrefab`.
  The multi-thrower's holder reads the same cache without checking ownership.
- **Fired** (RangedWeapon, 512): `FireRangedWeapon()` (private) instantiates
  `ammoView.ItemCache._ammoPrefabs.GetPrefabForBonus(bonus, true)`, where
  `ammoView` is the cache's view for the weapon's `_ammoItemId`.
- **Multi-thrower:** `ItemDatabase.ItemById(id)._throwerProjectilePrefab`
  (public `Transform`), else a copy of `_held`.

**The sticky bomb is not another prefab.** `ThrowProjectile` adds
`StickyBomb` to the ordinary one when the view's `ActiveBonus` is 8
(`WeaponStatUpgrade.Types.StickyProjectile`), plus a trigger
`SphereCollider` of radius 0.8 if the root has a collider, then sets
`ActiveBonus` to -1. To record it, look for `StickyBomb` on the thrown object
in the throw's frame; it destroys itself when it sticks, and `FollowTarget`
stays.

The head bomb's item id and prefab are data: list the items by name, then
use the same view cache.

## Where to hook

- Thrown: `ThrowProjectile` ends with
  `_held.SendMessage("OnProjectileThrown", <the new object>)`. A postfix gets
  no object from it, so watch for `Bomb.Start` instead: it covers thrown,
  multi-thrower, barrel and trip-wire bombs alike.
- Blast: `Bomb.Explode` (place = `Explosion.transform`), or `Explode.Start`
  to include the worm's blasts.
