# The gate of v0.24.527, T-2146.md session 1. "tester-1", 2026-12-28 from 03:26 UTC

Dev build of a61a66017 (it calls itself v0.24.526), main install, `alone`, exe start with Steam closed, test settings, slot 5, slot list ANONYMOUS seen before the first load.

| Item | Result |
|---|---|
| 1. T-2641, dead birds | **PASS for what it can show, the mended way NOT reached**: the birds' bodies hold an Animator (see below) |
| 2. Broken rack's weapon, dropped stick | **PASS** |
| 3. T-2642, the held list | **PASS** at 1920x1080 |
| 4. Start, loads, timed spot, WATCH, ESC | **PASS** |
| 5. T-2643, the hints | **PASS** at 2560x1664, 1920x1080, 1024x768 |
| Beside: I-1618 | the block IS drawn over the title here |
| Beside: round 98 | its 11 checks pass; one goose missing in one replay picture |

## 1. Dead birds (`tools/97_gate527.py`, two plays, each its own run on this build)

- **Order right in play 2** (`--only 2`): the wall broke (`Breaks.Count` 1), then a blue bird 4 m from it was killed by `Hit(5)` in the same second (count still 1 after the kill). Log: `Replay things: 1 building(s) broke`.
  **The wall was broken by the game's own `BuildingHealth.Collapse`, not by a bomb.** In play 1 the thrown bomb, moved to the wall, broke nothing (count 0 for 15 s), so its birds died away from any break; that play's "1 broke" is the rack.
- **What the body holds**, read twice (at once and 5 s later), on `lb_blueBird_RAGDOLL` and once on `lb_redBird_RAGDOLL`: a `PickUp` (on `.../BodyTrigger`) **and** an `Animator` on its root.
  So `ThrowWatch.Fell` says no to them, and the break never makes a thing of such a body: this step does not show the mend, and the guess in T-2641.md about the way there does not hold for these two kinds. `crow` and `lb_sparrow`, the kinds of the first report, were not near and were not read.
- **The files:** play 1 `c|` lines 2 (blue, red), play 2 `c|` 1 (blue); no `o|` line ends in `_RAGDOLL` in either.
- **WATCH, play 2:** one body in the replay, `ForestOverlay_Actor_lb_blueBird_RAGDOLL`, pelvis at (652.11, 93.06, -714.80); in the run its trigger part, a child of the pelvis, lay at (651.94, 93.06, -714.89). No `Replay props: '..._RAGDOLL'` line.
  By numbers, not by eye: the grass hides the bird in the pictures. Play 1's replay had no warning either; its bodies were not counted.

## 2. The rack's weapon and the stick

- **Rack: `play-round.py 38 --only 2l`**, 2 pass. The flare gun that falls is in the run's list and the replay's, both times at the same place within 2 mm (640.514, 92.991, -713.983). `1 building(s) broke, 1 loose thing(s) fell`, `copy made, 'FlareGunEmpty'`.
  (My draft's own rack had no weapon on it: the filling did not take. Not used.)
- **Stick:** `o|0|21.065|Stick_Dynamic` in the file, `copy made, 'Stick_Dynamic'`, the same place by eye (`stick-run-replay.jpg`, run left).
  **Dropped by the game's own `FakeDrop`**, not by hand: the Drop key (by the bridge, then a real G) dropped nothing with the stick equipped by a call. Why was not looked into.

## 3. The held list: `play-round.py 50 --alone --only 2k`, 4 pass, `held-list-1080.jpg`

Columns with two to five groups: each band has its space above, none below; the first bands of all columns are level; the foot is whole, nothing cut or over another line.

## 4. Start and loads

- Slot 5 in 10 s. Quick, Full, Quick load: back at (428, 78.48, -4) exactly, `'not found' 0, problems 0`, 174 and 204 ms in place.
- Timed spot, real W and R: 1.182 and 1.181 s. WATCH by its real key, real ESC back to the panel.
- Log of that start: no exception, no error of ours. Warnings: Steam closed (known), the site at 127.0.0.1:1 not there (my settings), HarmonyX `isBatchMode` and `FirstPersonCharacter not found yet` once each at the start. I did not compare these two with v0.24.526's log.

## 5. The hints (`times-hints.jpg`, `delete-hint.jpg`)

| Size | TIMES, Timing on | Timing off | DELETE, one profile |
|---|---|---|---|
| 2560x1664 | two lines beside EDIT, title and Name whole | the same | on DELETE's line, all rows and the foot whole |
| 1920x1080 | one line, both whole | the same | the same |
| 1024x768 | three lines; the box goes over the thin line under the title, no row covered | the same | not looked at |

With a second profile (real click on DUPLICATE): DELETE is white, its hint is the old box over the rows above it, as before, both sizes.

## Beside the gate

- **I-1618, not seen here** (`edit-hud-title-inputs.jpg`, 1920x1080, a fresh start, title never left): on Edit HUD's list and on Inputs the key block is drawn, with its names; the Timer shows too; the Inputs switch is on. On the Timer page the menu lies over the block and hides most of it.
- **Round 98** (`98 --main`): 11 pass, 3 looks. Pairs of the birds and geese looked at; the night pairs (2d, 2h) not. **At `goose-1` the run shows four geese, the replay three** (`r98-goose-missing.jpg`, run above): the fourth, some way to the left, is not there.
  `goose-2` and `goose-3`: the same number in both. The three birds of `bird-1` to `bird-3` can't be made out behind leaves. Seen once, cause not looked for, not known whether older builds do it.

## Exceptions, two, both of the game's own code in the rounds' forced buildings

- `WeaponRackSlot.OnBeginCollapse`, NullReferenceException, once, 03:29:21: as my draft called `Collapse` on its rack with nothing on it. Not in the notes I searched.
- `FoundationArchitect.CreateStructure`, NullReferenceException, once, 03:32:37, round 38 `2l`: the same one as on v0.24.520 (`pc-2026-12-26-tester-1-run520c/run.md`).

None in the start with the loads, the timed spot and the hints.

## For the next session

- The `game launch` tool threw its own NullReferenceException twice, each time when a round started right after another had closed the game; a second start a few seconds later worked.
- Not done: the way T-2641 mends (a body with a PickUp and no Animator); try `crow` and `lb_sparrow`, read their bodies first. A stick dropped by the player's own key.
- No evidence recorded in the task file, nothing confirmed or closed there.

## The PC afterwards

v0.24.526's released files (sums equal to SHA256SUMS.txt) and updater; config, spots and saves byte-equal to the start; `runner.txt` unchanged, the live site's line only; saved window size 2560x1664, not full screen (WMI, after the last game closed);
game closed, Steam runs, locks free, my copy of the config deleted. Uploads, sends and reports were off: nothing went to speedrun.com or the live site.
