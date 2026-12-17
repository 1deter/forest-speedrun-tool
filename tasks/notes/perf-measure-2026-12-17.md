# Perf measurements 2026-12-17 (forest-tester, v0.24.473 Dev pair from main-473)

**Hardware: EXPO RAM profile OFF since the 2026-12-16 BIOS reset. Compare only within this session, not with pre-12-16 timings.** Ryzen 7 7800X3D, Slot 1 Continue from the title via the bridge, `Diagnostics.MeasureModules` on. Pair (practice file loaded) only: the run-file-alone pass was NOT done (stopped early on the coordinator's request).

## T-0796: the 50-60 ms overlay tick in a load

- Module: **collectibles**. `Slow tick: 'collectibles' took 15.7 ms` (load 1, at ForestMain_v08 loaded), and **61.4 ms** (load 2, after `hitch 328 ms`, before `Activation 6.60 s`). Perf overlay-tick max over the load windows: 54.3, 56.7, 50.3 ms (the 94-114 ms ones include the bridge's own 5-115 ms tick under my polling, so they are not the plugin's).
- The 10 s per-module throttle in `ModuleHost.ReportSlowTick` hides later, bigger ticks of a module that already reported (load 1: 54.3 max, only 15.7 named). To see them all, I cleared `_nextSlowReport` every 0.2 s over the bridge during load 2.
- Call (suspected, not proved with a switch-off A/B): `CollectiblesModule.TickRefresh` -> `NatureGuideReader.Refresh` -> `FindHost` -> `Resources.FindObjectsOfTypeAll(TickOffSystem)` (a full scan of all loaded objects, incl. prefabs). Evidence: the module's `Nature guide: 43 entries ...` log lines land in the same load window right before the tick; in a loaded game, forcing `_host = null`, `_nextSearch = 0` and `Refresh` costs 19-22 ms over the bridge, `FindHost` alone 18 ms; warm `_book` / `_nature` / `_passengers.Refresh` 1-2 ms. In the load the scene holds far more objects, so 50-60 ms is plausible. Other candidate in the same tick: `Ctx.Inventory.BuildCatalog()` (cold first time, not timed).
- NOT done: the proof (set `_nature._nextSearch` to 1e9 before a load and read the Perf tick max), and the run-file-alone pass. Suggested fix to verify: skip the search while the load runs (`Time.timeScale` 0.1 / LoadSave active) or use `FindObjectOfType` / the already known player-bound reference.
- Built (cloud, PR 64): `NatureGuideReader.FindHost` first walks `LocalPlayer.GameObject`'s children (`GetComponentsInChildren(TickOffSystem, true)`; the component is at player/ControllerObjects/SpecialItems/TickOff), the full `FindObjectsOfTypeAll` scan only when that finds none. The tester's A/B (PR 64, round 6 step 6) proves it.

## T-0794 baseline (before half only), 5 loads Continue from the title, pair, MeasureModules on

Activation (`Load timing: game timer 'Activation'`) 6.60-6.75 s of which the 0.5 s wait at timeScale 0.1 is 5.02-5.03 s; steps: step 0 198-218 ms, Astar on 246-258, lists 472-538 (2 frames), step 3 48-69, 0.6 s wait 655-668 (579-581 in loads 1-2). 'Resume' 2.12-2.15 s. Perf lines over a load: GC x6-7 in the window with the load, GC frames avg 234-271 ms, worst 734-747 ms, 12-14 frames over 50 ms.

GC.CollectionCount(0) polled at 0.5 s then 3 s over 100 s after the click (the click to the end of the load): +13 to +14 collections from the click to ~12 s later (load 1 99->112, 2 115->128, 3 130->144, 4 146->160, 5 162->176), then **0-1** in the remaining ~85 s (load 1 had +1 at 113; 2-5 none). Gen-0 count, so counts the forced ones too.

Heap `Load N finished`: 275 (load 1), 566, 450, 410, 437 MB (garbage included, as logged); `GC.GetTotalMemory(false)` read twice 100 s after the click: 312.5 / 312.6, 402.3 / 402.3, 313.6 / 313.6, 314.9 / 315.0, 321.8 / 321.8 MB (the second read adds ~50 KB, nothing was collected between).
The `GC.CollectionCount` poll frame stamps are not separated per step (only the log's 2 s flush), so "GC count inside the activation phase" is the click-to-12 s count above.

## T-0799: NOT measured (stopped on the coordinator's request before the cave/endgame passes). Driver ready: scratchpad `cave.py` (SpikeMs 50 via `static:ForestOverlay.Game.FrameTimer SpikeMs`, `Spikes` before / after each `tp 1283.92 -70.59 612.88` / `tp 428 78 -4`, log lines `Load timing:` hitch >= 200 ms, UnloadUnusedAssets / GC.Collect by caller). Note `Load timing: hitch` only logs frames >= 200 ms (HitchSeconds), so frames 50-200 ms need `FrameTimer.Spikes`.
