# T-2815, the reads: why a replay has no water or wind far from the runner's start. "tester-1", 2026-12-31, 00:40 to 00:50 UTC

Dev build of 9c432e1a6 (calls itself v0.24.533), main install, exe start (Steam was open, this start had none), ANONYMOUS seen before each load (build id 12345678), slot 1 a copy of slot 5. Uploads, reports and sends off, a dead site address. Beside tester-2's game, over the bridge alone.
Whole output: `output.txt`; every playing event and every emitter within 150 m: `lists.txt`; scripts and the probe: `tools/`. Level: Windows' meter of this game's own session, 1.5 s each, 1 = full. **Nobody listened.**

**The cause: the game chooses and places its water and tree wind by the player's body (`LocalPlayer.Transform`), not by the camera.** In a replay the body stands at the run's start; the camera, the listener and `PlayerCamLocation.PlayerLoc` are where they should be. The sounds play, but round the body, out of the listener's reach.

| Read | Level (max, mean) | What plays |
|---|---|---|
| 1, live by the water | 0.0330, 0.0219 | `surf` 4 sources at 36 to 208 m, `on_ocean` 0 m, `underwater_ocean` 0 m, `large_objects_onwater` 54 m, `wind_trees` 152 m |
| 2, replay there, played on from 5 s before | **0**, all silent | the body is at (650, 95, -693). `surf` 1 source at (677, 42, -293), **1733 m** from the camera; every `wind_trees` over 2000 m away; no `on_ocean`, no `large_objects_onwater` |
| 2, 10 s after a jump there | **0** | the same |
| 3, live at the plane | 0.0174, 0.0125 | `wind_trees` 10 sources at 21 to 48 m, `surf` 269 m |
| 3, replay there, played on and by a jump | **0**, both | `surf` 1371 m, every `wind_trees` over 1700 m |
| 4, ESC, then `tp` to the water | up 0.5 to 1 s after the `tp` (0.0086, then 0.0309) | new: `on_ocean`, `surf_close` (0.6 s), `large_objects_onwater` (0.9 s); `surf` played before too, elsewhere |
| 5, replay of a run that starts by the water | **0.0221, 0.0182** | the live list again: `surf` 4 sources, `on_ocean`, `large_objects_onwater`. The body is at (329, 33, 1405) |
| 7, v0.24.532 | not played | |

Read 5 is the check of the cause: same place, same build, only the body's place differs.
A WATCH moves the body to the run's start: standing by the water before the WATCH does not help (0, body at (650, 95, -693)).

## Read 6, by the code (IL)

- **`LinearEmitter`** (`surf`, `surf_close`): `Update` measures from `LocalPlayer.Transform.position` to its bounds and stops all its sources beyond the event's reach (surf 500 m, surf_close 100 m). It picks the nearest shore pieces from the same place and puts the sources there. Nobody else starts it; the scheduler is not in it.
- **`AreaEmitter`** (`water_on_water`): the same, by `LocalPlayer.Transform`; inside the area its source follows the body.
- **`TreeWindSfxManager.UpdateVirtualisation`** (`wind_trees`): sorts the trees by their distance to `LocalPlayer.Transform` and activates the nearest.
- **`FMOD_StudioEventEmitter`** has two judges. The scheduler's `ThreadedRefresh` compares `PlayerCamLocation.PlayerLoc` with its place and the event's reach, and only switches the component on or off. For one started by nearness (`startEventOnTriggerEnter`, type `EventMaximumDistance`), its own `Update` then starts and stops the event by the static `LocalPlayerTransform`, set in `LocalPlayer.Awake`: the body. Type `Collider` wants a collider tagged Player inside its trigger. One with `startEventOnAwake` starts when it is switched on, by nobody's place.
  Seen: the yacht's `large_objects_onwater`, 54 m from the camera, is **on** in the replay (`enabled` and `shouldBeEnabled` True) but `withinTriggerRadius` False and STOPPED; live True and PLAYING.
- **`PlayerSfx.Update`** starts `on_ocean` when the player's own `Buoyancy` is in ocean water, on his body. `PlayAfterStorm` (`after_storm`): the weather calls it, on his body.
- **`WaterOnTerrainSFX`** (`water_runoff`, on wet ground): by its own object's place; whose object that is was not read.
- `wind_moan_structures`: an ordinary `FMOD_StudioEventEmitter` made with the building.
- Not found: who starts `underwater_ocean`, `variable_wind` and `leaves_falling`.

So `FarViews`' lent `PlayerLoc` reaches only the emitters' on / off switch. What asks the body: `LinearEmitter`, `AreaEmitter`, `TreeWindSfxManager`, `FMOD_StudioEventEmitter.LocalPlayerTransform`, `PlayerSfx`. Nothing was tried as a fix.

## Limits

- Read 1 to 3 once each (read 2 and 3 each two ways, all four 0). Live by the water was read twice, the same.
- At the water the body swims half under; `underwater_ocean` belongs to that.
- Picture: `water-live-water-replay-plane-replay.jpg` (own world by the water, replay there, replay at the plane).
- Log lines in the marked parts: only the dead site address.

## The PC afterwards

v0.24.533's released files, updater and config (122 files) byte-equal to the start; my slot 1 gone. The saves are as at the start but for two `Slot5.e2e-backup` folders that tester-2's running round had made and has since taken away (not touched by me). `TheForest\TheForest` is still the one from 30 December, equal to my start's copy, and no other was nested. My game closed, my locks free, `game-copy.py off` run, Steam process running, `runner.txt` lists the live site alone. No firewall question seen.
The author's window size reads 2560x1664; `window-size.py keep` was refused, as tester-2's game was open, so there is nothing to put back.
**`keep-saves.py nested` was NOT run:** tester-2's game was still open.
