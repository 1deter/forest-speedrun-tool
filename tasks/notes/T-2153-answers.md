# T-2153: the IL read, answered (tester-1, 2026-12-24, no game)

Listings: `pc-2026-12-24-tester-1cx/il2` (`body.txt`, `refs.txt`; `lay.txt` = which layers meet, from the game's own `globalgamemanagers`; `lay.py`, `trig.py`,
`sym.py` = how it was worked out, they need the readable listing).

**Short: the way is open. Layer 1 (`TransparentFX`) meets the bushes' layer and almost nothing else; a trigger there with a moving listener bends them.**

## 1. The bush

`touchBendingCollisionGS` and `...Multiple` are the same code; `Multiple` also writes to `addRenderer[]`. There is no `OnTriggerStay`.

- `OnTriggerEnter(other)`: with `BushDamage` or `CutBush2` on the bush and `other`'s tag one of `Target`, `Multisled`, `SLTier1`, `SLTier2`, `SLTier3`, `structure`: the bush is **cut**
  (`CutDownReal` / `CutDown`). Otherwise `other.GetComponent<touchBendingPlayerListener>()` on the **collider's own object**, not null and `enabled`: it bends. No layer or name is asked.
- It holds two visitors. A third pushes the first one out.
- At the entry it copies the listener's `Player_Direction` and `Player_Speed`, once: the bend's axis and strength (`intialTouchForce`) are **those of the frame of entry**. Later only `Player_Speed` is read again.
- `Update`, each frame: `easing = Bounce(timer)`, `duration` 5 (default; the prefab may differ). `_RotMatrix` = a turn round the axis by `intialTouchForce * stiffness * easing` degrees (`stiffness` 10);
  `_TouchBendingForce` = direction * `Player_Speed * easing * disturbance`. Both go into a `MaterialPropertyBlock` (`TouchMaterialBlock`) on the renderer; no transform and no material is changed.
- Time: while somebody is inside, `timer += deltaTime * Player_Speed`. **Standing still stops it, so the bush stays bent as it is.** After the exit `timer += deltaTime` and the target is 0; at `timer >= duration` the
  block is cleared.
- `OnEnable` / `OnDisable` clear it too. A bush that comes back from the pool round somebody asks again with the direction and speed of that moment.
- `FireDamage.SetMaterialBurnAmount` shares the block.

## 2. The listener

`touchBendingPlayerListener` only reads its own transform and writes its own fields, in `LateUpdate`:
`Player_NewSpeed = distance / deltaTime / maxSpeed` (8), `Player_Speed` goes to it smoothly (up: `0.25 * 0.75 * (1 - exp(-20 dt))` a frame, down: half that), `Player_Direction` = the last movement, kept when standing.
`deltaTime` 0: speed 0. Nothing else in the game looks for it: only the two bush scripts, with `GetComponent`. No script adds it; it is wired in prefabs.

## 3. The player's own, and other ways a bush gives way

- Not in code: object, layer and tag are prefab data. **To read live.** The code only asks that the collider and the listener are on one object. Held weapons' `collide (n)` have one too (docs/game-notes.md).
- No shader global carries the player's place, and none is for touch or a near fade. Two carry the camera's: `_CameraAtmosphere` (its place, for the sky) and `_Camera2World`. `BushDamage` and `CutBush2` have no
  trigger method, no `Update` and no fade. What the bush's shader does by itself with the camera's place cannot be read from the IL.

## 4. The layer: 1, `TransparentFX`

From the game's layer matrix it meets only 11 `treeMid`, 12 `treeSmall` (the bushes, docs/game-notes.md), 13 `ReflectBig` and the unnamed 3, 6, 7. Not the player (18), enemies (14, 10), animals (9), water (4),
`Default` (0: most zones), props, pick-ups, terrain, blockers. `Ignore Raycast` (2) does **not** meet 12, so it would not work.

All 152 `OnTriggerEnter` / `Stay` in the three game assemblies walked for a collider with no known tag, name, component or layer. What would act on it on **any** layer:

| Script | What it does |
|---|---|
| `LakeTrigger` | Enter: a splash at the place. Stay: the big splash off |
| `CaveZone` | the collider ignores the terrain's colliders; no effect on ours |
| `ArrowDamage` | sets a 90 s timer to remove itself; `CheckHit` while it flies |
| `flameThrowerDamage`, `ElementDamage`, `WeaponBonus`, `FireSource` (VR) | `Burn`, `Douse`, `Poison`, `FireExposure` sent to ours, which has nobody to hear it; `WeaponBonus` also its own hit effect |
| `effectPlayVolume`, `effectSpawnVolume`, `startPlaying_stopPlaying`, `DestroyOnTriggerEnter` (VR), `ActivateTrigger` | demo scripts; the VR one destroys the visitor |
| `Grabber`, `DistractionDevicePlacer`, `Perimeter` | ask a filter or a layer mask set in the prefab |

Traps, `FireDamage`, enemies' and animals' scripts, doors, cave doors and `DynamicFloor` all ask a tag, a name or a component first. On layer 1 any of the above needs its object on 3, 6, 7 or 11 to 13.

Two things the layer does not cover:
- **PlayMaker's `TriggerEvent` compares the tag, and its default is `Untagged`.** The same layers limit it. Which tag to use instead is open; never one of the six in 1.
- Rays and `OverlapSphere` without a mask see every layer, and queries hit triggers here (`m_QueriesHitTriggers` = 1, read by position in the file). Explosions (`Explode`) then only send ours messages without needing an answer;
  a ray without a mask could stop at it. Keep the sphere small.

## For the build

- **Move it, never place it, into a bush**: strength and direction are taken at the entry. A seek is one huge step (100 m in a frame gives far more than a run's speed). After a seek: listener `enabled = false` for a
  moment does not help a bush it already stands in, as the entry comes once. Better: collider off, place it a little behind on the recorded path, run it forward, or set `Player_Speed` and `Player_Direction` by hand
  (public fields) before the collider goes on.
- **Take it out before destroying it or switching it off.** The bush clears only on `OnTriggerExit`, which Unity 5.6 does not send for a destroyed or disabled collider (Unity's known behaviour, not tested here): the
  bush would stay bent until it is pooled. Move it far off, wait a physics step, then remove it.
- The bush's clock is `Time.deltaTime`, not the replay's: at half pace the bend plays at `Player_Speed`'s pace while inside, and at real pace after the exit. Paused, the speed falls to 0 and the bend holds.
- The watcher's own listener still bends the bushes round them, in the second slot.
