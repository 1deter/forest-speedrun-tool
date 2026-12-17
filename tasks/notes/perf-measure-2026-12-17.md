# Perf measurements 2026-12-17 (forest-tester, v0.24.473 Dev pair from main-473)

**Hardware: EXPO RAM profile OFF since the 2026-12-16 BIOS reset. Compare only within this session, not with pre-12-16 timings.** Ryzen 7 7800X3D, Slot 1 Continue from the title via the bridge, `Diagnostics.MeasureModules` on. Pair (practice file loaded) only: the run-file-alone pass was NOT done (stopped early on the coordinator's request).

## T-0796: the 50-60 ms overlay tick in a load

- Module: **collectibles**. `Slow tick: 'collectibles' took 15.7 ms` (load 1, at ForestMain_v08 loaded), and **61.4 ms** (load 2, after `hitch 328 ms`, before `Activation 6.60 s`). Perf overlay-tick max over the load windows: 54.3, 56.7, 50.3 ms (the 94-114 ms ones include the bridge's own 5-115 ms tick under my polling, so they are not the plugin's).
- The 10 s per-module throttle in `ModuleHost.ReportSlowTick` hides later, bigger ticks of a module that already reported (load 1: 54.3 max, only 15.7 named). To see them all, I cleared `_nextSlowReport` every 0.2 s over the bridge during load 2.
- Call (suspected, not proved with a switch-off A/B): `CollectiblesModule.TickRefresh` -> `NatureGuideReader.Refresh` -> `FindHost` -> `Resources.FindObjectsOfTypeAll(TickOffSystem)` (a full scan of all loaded objects, incl. prefabs). Evidence: the module's `Nature guide: 43 entries ...` log lines land in the same load window right before the tick; in a loaded game, forcing `_host = null`, `_nextSearch = 0` and `Refresh` costs 19-22 ms over the bridge, `FindHost` alone 18 ms; warm `_book` / `_nature` / `_passengers.Refresh` 1-2 ms. In the load the scene holds far more objects, so 50-60 ms is plausible. Other candidate in the same tick: `Ctx.Inventory.BuildCatalog()` (cold first time, not timed).
- NOT done: the proof (set `_nature._nextSearch` to 1e9 before a load and read the Perf tick max), and the run-file-alone pass. Suggested fix to verify: skip the search while the load runs (`Time.timeScale` 0.1 / LoadSave active) or use `FindObjectOfType` / the already known player-bound reference.
- Built (cloud, PR 64): `NatureGuideReader.FindHost` first walks `LocalPlayer.GameObject`'s children (`GetComponentsInChildren(TickOffSystem, true)`; the component is at player/ControllerObjects/SpecialItems/TickOff), the full `FindObjectsOfTypeAll` scan only when that finds none. The tester's A/B (PR 64, round 6 step 6) proves it.
- Round 6 A/B: not met (PR 53.7 / 21.6 / 38.2 ms against main 51.7-67.3), so the nature scan was not the only cost. T-0839 (PR 64): the survival book's to-do list (`SurvivalBookReader.Bind`, the same full scan, once per 5 s while its host is missing, two types) also looks under the player first (`Game/PlayerParts`, shared with the nature guide), and the Dev build logs `Collectibles refresh: N ms - book, nature, passengers, catalogue` for any refresh over 10 ms, so the next A/B names the step.

## T-0794 baseline (before half only), 5 loads Continue from the title, pair, MeasureModules on

Activation (`Load timing: game timer 'Activation'`) 6.60-6.75 s of which the 0.5 s wait at timeScale 0.1 is 5.02-5.03 s; steps: step 0 198-218 ms, Astar on 246-258, lists 472-538 (2 frames), step 3 48-69, 0.6 s wait 655-668 (579-581 in loads 1-2). 'Resume' 2.12-2.15 s. Perf lines over a load: GC x6-7 in the window with the load, GC frames avg 234-271 ms, worst 734-747 ms, 12-14 frames over 50 ms.

GC.CollectionCount(0) polled at 0.5 s then 3 s over 100 s after the click (the click to the end of the load): +13 to +14 collections from the click to ~12 s later (load 1 99->112, 2 115->128, 3 130->144, 4 146->160, 5 162->176), then **0-1** in the remaining ~85 s (load 1 had +1 at 113; 2-5 none). Gen-0 count, so counts the forced ones too.

Heap `Load N finished`: 275 (load 1), 566, 450, 410, 437 MB (garbage included, as logged); `GC.GetTotalMemory(false)` read twice 100 s after the click: 312.5 / 312.6, 402.3 / 402.3, 313.6 / 313.6, 314.9 / 315.0, 321.8 / 321.8 MB (the second read adds ~50 KB, nothing was collected between).
The `GC.CollectionCount` poll frame stamps are not separated per step (only the log's 2 s flush), so "GC count inside the activation phase" is the click-to-12 s count above.

## T-0799: NOT measured (stopped on the coordinator's request before the cave/endgame passes). Driver ready: scratchpad `cave.py` (SpikeMs 50 via `static:ForestOverlay.Game.FrameTimer SpikeMs`, `Spikes` before / after each `tp 1283.92 -70.59 612.88` / `tp 428 78 -4`, log lines `Load timing:` hitch >= 200 ms, UnloadUnusedAssets / GC.Collect by caller). Note `Load timing: hitch` only logs frames >= 200 ms (HitchSeconds), so frames 50-200 ms need `FrameTimer.Spikes`.

# Part 2 (forest-tester, v0.24.473 pair, EXPO OFF since 2026-12-16; compare only within this session)

Stopped at the coordinator's request after T-0799's caves and T-0795; **the endgame load (T-0799) and a counted Camera.main (T-0798) were NOT measured**.

## T-0795: the 'Resume' frame is the `Resources.LoadAsync("PreloadingPrefabs")` call itself
At the title (and in game too), bridge `call static:UnityEngine.Resources LoadAsync PreloadingPrefabs` blocks **1758-1774 ms** every time (6 calls, title cold, title again, in game), also with the asset already resident. `Resources.Load` of the same asset: 53-85 ms; `Instantiate` 1 ms; `LevelSerializer.InitPrefabList` 0 ms (already initialised by `PreloadSerializerPrefabs.Start` at the title). So the 1.77 s Resume hitch (log `hitch 1771 ms`, timer `Resume` 1.91 s) is the synchronous part of LoadAsync, not Instantiate / InitPrefabList. Pre-loading (Load + Instantiate + InitPrefabList at the title) before Continue: hitch still 1771 ms (no gain). The in-game reload does not pay it (its path does not call this).
Untested idea: patch LoadAsync("PreloadingPrefabs") to run once while the title idles and hand the game that finished request (a ResourceRequest is a yield object; the bridge returned no handle for it, so reuse could not be tried from the bridge). Gain up to ~1.8 s on Continue from the title only; moves a 1.8 s freeze to title idle. Needs a probe/patch in code.
`backgroundLoadingPriority`: click to the timeScale 0.1 wait (0.25 s samples, 3 each): BelowNormal 4.35, 4.39, 4.39 s; High 4.34, 5.50, 4.45 s; end of the slow wait 10.84/11.02/10.86 vs 10.81/11.06/11.15 s. **No gain** (<0.05 s best case, one +1.1 s outlier).

## T-0798: callers (ILScan `refs Camera::get_main`, 65 methods; counter not possible without code)
Per-frame by type (Update/LateUpdate/FixedUpdate/OnRenderImage in game scenes): PlatformInputController.Update, AfsGrassDisplacementController.Update, creatureVis.Update, mutantVis.Update (one call per live instance), SSSSS.Update + OnRenderImage, DynamicShadowSettings.Update, CopyCam.Update, VirtualCursor.LateUpdate, clsactorcontroller.LateUpdate, Floor_ReflectionScriptCamera.LateUpdate, Ceto Projection3d/3f.UpdateProjection, GrassManager.DrawGrass, LODSwitcher.NearestCameraPositionForLOD / ScreenPortion (per LOD object), animalController.currentCamera getter (per animal). Demo/OVR/Pathfinding examples/PlayMaker one-shot actions are not per frame. Live instance counts (`find type:creatureVis`) would give calls per frame per type; not done. The Frame line already shows the cost (~0.25 ms) from part 1.

## T-0799: cave entries and exits (tp 1283.92 -70.59 612.88 / tp 428 78 -4, 25 s each, SpikeMs 50, Spikes reset before; frame offsets from the tp frame)
GC counts are CollectionCount(0) deltas over 25 s.
| Step | Frames >= 50 ms (offset: ms) | GC | Cause |
|---|---|---|---|
| Entry 1 | +1:146, +21:77, +36:432, +37:64, +200:121 | 1 | 432 = the hitch with `UnloadUnusedAssets` by SceneUnloadInCave / GreebleZonesManager (826 ms over 35 frames, longest 146); 121 = a forced GC |
| Entry 2 | +1:57, +19:392, +258:391, +292:119, +666:238, +667:245, +668:58 | 1 | 392 hitch; 391 = `UnloadUnusedAssets` by PlayerStats.dragAwayCutScene (386 ms, 1 frame); 238+245 = hitches (unnamed); 119 GC; sweeps SceneUnloadInCave 474 ms / 8 frames |
| Entry 3 | +1:60, +19:394, +141:121, +237:115 | 2 | 394 hitch after the 16 cave scenes load (additive) and Greebles / WorldStorySpots unload; sweeps 499 / 544 ms over 8-10 frames (longest 32); two GCs |
| Exit 1 | +1:90, +2:182, +3:59, +224:121, +258:121, +292:117, +5129:105 | 3 | +1..+3 = the 16 cave scenes unload and Greebles / WorldStorySpots load; 117-121 = forced GCs every 34 frames; 105 later GC |
| Exit 2 | +1:127, +2:65, +61:75, +107:122, +141:116, +174:126, +208:124 | 4 | scene swap, then 4 GCs ~116-126 ms |
| Exit 3 | +1:126, +2:65, +491:118, +524:113, +558:116, +4456:119 | 4 | scene swap, then GCs every 33-34 frames |
Perf lines: worst 432/392/394 ms on entries, 182/127/126 on exits; fps 257-301 in the 30 s windows; heap grows 5-22 MB/s in the window (exits 19-22 MB/s, the garbage the swaps leave).
Reading: entry = one 390-430 ms frame (+19..+37 frames after the jump, the sweeps' longest frame or dragAwayCutScene's sweep) plus 1-2 GCs; exit = 3 frames of 60-180 ms then 3-4 GCs of 113-126 ms spaced 34 frames. GC share of exits: ~450 ms in 4 frames. Hitches 238/245 in entry 2 and the 105-119 ms later GCs not attributed to a named caller (no log line).

- Built (cloud, PR 64, T-0795): Dev switch `TitlePrefabsWhileIdle` (fix 29, off) - `Game/TitlePrefabs` makes `Resources.LoadAsync("PreloadingPrefabs", Object)` once the title has idled 3 s and a prefix on `LoadAsync(string)` (the two-argument one only where it is not an internal call) hands that request to the next call for the path, once; idle = no input for 3 s. Caves (T-0799): no build - the exit GCs come with no `GC.Collect by` line, so they look like the heap's own collections from the swap's garbage, and skipping `UnloadUnusedAssets` would change memory on every machine; the next runs name them first.
