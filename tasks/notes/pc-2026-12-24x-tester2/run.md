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

## Run O watched in game, both files in, slot 5 (slot list says ANONYMOUS, folder 0)
- **T-2328 step 4: PASS but for the gate.** `9 of the run's 9 building(s)` shown, `3 from their logs`, `0 as boxes`. Shelter, wall, floor and dock go up as in the run, none twice. **Not tried: a gate or wall door that swings** (run O has none).
- **T-2101 item 4, WATCH: PASS.** Surface and daylight until the wake-up, then the cave, after the exit the surface. The bar says `BUILT DOCK`, `HIT BY CANNIBAL ×4`, `CAVE ENTERED CAVE 2`, `CAVE LEFT CAVE 2`.
  No line `this run's first death captured the runner`. **Not looked at:** the buildings themselves after the cave exit (the runner is 1700 m away from them there).
- Not a fault: a log wall with a door left of the shelter from the start of the replay is slot 5's own (`Ex_WallChunkBuilt` at 630, -693).
- Small, seen once: at 12.9 s a bush stands upright in the runner's view. Live, the runner's body bends it out of the way. Not checked in v0.24.506.
## T-2328 step 5: HALF DONE, not judged
- Spot run `t507-ghost` with a wall, a floor and stairs finished (`tools/w_sp1.py Stairs`), then the log for the comparison: `3 building(s), 3 as models (3 from their logs, 32 parts), 0 as boxes`.
- **Not done:** looking at the ghost in a second pass, run O as the comparison, and RECORD with no run.
- **`5 placed or finished in the run; reading them took 1.21 ms at the most in a frame`: over the 1 ms of step 2**, once, with the practice file in. Step 2 is for the run file alone (0.12 ms in run O). Not tried again; step 2 says one run per kind to find which.

## Not begun
T-0816 steps 1 and 2 (notes at ac50a131c on claude/project-thread-an8dvu); T-1588.md 40, 41, 43, 42 by axe; T-2310-in-game.md 2 and 4; T-2153.md 3's rest and 8.

## State
- Game and local site closed, `game-2` free, this checkout off copy 2. Copy 2: Dev build of 238d8071e, both files, config and `categories.txt` as at the start; slot 5 equal to `C:\ForestCopies\saves-backup-t73-start`.
- `runner.txt`: only this session's line (127.0.0.1:5086) taken out. The one for 5106 is not mine.
- **Registry window size still 1920x1080, not 2560x1664.** Tester-1's game was running and shares it: set it when both games are closed.
- Left in copy 2: run O and the first try in `runs/newgame-e2e-new-game`, `runs/t507-ghost`, and `segments/e2e.txt` now holds `t507-ghost` in place of `e2e-vault`.
- Mistake: I printed `runner.txt`'s forest.deter.cloud line with its token into this session's log. Not committed or sent. Read only the address column.

## To go on
`game-copy.py use C:\ForestCopies\2 --slot 5`; `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`; lock `game-2`; put the checkout's name in `C:\ForestCopies\t73\tools\g.py`, `ins.py`; there `rel.py` (launch), `sl.py` (slot list, picture in `t70\out\sl.jpg`),
`w_go.py 100.588` (loads slot 5, watches run O), `w_at.py FirstPerson <t>...`, `w_act.py` (the bar), `close.py`. Give each script `</dev/null`.
