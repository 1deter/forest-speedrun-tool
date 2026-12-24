# PC test, tester 2 (copy 2, second session), Dev build of 238d8071e (v0.24.507), 2026-12-24 from 16:05 UTC

Both files in, slot 5 (slot list says ANONYMOUS, build id 12345678). Scripts in `tools/`.

## T-2328 step 5: PASS
- **The spot again with its own run as the comparison** (slot loaded fresh, nothing put up; `x_gh.py`): the ghost's wall, floor and stairs stand there as see-through logs in the game's blueprint material, no boxes.
- **Run O as the comparison** (`x_ro.py`): `4 building(s), 4 as models (1 copied now, 3 from their logs, 57 parts), 0 as boxes`; seen: shelter, wall, floor. The dock (1000 m away) was not looked at.
  Set as the comparison through the bridge (`Rf1.cs`), before the run started: with the practice file in, a new game of the category is refused and the copy's own spot of that id counts run O as `from another route`.
  A comparison changed while a run goes keeps its boxes until the run ends; that is written in the code as meant.
- **RECORD with no run** (`x_rec.py`): refused while a timed run went, then recorded; wall placed and finished, Done, watched: no wall at 0.5 s, the wall once after it was built. `2 building(s), 2 as models, 0 as boxes`.

## T-2328 step 2, the 1.21 ms: it is the first building after the game starts, once
The dearest frame of each building, ms (`x_cost.py`; the counter set to 0 before each):

| Game | First building read by its logs | Every later one (wall, floor, stairs) |
|---|---|---|
| open for a while, 3 rounds | - | 0.01 to 0.19 |
| fresh start, stairs first | **0.97** (blueprint placed) | 0.01 to 0.27 |
| fresh start, wall first | **1.21** (finished) | 0.04 to 0.10 |

So one frame per game start, not one per run, and no kind of building is dear. Not tried: a fresh start with the run file alone. Run O's 0.12 ms came after another try in the same game, so a first run after a start may show about 1 ms too.
Finishing the floor was not measured here (the probe found nothing left to finish); run O finished one, with 0.12 ms as its most.

## T-2328 step 4, the gate: PASS (`x_gate.py`, `x_gw.py`)
- A spot run (both files in, not an official run): a defensive gate finished at about 5 s, shut at about 8 s, opened at about 12.5 s. Watched: no gate at 2 s, then the gate once; half way round at 8.5 and at 12.9 s, shut and open where the live pictures show it. `1 as models, 0 as boxes`.
- The swing was started over the bridge (the game's own toggle call, then its state set by hand), not with the key. The wall door was not tried.
- Logged at the gate's placing: a `NullReferenceException` in the game's `WallDefensiveGateArchitect.InitAdditionTrigger`. The probe placed the gate with no wall to aim at, the likely cause; not checked by hand.
