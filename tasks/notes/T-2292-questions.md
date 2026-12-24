# T-2292: burning bushes and trees in a replay (I-0427): what must be known first

Known (game-notes *Fire, and what a Quick load leaves of it*; T-2151-answers.md 6; world-4-fires-traps.md Q2): `FireDamage` on the pooled views of bushes, saplings and trees; `Ignite` sets `isBurning`, takes one
`Pool_Particles/Fire(Clone)` for each fire point and swaps in `BurnMaterial`; a bush goes at the end with `MyBurnt` in its place, a tree only stops. `Burn` takes a bush's scene object away at once.

The plan: the run notes, once a burning thing is lit and once it ends, which one it was, where its flames stand and how large (a mark like a cut bush's, new runs only; nothing is read between the two). The replay puts
stripped copies of the game's flame there, darkens the view, and hides the bush at the end. Not guessed, so asked:

## A. IL, no game (`ilscan`, in words, no listings)

1. `FireDamage`: the type of `FirePoints` and its members (a place: a `Transform`, a `Vector3`, local or world? a size? `isBurning`). Which method takes the flame from the pool, with which prefab name, under which parent, with which
   size and turn; all at once in `Ignite`, or one after another (when does the second begin)?
2. `FireParticle`: its fields (`Parent`, `MyFuel`, the particle systems, a light?), what its `Update` changes that is seen (size, emission, light), and how it ends: does it fade for some seconds after `StopBurning`, or go at once?
3. `BurnMaterial`: on which renderer(s), which of its materials; `_BurnAmount` and `AdditionalBurnMaterials`: from which value to which over the burning, and is it the material or a property block.
4. `FinishedBurning` of a bush: its order (`MyBurnt`, `Burnt`, `DestroyTarget`), and whether `BushDamage.DespawnBush`, `CutDownReal` or `CutBush2.*` is on that way (the recorder hooks these four). For a sapling and a fern the same.
5. The spread: does `Ignite` called by a neighbour's `Spread` do all of 1 to 3 the same, and what of the `LodBase` then: who destroys the scene object, when?
6. The smoke at 85 % (`Prefabs.SpawnBurntDustAndSmokePS`): prefab, place, how long. The sound: an FMOD event through `EventInstance.start()` or something else (the sound recorder hears the first)?

## B. Live, a Dev build, a throwaway save (about 15 minutes; after A)

1. A run in which a molotov lights a green bush, a sapling, a fern and a large tree, 30 s of it, three saplings close together (the spread). `[Runs] RecordActors` as it is.
2. For the bush, each second: the children and place of its `Fire(Clone)`s (world place, `lossyScale`, `localScale`), the renderer's material name, `_BurnAmount`. The same for the tree. One picture each at 2, 5 and 8 s.
3. WATCH that run as it is now: does the burnt bush stand at the end, go, and when? Are its falling burnt pieces there? Is the fire heard?
