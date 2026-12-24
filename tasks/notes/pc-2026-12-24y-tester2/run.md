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

## T-0816 step 1, `ParticlesInMainCamera`: HALF DONE
World frozen (`timeScale` 0), the switch on, off, on. Left out of the count: the stat dial (it pulses in real time) and two text corners. The film grain alone gives a mean of about 1 of 255 and almost no pixel over 10.

| Scene | On against on, over 10 | On against off, over 10 | Seen |
|---|---|---|---|
| Heavy rain, bright day | 0.000 % | 0.053 % | nothing by eye; the rain itself can hardly be seen there |
| Heavy rain, low sun (`TimeOfDay` 80) | 0.001 % | 0.070 % | **the drops are a little fainter with the switch on**, seen at 2x against the sky and dark grass (`pics/loc_rain.jpg`, on left, off right) |
| Lit fire, low sun ahead (`TimeOfDay` 280) | 0.078 % (a fence icon that moves) | 0.432 % | flames alike; **the smoke in front of the bright distance differs faintly** (`pics/fire2.jpg`) |
| Small fall by the pond at (893, -700) | 0.000 % | 0.047 % | far off and small; does not count as the waterfall picture |

**Left of step 1:** a waterfall close up outside, one in a cave (Cave 10 has 15 between (512, 0, -105) and (566, -172, -91)), under water looking up, blood right after a hit. **Step 2** (the lab) not begun.
The camera can't be moved by `set camera` while the world is frozen: the runner has to stand at the place. `x_sc.py cam` shows only that it failed.

## Handover (stopped at the context cap)
- **Not begun:** T-0816 step 2; T-1588.md 40, 41, 43, 42; T-2310-in-game.md 2, 4; T-2153.md 3's rest, 8.
- **State:** game closed, `game-2` free, no local site was started, `runner.txt` not touched. Config put back as at the start of this session; `categories.txt` unchanged; slot 5 equal to `saves-backup-t73-start`. The shared window size in the registry was neither read nor set.
- Left in copy 2: `runs/t507-gate`, one recording of 8 s, unfinished tries in `runs/t507-ghost` and `runs/newgame-e2e-new-game`; `segments/e2e.txt` now holds `t507-gate`.
- **To go on:** `game-copy.py use C:\ForestCopies\2 --slot 5`, lock `game-2`, put the checkout's name in `C:\ForestCopies\t73\tools\g.py` and `ins.py`; there `rel.py`, `sl.py` (slot list), then
  `x_sc.py dusk 80`, `fire2 280 652 -650 285`, `fall <x> <z> <yaw>`; `x_look.py <TimeOfDay> x,g,z,yaw,0 ...` to find a place; `x_loc.py <tag>` for the spots that differ. Pictures land in `C:\ForestCopies\t73\shots\t816`. Give each script `</dev/null`.
