# T-2890, a clean start, T-1598: tester-2, 2027-01-02

Test copy 2, slot 5 (both lists looked at: ANONYMOUS), `alone`. Two starts, 08:47 to 09:11 (both files) and 09:12 to 09:21 (the run file alone).
Dev build of f4b646fe4 with 929fd86aa merged in (78639d46e); it still calls itself v0.24.556. Pieces in `tools/` (`do.sh`; `dor.sh` for the run file), what they printed in `output.txt`.
"Free" = `axis Vertical 1 1` really walked him off the spot (2.9 to 6.4 m).

## T-2890

| Step | Result | Seen |
|---|---|---|
| 1 crane | PASS | RESTART, Quick load, Go once each: at the spot, free, `let go of the crane`. The crane takes E again, E lets go. RESTART to a state without it: free, no crane left, no exception within 2.5 s. `crane.jpg` |
| 2 rock thrower | PASS | the same three, RESTART 0.3 s after E, RESTART with a rock in it (the basket is empty as in the state), RESTART to a state without it: free, `left the rock thrower`, no exception. Used again by E |
| 3 chair | PASS | after Quick load, RESTART and Go: back at it, one E sits, the next gets up |
| 4 chair by hand | PASS | E up, E on the spot nothing, away and back E sits |
| 5 chair beside the spot | PASS | Quick load (the state looks at the chair): E at once sits. RESTART (that state looks west): turned to the chair in place, E sits; twice |
| 6 weapon | PASS | the plane axe (80) in the hand after every RESTART, Quick load and Go of steps 1 and 2; -1 while held |
| 7 oar | PASS | RESTART while rowing, raft not in the state: at the spot, free, axe in the hand |
| 8 E during the load | PASS | the real E key, 22 to 25 presses around the load. Chair: four loads, at the spot, free. Oar, RESTART to a state from before the raft: three times `right before the load: let go of the oar`; he is there, health 100, free. `oar.jpg` |
| 9 state captured there | PASS | at the thrower's seat and at the crane, Quick and Full, from 15 m off: free, axe in the hand. `state-at-thrower-crane.jpg` (left two the thrower) |
| 10 WATCH begun at the crane | PASS | of a run with a start state: after it he stands at the crane, free, axe in the hand; the crane takes E again. `crane-watch.jpg`. Of a run without one (nothing is loaded): he still holds the crane, W lets go |
| 10 ridden down, then RESTART | **NOT PLAYED** | the crane of this place hangs under the ground. With the platform lifted by the bridge (6, 8, 40 m) the game pulls it back at once and lets go, so he was off it before each RESTART |

Left open for that one step: it needs a crane on a cliff.

What the bridge gave, not the game: the platform lifted out of the ground, `_floor` on, `GrabEnter` at the crane and the thrower.

## A clean start

PASS. Both starts: no exception, no error of the plugin's. Unity's own lines: `SteamAPI_Init() failed` (a copy), once `GameObjects can not be made active when they are being destroyed` in the RESTART that deletes the raft (known from earlier sittings).
An ordinary spot from 180 m off: RESTART 194 ms, Quick load 191 ms, nothing not found, free (`n1`).

## T-1598: a run from a new game, the run file alone: PASS

| Run | Death | Seen |
|---|---|---|
| `k11` | shark, most likely | health 30 to 0 between two readings, `Deaths` 0 to 1, no second one until the title. The shark was 21 m off when it was read, a second or two later |
| `k12` | drowning | health sank by 4 a reading: 1 to 2, one line, no second |
| `k15` | **shark, certain** | the shark at 12.8, 11.2, 9.5, 5.3, 3.9 m; health 50 to 0 in that last step; `Deaths` 3 to 4, still 4 at the title 14 s later |

Each time one `Death (Real, GameDeath)`, `attempt N ended - death`, the recorder Idle, the clock stands (11.265, `shark-run.jpg`).
With the spot of sitting 21 (v0.24.555) every step of the task is seen. Before `k14` he drowned in a run left open between two pieces; that death was not read.

## Script

- `k1`, first RESTART: turning `_floor` on for the first time threw him to twice the platform's place, so that RESTART did not count and was played again (`k2`). `w2`: turned on after the platform had been moved, it put him under the ground; he fell, and that WATCH did not count (`w6` does). `DynamicFloor` seems to add how far the floor moved since it last looked; not read in the code. Turn the floor on BEFORE he comes (`w4`, `on2`).
- `press Take` lines after `restart` wait for the load, so they are no E during it (`c2`): the real key is needed (`c3`, `hammer`).
- `tp` does nothing with the run file alone and its error is easily missed (`k9`): `set player Transform.position` does it.
- Air can't be given back by `PlayerStats.AirBreathing.CurrentLungAir` there: he drowns within 30 s.

## Not played

T-2331's second picture; the large raft with two oars (T-1214).

## The PC

Game closed by the script, Steam running, not restarted. Save folder: 0 of 48 files changed (`C:\ForestCopies\saves-kept-s28`, kept). Window size read afterwards: 2560x1664; the scripts' `PROBLEM` line about 1920x1080 is the known one. No game option touched. Both plugin files are in copy 2.
