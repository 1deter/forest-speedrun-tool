# PC test, tester 2 (copy 2), Dev build of 238d8071e (v0.24.507), 2026-12-24 from 15:41 UTC

## Run O: DONE, one official run, 1:40.588 (a-0294ba3f4a251970), run file alone, clean

No helper DLL and **no cheat flag** (`GodMode` / `NoEnemies` make it NOT VALID: the first try). Attempt green on the local site, page says `Checked`.
Scripts `tools/o_start.py`, `o_build.py`, `o_go.py` (hits and death), `o_walk.py`, `o_end.py`, each under a minute, in this order.
The cannibal: `instantMutantSpawner` put 3 m in front of the runner; on day one it is passive (aggression 1) and runs off. `mutantDayCycle.aggression` and `fsmAggresion` 10, `fear` and `fsmFear` 0
make it attack, in the open (642, -683), not in a bush. Its blows and the death are the game's own; only the last blows' start was helped (health set to 4 a second after the second logged hit).

### T-2328
- 1 PASS with a note: every kind but the wall has one `placed` and one `built` line. **The wall has no `placed` line** (`WallEx` of two pieces, one finished), and no box for the piece left as a blueprint. Laid by the probe; not tried by hand.
- 2 PASS: `7 placed or finished in the run; reading them took 0.12 ms at the most in a frame`.
- 3 **FAIL, the floor's box is too small.** It is 6.6 x 6.2 m at (650, -675); the floor's own recorded logs (`bp`) lie 22 m wide and 18 m deep, centre about (650.8, -666). So the website draws about a tenth of it, at one edge.
  It is measured from 1 mesh, when the logs are not made yet. v0.24.506 measures with the same `LocalBox` (read in code, not run), so practice runs should have it too.
  Leaf shelter, wall piece and dock: right place, size and turn, flat and 3D; the blueprint's pale box goes when the building is finished; the dock says `Dock`.
  - The finished wall piece is called `Wall chunk h (built)`: the game's own word, not one for a runner.
  - The boxes are on the spot's page (`/spot/newgame-e2e-new-game`). **The run's own page (`/attempt/<id>`), the one the category's list opens, draws none**: `attempt.js` never calls `setMarks`.
### T-2329, official half: PASS (2, 4, 5, and 6 for a cannibal)
- The file's hits all end in `regularMale`; site `Hit by an enemy: Cannibal`; attempt timeline `2 hits (Cannibal)`, `3 hits (Cannibal)`.
- 6: health 100, 80 (14.12 s), 60 (14.58 s); marks at 44.287 and 44.784: each mark of a pair took 20, so both are right.
### T-2297, official half: PASS in the file and on the site
- `death` 50.970, `cave-enter` Cave 2 once at 70.540 (the wake-up), no `cave-exit` before it, walked `cave-exit` 81.331. The attempt's log has no cave entry from the capture. `hit` stands after `death` at the same time (the blow that killed).
