# T-2292 part A: burning bushes and trees, from the IL (2026-12-24)

Read with `tools/ILScan`; nothing was run in the game. Single player unless said. What is set on a prefab (which class sits on which plant, the material, `FirePoints`, `MyFuel`, the flame itself) is **not in the IL**: marked *asset*.

## 1. The points and the flame

- `FirePoints` is an array of `FireDamagePoint`: `Position` (a `Vector3`, **local** to the burning object), `Radius` (a number, used only to look for neighbours, **not the flame's size**), `isBurning`, `particleSystem` (its `FireParticle`).
- `BurnPoint` takes the flame: pool `Particles`, the prefab in the field `FireParticleSystem` (*asset*; no name in the code), at `transform.TransformPoint(Position)`, **turn none** (world upright, not the bush's), no parent given (so the pool's own), **no size set**. It does not follow the bush.
- **One after another.** `Ignite` lights one point only, the nearest to where it was lit. Then a pass every `SpreadInterval` + 0 to 1 s (drawn once per `OnEnable`; the default interval is 2): each burning point lights the nearest one that does not burn yet.
  Points lit in a pass can light more in the same pass if they stand later in the array, so it at least doubles.

## 2. FireParticle

- Fields: `MyFuel`, `Parent`, `Burning`. No particle system, no light. **`Update` changes nothing that is seen**: it counts `MyFuel` down by a second a second and calls `EndFire` at 0. All of the look is the prefab's own (*asset*).
- **No fade in the code:** `EndFire` and `StopBurning` both hand the flame back to the pool at once. A point whose flame ran out is not lit again (its `isBurning` stays true).
- Fuel per flame: the plant's `MyFuel`, 15 s if that is 0 **and** it was lit by `Burn`. Lit by a neighbour with `MyFuel` 0, the flame gets 0: a new one then never ends by itself, a used one goes in the next frame. The plant's end clears all of them anyway.

So a flame lasts until its own fuel is out or the plant ends, whichever is first: note each flame's start and end, not one for the plant.

## 3. The material

- `BurnMaterial` replaces the shared material of the `Renderer` on the **same object** as `FireDamage` (no children; not if `Structure`). `AdditionalBurnMaterials` are pairs of renderer and material, each swapped the same way.
- `_BurnAmount` goes by a **property block**, not the material: each frame, used seconds / `FuelSeconds` (default 10), so **0 to 0.99, linear**. The additional renderers get the same block. The block is the plant's touch-bending one if it has that component, else its own.
- At a stop: 0 is written, the block is cleared, the old materials come back.

## 4. The end

It comes at **0.99** of `FuelSeconds`. `FireDamage.FinishedBurning`, in order:

1. If `MyBurnt` is set: the sound `event:/combat/weapons/axe/axe_plane_hits_plant`, a copy of `MyBurnt` at the plant's place and turn (**not its scale**), then the message `Burnt` to the plant itself.
   Then each direct child of the copy with a renderer and no `UnParent` gets `BurnMaterial` and the block, so it stays as dark as the plant was.
2. If `DestroyWhenComplete`: `Object.Destroy` of `DestroyTarget`, or of itself. **Not** handed back to the pool. The flames go through its `OnDisable` / `OnDestroy`.
3. If not: `StopBurning`, and the used seconds back to 0.

- **None of the recorder's four hooks is on this way**: not `BushDamage.DespawnBush` or `CutDownReal`, nor `CutBush2.*`. `FinishedBurning` is the one to hook.
- Sapling and fern: no class of their own for fire, so the same if they carry a `FireDamage` (*asset*). `Burnt` is heard by `TreeHealth` (tells the tree's targets it was cut, destroys the `LOD_Trees`) and `CoopTreeId`; the bush classes have no such method.
- `FireDamageTree` has its own `FinishedBurning`: it only stops. No `MyBurnt`, no destroy.
- `FinishedBurning` is virtual and `FireDamageTree` replaces it without calling the base: a hook needs **both**.

## 5. The spread

- `Spread` looks round each burning point (`OverlapSphere`, its `Radius`) and calls the neighbour's `Ignite` directly, up to 10 generations: points, flames, material and end are **the same**. Two things `Burn` does are left out: the 15 s of fuel, and letting go of the `LodBase`.
  A neighbour with no `FireDamage` gets the message `Burn`.
- **Lit by `Burn`:** the scene object is cut off from the view at once. At its next LOD refresh it finds its view gone, switches off, and destroys itself (bushes, small bushes, plants, saplings, pick-ups do; the base class only switches off). The view burns on alone, so distance no longer takes it.
- **Lit by a neighbour:** the scene object keeps the view. When the view is destroyed at the end, the next refresh does the same as above. **Until then the distance still rules:** the view can go back to the pool half burnt; then the fire stops, materials come back, and the plant stands there unburnt.
- `OnEnable` does not reset the used seconds. Such a half-burnt view starts later, maybe for another plant, with those seconds used: it burns shorter and starts darker. So take the times from the run, never from `FuelSeconds`.
- `FireDamageTree.Burn` does not touch the `LodBase`.

## 6. Smoke and sound

- Smoke: once, past 85 %: `Prefabs.BurntSmokeAndDustPrefab` from the pool `Prefabs._psSpawnPool`, at the plant's place and turn. No time is given: the pool takes it back when the system is no longer alive (*asset*).
  `SmokeShown` is never set back, so a pooled view that is lit again (a tree) makes no smoke the second time.
- Sound: `burningEvent` (*asset*) through `FMODCommon.PlayOneshot` -> `FMOD_StudioSystem.PlayOneShot`, which calls **`EventInstance.start()`: the sound recorder hears it**, and the plant sound of the end too. If FMOD culls it for distance, it is tried again each frame.
- It starts in the first `Update` while burning, at the plant's place, and is stopped with a fade-out at the end. Two parameters are set as it burns: `size` (each frame: the flames' fuel left, as a share of 100) and `flare up` (1, then 0 at once, for each new flame).

## For the plan

- Marks: `Ignite` (after it, if it was not burning before), `BurnPoint` (each flame: place and time), `FinishedBurning` of both classes, `StopBurning` for one cut short, `FireParticle.EndFire` for a flame out before the plant.
- `StopBurning` also runs from each `OnDisable` / `OnDestroy`, burning or not: check `isBurning` first.
- Part B must read what is *asset*: the flame prefab's name and scale, `MyFuel`, `FuelSeconds`, `SpreadInterval`, the number of points, `DestroyWhenComplete`, for each of the four plants.
