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

## Second part, 16:58 to 17:03 UTC

### T-1588.md 41, which script switches a wall: PARTLY (`y_41.py`, `y_41b.py`)
| Building | Script | Border | Far look |
|---|---|---|---|
| Defensive wall (`WallDefensive`) | `LOD_GroupToggle` on its `WallChunk` | 100 m | one mesh `DW LOD`, stands there all the time, renderer off |
| Log cabin | `LOD_GroupToggle` on `LodGroup` | 100 m | one mesh `Lod2`, the same (105 near meshes) |
| Log holder | `LOD_GroupToggle` | not read | two levels |
| Basic wall | **not read** | | the plot's nearest building was a log holder, and slot 5 has no wall at (646, -693) |

`WallChunkLods` and `LOD_SimpleToggle` were found on none of the first three. Read at 6 and 90 m only, so the change itself was not seen.
Not done: the food holder or mannequin on a raft broken while the raft stays.

### T-1588.md 40: NOT TESTED YET, one thing to look at (`y_40.py`)
The one try (log holder) took nothing off: the holder had no log in it (`Items` 0, the probe's `Use` put none in), so
`forceRemoveItem` threw. It says nothing about step 40.
**Seen in it, cause not known:** with the runner put 125 m from the holder, about 1.4 s later the run draws no holder mesh and the
replay draws the holder's far mesh (`LogHolder_LOD2`), both times and also when jumped to backwards. At about 0.1 s they were alike.
Not checked whether the game leaves the far mesh off there, or the list of drawn things missed it in the run.
The cabin part of the script never ran.

## Handover (stopped at the context cap, 17:04 UTC)
- **Left:** T-1588.md 40; 41's basic wall and raft; 43; 42 by an axe and its `Renderer.enabled` readings; T-2310-in-game.md 2, 4;
  T-2153.md 3's rest, 8.
- **State:** my game closed, `game-2` free, no local site started, `runner.txt` not touched, nothing sent. The config file and
  `segments/e2e.txt` are back as at the start; `categories.txt` unchanged; slot 5 equal to `saves-backup-t73-start` (that backup also
  holds a `Slot1` which folder 0 did not have when this session began). The shared window size was neither read nor set.
- Left in copy 2's `runs`: `e2e-blueprints-164744`, `e2e-blueprints-170132`, `s-82bcc808d1c3`.
- **To go on:** in the old checkout (`great-lumiere-7e4fdf`) `game-copy.py off`, in the new one `game-copy.py use C:\ForestCopies\2 --slot 5`;
  build the bridge there: `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli` (`build-mcp.py` alone is not enough for the
  scripts); put the checkout's name in `C:\ForestCopies\t73\tools\g.py` and `ins.py`; take the lock; `rel.py`, `sl.py` (its picture
  is `C:\ForestCopies\t70\out\sl.jpg`). Then `y_run.sh <out name> <script>`: whole output to `C:\ForestCopies\t74\out`, only the end shown.
- For step 40: fill the holder first (see `ItemHolder.Items`), then `SEL=holder FRESH=1` and `SEL=cabin FRESH=1`, about 70 s each.
- The lab: `y_lab.py load`, then set `EndgameEntrance` and `LoadEndgame` active, `EnsureLoaded` again, `Area.OnEnter null` on the section.
