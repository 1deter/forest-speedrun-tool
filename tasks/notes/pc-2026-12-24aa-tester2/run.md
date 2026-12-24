# PC test, tester 2 (copy 2), Dev build of d9a90ab28 (reads v0.24.507, to be v0.24.509), 2026-12-24 from 17:32 UTC

Slot 5, the slot list says ANONYMOUS, build id 12345678. Sending off, key and token empty. List: `T-2105.md` of that commit. Another game ran beside it: nothing here is a time.
Scripts: `C:\ForestCopies\t80\tools`, pictures `C:\ForestCopies\t80\shots`.

| Gate | Result |
|---|---|
| 3a, Dev build | First start over a config with the key `true`: `the saved 'on' of 'ParticlesInMainCamera' is dropped`, once; no `particle camera off` line after the load. `OffScreenParticleCamera` is on MainCamNew (its `enabled` not read; it draws), mask -134218019. **Left:** the second start has no line; the key once with the Release files |
| 3b | PASS by eye: blood burst (`SpawnBloodHitPS`, three at one point, frozen after 0.12 s) in the bright day, soft edges, no straight-edged dark patches; the lighter's flame, a leaf shelter's ghost, heavy rain at a low sun are drawn. The burst with a low sun ahead not looked at |
| 2 (d) | PASS: *No freeze when closing the inventory* on, in rain, flame and a ghost up, a burst just made: opened at 0.15 and 1.5 s nothing over the bag; closed, at 0.1 and 1.2 s rain, flame and ghost are back |
| 1 (c), replay | Run beside replay: a camp fire's and a burning cannibal's flames, both building ghosts (in hand, placed), rain, bag, pause menu, run lines there. **Blood: the burst itself is not in the replay.** It was put in by the game's own `SpawnBloodHitPS`, not by a hit; docs/replay-coverage.md names no blood burst as recorded, so not called a fail. **Left:** a real hit's blood; the death that drags the player away with a Quick load during it |
| 7 | OPEN. Log: `20 live animals not drawn during the replay`, `drawn again` after it. Live animals moved in front of the replay's camera were not seen, no outline or hole; but they walked or fell away from where they were put, and in the first try could not be seen after the replay either, so it proves little. To be done again with animals that stay |

Seen, not judged: in the replay of the first run the camera stands inside a bush (`RedBushHigh`, about 3 m off, `GreenBush_337`) for the ghost and the placed shelter; the run's own pictures
there have no bush. It does stand there in the game when the runner stands there now. The runner had been put there by teleport 1 to 4 s before.
