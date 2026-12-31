# Session AP. "tester-2", 2026-12-31, from 20:51 UTC: last game test for version 543 (T-2849, T-2850), and the reading for I-1714

Dev build of c19268ad4 (it calls itself v0.24.542), test copy 2, slot 5 (list looked at: ANONYMOUS), website address a local one, site token empty.
One start of the game, 22 pieces through `scripts/play-hands.py` (`tools/`, `pre.py` goes before each), no crash. All printed: `output.txt`.

## Verdict: steps 1 to 5 of T-2849.md passed, version 543 can go out

| Step | Result | Seen |
|---|---|---|
| 1, padlock (decides) | PASS | Suitcase pushed 0.17 m, watcher 1.2 km off: lock there while shut, gone as it opens, stays away to 19.4 s, there again after a jump back, gone again at the later moment (`padlock-from-afar.jpg`). Beside it (8 m, the run pushed 3 m): there, then gone (`padlock-and-pushed-run-replay-beside-live.jpg`). The things inside: see the fault below |
| 2, pushed 3 m (decides) | PASS | Run with a push of 2.99 m, watched from 1.2 km: the line `stands 3.0 m from where the run opened it, shown there` once; shut, then open, body, lid and inside whole, at the run's place, none at the old one. The seven others lay and turned as before. The same with a push of 1.63 m |
| 3, the watcher's own (decides) | PASS | Watcher 8 m off, replay played 13.5 s, ESC: all 8 suitcases the same to the last digit read (place to 0.01 m, turn to 0.01 degrees, `isKinematic` False, `BoxCollider.enabled` True, shut). In the replay it lay 3 m off, `isKinematic` True, box off. Then pushed 1.06 m, padlock there, opened, and he walked into it: it slid on 3 m (`watcher-beside-before-replay-after.jpg`) |
| 4, hidden and put up again (decides) | PASS | Jump to the flare cases (317 m on) and back: open at the run's place again, no other moved. ESC while at the far place, and another run picked there: that one shows it at its own place, opened. After ESC all 8 as in a fresh load. No warning. The log line came again after the jump back, as it is looked for again |
| 5, beside another zone (decides) | PASS | Watcher at the zone at (955, -607): its 8 suitcases, one with the run's number (`Spotty(Clone)001`), the same in the replay and after ESC; the run's was `Spotty(Clone)003` here and was found (`other-zone-and-other-run.jpg`) |
| 6 | not played | does not decide |
| Clean start, Full load, log | PASS | About ten Full loads, each back at its place. No error or warning of the plugin's own. Unity's: Steam's usual lines of a copy, 7 times "GameObjects can not be made active when they are being destroyed" (known) |

How it was done: the push of steps 2 and 3 is a speed given to the suitcase's body over the bridge (a `tp` past it moved this one only 0.27 m), the opening is the game's own `Open_Perform`, ESC is the plugin's own way out of a replay, not the key.
A run with a push of 4.11 m was made too (over the 4 m limit), it was not watched. The suitcase used has no other of its kind within 28 m; one of the same kind close by (the known limit) was not played.

## A fault beside it, filed: a thing taken out of a suitcase stays in the replay

The red cloth the runner takes is gone in the run and stays in the replay; small things on top (a roll, a small box) are not drawn from the start (`thing-taken-stays-run-run-replay-replay.jpg`). **The same with a suitcase nobody pushed**, so not from T-2850.
The picture marks over the things do go as in the run. T-2847.md had left open whether the inside is the same as in the run. Whether v0.24.542 does it beside the watcher was not looked at.

## The reading for I-1714

No replay in any of it. Zone at (955.47, -607.48), 8 places, `GZMid` 735, state `e2e-tap-q1`, he stands 27 m off.

### B. Five Quick loads, 8 s apart: the marks are right on a gone turn

Before each load and nominally 0.5, 1, 3 and 8 s after its answer (the readings themselves take about a second, so the first is at 1 to 2 s):

| Load | there after it | manager's 8 marks | zone's `Data` | `scheduledSpawnIndex` | `Destroyed` / `Spawned`, each place |
|---|---|---|---|---|---|
| before | 8 of 8 | 252 | the same | 8 | False / True |
| 1st | **0 of 8** | 252 | the same | 8 | False / **False** |
| 2nd | 8 of 8 | 252 | the same | 8 | False / True |
| 3rd | **0 of 8** | 252 | the same | 8 | False / **False** |
| 4th | 8 of 8 | 252 | the same | 8 | False / True |
| 5th | **0 of 8** | 252 | the same | 8 | False / **False** |

