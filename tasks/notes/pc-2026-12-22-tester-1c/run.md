# PC tester "tester-1", part 19, 2026-12-22

Goes on from `pc-2026-12-22-tester-1b/run.md`. Main install, Slot 1, main at 77fa6be6.

## Which PlayerStats methods ignore Cheats.GodMode (IL only, nothing proved live; for PR 105)
IL: `playerstats-il.txt`. `Cheats.GodMode` is read in three places only: the end of `Update` (health and target back to 100 each frame),
the end of `Hit` (health back to 100 before `CheckDeath`), the start of `CheckDeath` (returns).

| Method | Lowers Health | Death | Called by |
|---|---|---|---|
| **`HitShark(int)`** | yes, no check | **yes: Health < 1 calls `DeathInWater` directly**, past `CheckDeath` | `Fish.OnTriggerEnter` (typeShark, tags Player / PlayerNet / playerHitDetect), `SendMessageUpwards("HitShark", 55)` |
| `DeathInWater(int)` | no | yes: `KillMeFast` in 7 s, `toDeath`, then `GameOver` 6 s later | `HitShark`, `CheckDeath` |
| `Fell()` | yes, -200, no check | yes: `KillPlayer` directly | nothing in Assembly-CSharp by call or string; a scene FSM could, not looked into |
| `Explosion(float, bool)` | yes, no check | no: only through `CheckDeath` | `Explode`, creepy charger, traps, rocks |
| `Bleed()` | yes, -1, then `Hit` | no: only through `CheckDeath` | no starter found |
| `HealthChange(float)` | the shared subtraction, no check | no | all of the above, and food |
| `KillMeFast`, `KillPlayer`, `FallDownDead` | no | yes, no check, but only reached from the methods above (`KillPlayer` also from `PlayerRespawnMP.Update`, multiplayer) | |

All of these go through `Hit`, so god mode covers them: enemies, animals, traps, fire, poison, bad food and water, falls (`HandleLanded`),
and the four `Hit` calls inside `Update` (not told apart here).

- The shark: 55 a bite, so two bites kill from 100 with god mode off. With it on `Update` heals between frames, so only two sharks in one frame would.
- Noclip at d7b3b148 sets no god mode (`src/Game/Noclip.cs` only holds the air), so any of the damage above reaches a flying player.
- `DeathHooks` patches `CheckDeath` and `Fell`, not `HitShark`: a shark death goes past the plugin's death handling too.
- Fits the death at (1400, 20, 700): health 0, "off (a cutscene)", GameOver. No shark was seen, so it stays a likely cause.
