# G. Effects on the runner's own screen (IL)

From the readable listing, nothing proved live. All are components on
`LocalPlayer.MainCam` unless said. "Free" = one field read.

| Effect | Type | What drives it | Read |
|---|---|---|---|
| Blood on the screen | `BleedBehavior` | public static `float BloodAmount`; fades by itself at public static `BloodReductionRatio` | free |
| Frost | `Frost`, also `LocalPlayer.Stats.FrostScript` | public `float coverage` (settles at 0.49, jumps to 0.506 on a cold hit) | free |
| Under water | `WaterBlurEffect`, and Ceto's `UnderWaterPostEffect` (`ImageEffectOptimizer` switches both; which one draws was not worked out) | `LocalPlayer.WaterViz.InWater`, `ScreenCoverage` (0 to 1, computed by the effect while it draws) | free |
| Low health, grey | `Grayscale` (`PlayerStats.DyingVision`, private) | its `enabled`, set by `PlayerStats.CheckStats()` from `IsHealthInGreyZone` | free, once found |
| Cave look | `ImageEffectOptimizer` | `LocalPlayer.IsInCaves` picks the colour table | free |

`ImageEffectOptimizer.Update` switches frost and blood on only while their
value is above 0, so a copy must set the value, not `enabled`. The inventory's
camera has its own `BleedBehavior` with the same static value.

**Blood:** a hit adds `clamp01(3 * damage / Health) * 0.9`; other causes add
0.6 (thirst) or 1. There is **no separate hit flash** in the code found: the blood and
the shake are the hit.

**Shakes:** legacy `Animation` clips played on `playerHitReactions.camAnim`
(public GameObject; from `LocalPlayer.HitReactions`):

| Clip | Method (all public) | When |
|---|---|---|
| `camShake1` | `enableHitState()`, `enableParryState()` | the player is hit, a parry |
| `camShake2` | `enableWeaponHitState()` | the player's weapon lands |
| `explodeShake`, 1.2 s, by weight | `enableExplodeShake(float dist)` | a blast (weights in `a-bombs.md`) |
| `explodeShake`, 1.2 s, by weight | `enableFootShake(float dist, float mag)` | big creepies' and worms' steps, within 30 m |

Longer ones (`camShakePlane...`, `camShakeFall`, `camShakeZipline`) are played
by `camFollowHead`. If the recording holds the **camera's own** world turn and
place every frame, all of these are already in it; if it holds the head or the
look angles, hook the four methods.

**No explosion blur was found**, only the shake (and `lookAtExplosion`, which
turns the player to face it).

**Breath and rain:** searched by type name only. No type for visible breath or
for drops on the screen was found; "breath" is sound (`PlayStaminaBreath`,
the rebreather). Rain is particles in the world that follow the player.
