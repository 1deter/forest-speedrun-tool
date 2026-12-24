# T-2151: who calls them directly (tester-1, 2026-12-24, no game)

`ilscan refs` and `strings` on Assembly-CSharp, and the readable listing. **In single player nothing outside the known Invokes calls any of them, but for two calls at a start or a load.**

| Method | Direct calls | Multiplayer only | By name |
|---|---|---|---|
| `Cook.CookMe` (private) | `Cook.Start`, at once when `_decayState >= 4` (dried meat); `Cook.<OnDeserialized>` when the time is past | `Cook.OnStatusUpdate` | Invoke in `Cook.Start`, `Cook.<OnDeserialized>`, `CookStew.UpdateCookController` |
| `Cook.OverCooked` (private) | `Cook.<OnDeserialized>` when the time is past | `Cook.OnStatusUpdate` | the same three |
| `enableEffigy.die` (private) | none | | Invoke in `receiveLightFire` and `<OnDeserialized>` |
| `enableEffigy.ShutdownFire` (private) | none | | the same two |
| `enableEffigy.dieReal` (public) | `die` only | `CoopEffigy.OnLitChanged` | none |

- `die` in single player goes straight to `dieReal`; on a host it sets the Bolt state `Lit` to 0 and the callback calls `dieReal`.
- `receiveLightFire` itself comes by `SendMessage`: from `animEventsManager` (the lighter) and `EffigyArchitect`. So an effigy can be lit in two ways, both through it.
- `Cook.OnStatusUpdate` is a Bolt callback on `Status`, also called by `Cook.Start` on a client that does not own the entity.
- The `Die` that `DebugConsole` sends has a capital D and is another method.

## `CookStew` and its `Cook`

- A public field, `Cook _cookController`, wired in the prefab: no script sets it. Only `CookStew` reads it. Not a base class, and nothing found by `GetComponent`, so from a `Cook` there is no
  way back to its `CookStew`: search the `CookStew`s and take their field.
- `UpdateCookController()` (public) is called by `CookStew.SpawnFoodPrefab` for each ingredient, and by `CoopServerCallbacks` on a host. It sets `_cookDuration` 30, cancels both, then
  Invokes `CookMe` in 30 s and `OverCooked` in 60 or 600 s, and sets `EatTrigger`.
- `SetNoWater()` sets `_dryCooking`, the food's `_hydration` 0 and the `Cook`'s status 3; it touches no Invoke.
- `CookStew.OnDisable` only closes its widget.

## `FireDamage`

One type derives from it: **`FireDamageTree`. It has no `Update` of its own** (it overrides `isBurning`, `usedFuelSeconds`, `Burn`, `BurningOff`, `FinishedBurning`), so skipping `FireDamage.Update` holds both.
`FireDamagePoint` and `FireDamageRendererMaterial` are plain objects without one. `FireDamage.Update` is private and not virtual.