Nothing changes between the readings of one load. `_seed` 49674 always, `currentlyVisible` and `nextVisible` True always. No 255 in any reading.
So of the note's three answers it is the second: **marks right, `Destroyed` False, `SpawnIndex` gives up**, at all eight places, and nobody tries again.
Neighbours, read on three gone turns and one with the suitcases there: small bushes 12 of 15, flowers 10 of 10 twice, stumps 4 of 4, a hollow log 4 of 4, the same on both turns. They take no turns; none of them has `MpSync`. No flare crate's zone is near.
Not read: the marks while the scene is away (the bridge holds the queue until the load has answered); whether manager and zone hold the same object (the values were the same).

### C. The controls

1. **The game's own unload, without a load of ours** (a `tp` into Cave 6 and back, 8 s each, not on foot), three times from a turn with the suitcases there: there every time, marks 252, in the cave too. So **the game does not take turns by itself**.
   **From a gone turn it is worse:** in the cave the marks are 255 at all eight, and back outside `Destroyed` is True and they stay gone, three trips long. The next Quick load of the state brought 252 and the suitcases back. By this, a save made after such a trip should lack them for good (not played).
2. **It goes by the count, not by the time:** two loads 1 s apart from a gone turn: gone. One 20 s later: there. One 20 s after that: gone.

Not played: the five loads with the released 542.

### A. What the code does, in words

- `GreebleZone.SpawnIndex` has two ways out before it tries to put anything up: the place is `Destroyed` and the zone has no regrowth; or `ProceduralGreebleType` draws nothing. Then `GreebleUtility.Spawn` gets a ray (a point in the zone by the seed, down for a floor zone). Only if that gives an object are `Spawned` set and `Destroyed` cleared.
- `GreebleUtility.Spawn` gives nothing when the density draw fails, the ray hits nothing on `SurfaceMask` or `KillMask`, **the first thing hit is on a layer of `KillMask`**, the slope is too steep, or the ground's texture is not in the list.
- `ScheduledSpawn` counts `scheduledSpawnIndex` up after each `SpawnIndex`, whether it gave something or not. So a place that failed is not tried again.
- `GreebleZone.OnDisable` leaves the scheduler and calls `Despawn`, which marks a place 255 when its thing is gone or switched off though `Spawned` was True; then `GreeblePlugin.Destroy` gives the thing to the pool. `OnDestroy` only lets go of the lists.
- `GreeblePlugin.Instantiate` takes from the pool. `CustomActiveValueGreebleCrate`: on `OnDisable` writes its zone's mark, shuts the lid, hides the inside, shows the trigger; `OnEnable` starts a routine that reads the mark.
- Not read: `ThreadedRefresh`, `MainThreadRefresh`, `get_Data` / `set_Data`, the end of the suitcase's routine, who writes 255 in the cave.

### A guess that fits all of it, NOT proved

The seed is the same, so each ray comes down exactly where the last turn's suitcase lies. If the old ones still lie there as the new zone puts up its own, the ray hits them first, and if their layer is in the `KillMask`, all eight fail. The old ones go after that, so the next load finds bare ground.
The plugin's own code by this zone kind on a restore, `src/Game/GreebleKeeper.cs` (I-0387), was not read; as the game takes no turns by itself, look there too.
To prove it: `GreebleDefinitions[i].KillMask` / `SurfaceMask` against the layer of a suitcase, and whether the old ones are still switched on as the new zone runs `ScheduledSpawn`.

## The PC afterwards

Game closed by the script, Steam runs and was not restarted, window 2560x1664 (read again after `back`), saves 0 of 48 changed, `game-copy.py off` run here, all locks free. Copy 2 holds both files of this build. The saves' backup: `C:\ForestCopies\keep-tester2-1231-ap`.
The round's line "saved window size was 1920x1080 before this round" came again; `window-size.py` read 2560x1664 before and after. No picture of Settings > GENERAL was taken.
The PC had last been touched at 20:46 UTC, five minutes before the game started; nobody was seen using it.
