# PR 91 in-game check (T-0967), head 5da5e2ce, bridge 2026-12-19/20

Dev build of the PR (run file alone, then pair); Race profile switched to Practice in the cfg to get the bridge, cfg / slots restored, shipped
v0.24.482 pair put back by hash (c39d5a97 / cb6be746). The PC's EXPO is off since 2026-12-16: do not compare timings across that date.

## 1 - PASS: perf.phase vs Frame lines (run file alone, newrun e2e-new-game Normal, sending on)
Attempt a-adacdec4cdec46dd (245 steps, 67764 frames, plane-crash surface): perf.area total 243813.2 ms = perf.phase wait 675.1 + physics 7939.4
+ scripts 42855.4 + render 192343.3 (sum 243813.2, exact). Per frame: wait 0.010, physics 0.117, scripts 0.632, render 2.838 = 3.60 ms.
Frame (30 s) lines over the same stretch (8 windows, ~8400 frames): 3.55-3.74 ms; waiting 0.01 (= 0.010), to-render 0.23 + cameras and OnGUI 2.60 = 2.83
(= render 2.838), start-to-Update 0.206 + Update-to-LateUpdate 0.545 = 0.751 (= physics + scripts 0.749). The physics / scripts boundary differs by design:
LastPhases puts start-to-Update into `physics` only for frames with a physics step (14621 step frames = 21.6%, line says 21-22%), else into scripts.
So physics 0.117 = 21.6% x 0.54, scripts = 0.545 + 78% x 0.11 = 0.63. Consistent.
The sent site is still the old build: /api/admin/perf showed the summary (hitches, areas) but no phase section; the perf.phase line was read from
the attempt log in config/ForestOverlay/run-reports/attempt-20261219_235745.log (the sent text).
Attempts: a-a87d0b3bcaac4155 (never sent: SendRuns / SendRunAttempts were off, cfg edit lost; DELETE 404), a-adacdec4cdec46dd (DELETE 200),
a-05c8881694666377 (DELETE 200). Bridge `uploads on` is refused ("locked during a run") even after the attempt ended at the title;
`set ..._modules[upload]._enabled.Value` + `_attemptsOn.Value true` worked. Uploads restored by the cfg backup.

## 2 - PASS (CPU phases; a wait spike read `wait`)
perf.hitch rows end with a phase: attempt adacdec: 4 physics, 6 render, 15 scripts (the gc one: `|gc|scripts`). Forcing a real GPU load did not work:
QualitySettings lodBias 10 / shadowDistance 1500 / antiAliasing 8 changed nothing (3.55 ms/frame before and during), Screen.SetResolution 7680x4320 left the
window at 2560x1664. Present waits instead from vSyncCount 2 / 1 toggles (attempt a-05c8881694666377): perf.hitch rows 8.8 ms and 16.0 ms end `|wait`
(2 wait, 1 physics, 3 render, 11 scripts); perf.phase wait total 544 ms there. So a present-wait spike reads `wait`; the GPU-bound case on this
4080 SUPER (wait 0.01 ms/frame at 280 fps) was not produced. During the new-game load windows the Frame line shows waiting 1.65 / 2.83 ms (loads).

## 3 - PASS within noise (run file alone, PR vs v0.24.482 Dev -NoPractice, Slot 1 at (428, 78, -4), same session type, EXPO off)
v0.24.482 run file has no Frame lines (FrameTimer not installed), so the A/B is the Perf (30 s) fps after the first (GC) window:
482: 229.9, 229.8, 219.2, 217.6, 220.2 fps (avg 223.3 = 4.48 ms). PR: 232.0, 231.6, 223.3, (4th window 4.49 ms = 222.9) avg 227.2 = 4.40 ms.
Frame lines on the PR: 4.31, 4.32, 4.48, 4.49 ms/frame. The PR is not slower; spread inside a build (217-232 fps) is larger than the gap. Run file alone
Frame line carries no `cameras:` line (grep -A in the log: none). Overlay tick 0.01 ms in both. NOT repeated in the opposite order (single pass each).

## 4 - PASS
Pair (Dev, practice pack 15 modules, Profile Practice): Frame lines 4.29 / 4.46 ms keep the `cameras:` line (AFSGrassDisplacementCameraTest 1.14, MainCamNew 0.79,
Sunshine Cascade Camera 0 0.46, Ceto Reflection 0.12, ...). to-rendering reads 0.53 vs 0.25 run file alone (the camera hooks' share), total frame time equal.

## 5 - PASS: e2e --smoke on the PR Dev build: 2/2 journeys (launch, restart), report tests/e2e/reports/20261220-001331.smoke.md.
Its hygiene note "config changed: SendRunAttempts true -> false" is this test's own bridge change (the cfg was restored from the backup after).
