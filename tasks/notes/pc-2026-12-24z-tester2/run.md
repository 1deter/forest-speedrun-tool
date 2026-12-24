# PC test, tester 2 (copy 2, third session), Dev build of 238d8071e (v0.24.507), 2026-12-24 from 16:31 UTC

Both files in, slot 5 (slot list says ANONYMOUS, build id 12345678). Scripts in `tools/` (they need the earlier session's helpers).

## T-0816 step 1, `ParticlesInMainCamera`: DONE, blood looks different
World frozen, the switch on, off, on. In every scene the two "on" pictures match (0 to 0.006 % of the pixels over 10 of 255).

| Scene | On against off, over 10 | Seen |
|---|---|---|
| Waterfall outside, close (123, -1291), sunny | 0.000 % | alike, falling water in view |
| Waterfall with mist outside (751, 387) | 0.000 % | alike |
| Cave 10, two falls (519, -160, -94), (541, -134, -111) | 0.000 % | alike, also brightened; both are dark |
| Under water looking up, pond (-304, 529) | 0.194 % | a hardly visible shift in the blurred sky |
| Under water looking up, sea (-650, 1500) | 0.000 % | alike |
| **Blood burst 2.2 m ahead, day** | 0.879 % | **with the switch on, straight-edged dark patches around the blood**: the haze is missing behind the burst's see-through corners |
| **The same, low sun ahead** | 0.520 % | **the same, plainer** (`pics/blood-on-left-off-right.jpg`) |

Off is the game's own picture and has no such patches. The burst was made with the game's own `SpawnBloodHitPS` (three at one
point, so more blood than one hit gives), not by hitting an animal; frozen about 0.12 s after it began.

## T-0816 step 2, `SunPostProcessKeepMaterial` in the lab: PASS, the same picture
World frozen, on, off, on: cafeteria (two views, lit), inside the red elevator's car, and from the car's roof. On against off
differs in no pixel by more than 10 of 255 (mean 0.6 to 1.3, the film grain, as on against on).
The lab was loaded over the bridge (`EndgameLoader.EnsureLoaded`, then the section's own `Area.OnEnter`), not walked into. The view
from the car's roof shows the open world, not a closed shaft; the shaft during a ride was not compared.

## T-1588.md 42, a log cabin's wall knocked off by its `Collapse`: PASS (`w42.py` of the earlier session)
31 flying pieces right after the break and 23 at 1.6 s later, run against replay: 0 wrong, 0 missing, no white box in the four pairs of
pictures; furthest 0.53 m off in the first (it moves fast there), 0.04 m in the second. Recorder: 0.118 ms a reading, worst 0.390 ms.
Not done: by an axe, and the four pieces' `Renderer.enabled` before the break, at it and 1 s later.

## Paused 16:49 UTC for tester 1's smoke
Game closed, `game-2` free. Left: T-1588.md 40, 41, 43, 42 by an axe; T-2310-in-game.md 2, 4; T-2153.md 3's rest, 8.
