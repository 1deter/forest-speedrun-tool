# PC test, tester 2 (copy 2), Dev build of d9a90ab28 (reads v0.24.507, to be v0.24.509), 2026-12-24 from 17:32 UTC

Slot 5, the slot list says ANONYMOUS, build id 12345678. Sending off, key and token empty. List: `T-2105.md` of that commit. Another game ran beside it: nothing here is a time.
Scripts: `C:\ForestCopies\t80\tools`, pictures `C:\ForestCopies\t80\shots`.

| Gate | Result |
|---|---|
| 3a | PASS. Dev and Release files, each over a config with the key `true`: `the saved 'on' of 'ParticlesInMainCamera' is dropped` at the first start, the key gone from the file; the second start (Release) has no line. No `particle camera off` line after a load (Dev), mask -134218019; `OffScreenParticleCamera` is on MainCamNew and draws (its `enabled` not read) |
| 3b | PASS by eye: blood burst (`SpawnBloodHitPS`, three at one point, frozen after 0.12 s) in the bright day, soft edges, no straight-edged dark patches; the lighter's flame, a leaf shelter's ghost, heavy rain at a low sun are drawn. The burst with a low sun ahead not looked at |
| 2 (d) | PASS: *No freeze when closing the inventory* on, in rain, flame and a ghost up, a burst just made: opened at 0.15 and 1.5 s nothing over the bag; closed, at 0.1 and 1.2 s rain, flame and ghost are back |
| 1 (c), replay | Run beside replay: a camp fire's and a burning cannibal's flames, both building ghosts (in hand, placed), rain, bag, pause menu, run lines there. **Blood: the burst itself is not in the replay.** It was put in by the game's own `SpawnBloodHitPS`, not by a hit; the coordinator, from the code: a burst isn't recorded, an older gap, no fault here. **Left:** blood on bodies and on the runner's screen; the death that drags the player away with a Quick load during it |
| 7 | OPEN. Log: `20 live animals not drawn during the replay`, `drawn again` after it. Live animals moved in front of the replay's camera were not seen, no outline or hole; but they walked or fell away from where they were put, and in the first try could not be seen after the replay either, so it proves little. To be done again with animals that stay |

Seen, not judged: in the replay of the first run the camera stands inside a bush (`RedBushHigh`, about 3 m off, `GreenBush_337`) for the ghost and the placed shelter; the run's own pictures
there have no bush. It does stand there in the game when the runner stands there now. The runner had been put there by teleport 1 to 4 s before.

## Gate 5 and 6: run O, one official run, 2:44.434 (a-c5e058c8412ae997), run file alone, clean, attempt green on this commit's own local site
Dev run file alone, fresh start, nothing placed before the run; no second game up. The bridge put up the buildings; the hand-made wall was made by the game's own keys (`press Fire1` at three places, `press Build`).

- **T-2327 3, c and d: PASS.** Before the run once `Replay buildings: ready to read one in 3.9 ms`, no `getting ready to read one failed`. A wall of **6** pieces (84 m) in one go as the first thing put up: 0.18 ms, and that
  stayed the dearest: `20 placed or finished in the run; reading them took 0.18 ms at the most in a frame`. The list asks for ten pieces or more: not done. **Left:** a and b (stairs first, wall first, each a fresh start, with the practice file).
- **T-2327 2: PASS for walls and stairs, open for a floor's blueprint.** Each wall piece has its own `placed` line, probe and by hand, none twice, and a second one `is (x, y, z) by its 5 log(s)`; the two finished ones their `built` lines.
  All three floors finished themselves about 0.2 s after they were put down by the probe. In the log their `placed` says `is (6.6, 0.4, 6.2) by its 1 log(s)`, their `built` the real size (23.0 x 23.9, 17.6 x 17.8, 10.8 x 11.8).
- **T-2327 4, in part.** The run's own page has buildings now: its marks (`/api/attempts/<id>/marks`) give all 20, named `Wall`, `Floor`, `Leaf shelter`, `Stairs`; the floors have the finished size also for `placed`; the unfinished wall pieces have no end, the two finished ones end when built.
  The page draws the map and the route; **the boxes were not looked at close up**, nor 3D, nor the spot's page beside it.
- **Not done:** a floor by hand. The ghost stays red with the pitch level, on open ground and by trees (`_autofillmode` is on); setting the camera's pitch by the bridge did not hold. So no floor stayed a blueprint. The wall filled in by the game, the dock, 5 to 7.

## Handover (context cap, 18:40 UTC)
- **State:** game and local site closed, `game-2` free. Plugin config back as at the start (it holds `ParticlesInMainCamera = true` again, the site address is the dead one); Slot 5 equal to `saves-backup-t80-start`; only my own line (127.0.0.1:5086) taken out of `runner.txt`.
  Left on purpose in copy 2 for the next one: `segments/e2e.txt` and the runs `e2e-blueprints-173738`, `e2e-blueprints-174043` (run F: flames, rain, animals) and run O; the originals are in `C:\ForestCopies\t80\config-start` (4.5 GB, delete at the end).
  **The run file alone is deployed**: deploy both files again for gates 1, 7, 8. Nothing sent anywhere but the local site.
- **Next:** 1. the page: start the site (below), `/attempt/a-c5e058c8412ae997` and `/spot/newgame-e2e-new-game`, zoom to (650, -690), flat and 3D. 2. Fresh starts a and b. 3. Gate 8. 4. Gate 7 again: `f2.py` (records F anew) then `g7b.py`; the animals must stay in front of the camera
  (they fell or walked away within a frame or two; switch their `animalAI` / gravity off, or set the place each frame). 5. The death with a Quick load during it. 6. T-2310-in-game.md 2 and 4, T-2153.md 3's rest and 8.
- **Setup:** this checkout is `cool-morse-685aae`, detached at d9a90ab28 (its commit is only in the bundle; don't push it). In it `game-copy.py off`, in the new one `use C:\ForestCopies\2 --slot 5`; build the bridge (`dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`)
  and the site; put the checkout's name in `C:\ForestCopies\t80\tools\g.py` and `ins.py`; take the lock; `rel.py`, `sl.py`. `zrun.sh <out name> <script>` keeps the output in `t80\out`.
  Site: in `C:\ForestCopies\t80\site\t\tools` `python lsite.py <checkout> 5086`, then `Url` in the test config. Its data has v0.24.507's runs under the made-up runner `r-0000000000000aaa` (for step 6).
  A new official run from there: the site knows this runner already and answers 409, which pauses sending; rename the runner in the copy's database as was done here, start the game once, and the next attempt is seen from its start.
  Order of run O: `o_start.py`, `o2.py`, `o3.py WallEx 655,-640 0:0,8:0,16:0`, `press Build`, `o7.py`, `o_end.py`.
- `probe Build` finds a wall piece at its middle (its trigger), not at its start: half a piece further along.
