# PR 60 in-game checks (forest-tester, 2026-12-17, Dev build of 6636cccc, v0.24.472)

PC with the RAM EXPO profile OFF since 2026-12-16: every timing below is EXPO-off, not like for like with earlier runs.
Save Slot1 backed up as Slot1.deter-backup-pr60 (582010 bytes). Uploads off for the session.
Timestamps of log lines come from a 50 ms poller on LogOutput.log; the bridge's OnSlotSelection line to `Load 1 finished` is the Continue wall time (log lines are written in batches, so +-0.1 s).

## T-0793 (SaveLoadWaitAtFullSpeed, Dev switch, Perf fix index 25)

| run | `0.5 s wait` (activation steps) | Continue wall (OnSlotSelection -> Load finished) | full-speed line |
|---|---|---|---|
| off 1 | 5.02 s | not timed (poller not yet running) | none |
| off 2 | 5.02 s | 12.26 s | none |
| off 3 | 5.02 s | 12.30 s | none |
| on 1 | 529 ms | 8.43 s | 1 per load |
| on 2 | 519 ms | 8.24 s | 1 per load |
| on 3 | 522 ms | 8.28 s | 1 per load |

Death reload (`Stats.Fell`, [Deaths] OnDeath = ReloadSave), death line -> Activation line:
off 8.08 s and 8.43 s (wait 5.02 s); on 6.26 s and 4.0 s (wait 565 / 556 ms; the 6.26 s one looks like log batching or a slower pre-activation, 4.0 s is the second death in a process). The "runs at full speed (timeScale 0.1 -> 1)" line appears exactly once per load with the switch on, so WaitPointFiveSeconds is NOT a per-call new object: the postfix fires.
Saving on Continue: about 4.0 s (12.3 -> 8.3), the PR's 4.3 s estimate; the PR's 7.3 / 11.6 s totals are 1 s lower than here (different anchor).
Left off at the end.

## T-0797 (USE 4 PROCESSOR CORES)

- Default off, note "Can raise the frame rate on processors with many cores." (shot t0797-1)
- On: note "4 of 8 cores.", log `Performance: the game uses 4 of 8 cores (affinity 0x55, was 0xFFFF).`, process affinity 85 (shot t0797-2)
- Off: log `the game uses all its cores again (affinity 0xFFFF)`, affinity 65535 (shot t0797-3)
- On + relaunch: affinity 85 at startup, log line present; cfg `LimitCores = true`
- Frame line standing on the surface at (428, 78, -4), settings window closed, 30 s windows: off 3.64 / 3.69 / 3.67 ms (272-275 fps); on 2.49 / 2.45 / 2.46 ms (402-408 fps; first window after the switch 2.80 ms / 357 fps incl. the open window). About +49% fps.
- Turned OFF at the end (affinity 65535, cfg LimitCores = false; shot t0797-4).

## T-0790 / T-0792 / T-0791 (P12a tool side, site 4 = planecrashPos14 Geese Lake; method)

Run file alone (deploy.ps1 -NoPractice, Dev build, bridge in it), a local categories.txt entry `any-newgame-test` (`start = newgame`, the site has none published), cfg Network CheckAtStartup / RefreshAutomatically false so the list stayed; `newrun any-newgame-test Normal <marker>` after a fresh launch per start (the driver cannot set the static, so no parity-drive.py and no sampler: counts by `type <T>` at control + 30-60 s, active objects, as the sampler's cells; GreebleZone is the zone count (1811 every time), NOT the sampler's slot sum - greeble slots not measured). Round-5 vanilla means for comparison: site 4 TreeHealth 127, mutantAI 14.1, CullingGridRenderer ~406 pooled.

| set-up (site 4) | TreeHealth | mutantAI | CullingGridRenderer | GreebleZone | control line |
|---|---|---|---|---|---|
| as shipped 1 | 113 | 14 | 398 | 1811 | control after 6.6 s, ff 2.9 s real |
| as shipped 2 | 113 | 13 | 398 | 1811 | 6.3 s |
| ForwardAfterScenes 1 | 113 | 12 | 399 | 1811 | control 9.2 s, held at x1 4.1 s (all in) |
| ForwardAfterScenes 2 | 113 | 12 | 399 | 1811 | 9.2 s, held 4.1 s |
| FastForward 1 (a) | 127 | 16 | 433 | 1811 | control after 18.9 s, ff 15.2 s real, 4578 frames |
| FastForward 1 (b) | 127 | 13 | 433 | 1811 | 19.0 s |

- The lever ForwardAfterScenes does NOT close the gap: the scenes were in (held 4.1 s each time) and TreeHealth stays 113. The order of scene load vs the move is not the cause.
- FastForward 1 gives TreeHealth 127 = vanilla's 127 (and CullingGridRenderer 433), 2 of 2. The x10 fast-forward itself is the cause of the missing trees. mutantAI: shipped 14 / 13, held 12 / 12, x1 16 / 13 (vanilla mean 14.1; 2 a side, too few to judge T-0792; held looks lowest).
- Cost: x1 control after ~19 s real time instead of ~6.5 s (EXPO off).

### T-0791 (place at control, exact floats from `get player Transform.position.x`)
| | site 4 x / z | site 6 (planecrashPos3) x / z | prevVelocity |
|---|---|---|---|
| vanilla (round 5) | 891.730 / 349.767 | 441.293-441.295 | site 6: 3.15 |
| as shipped (x10) | 891.7375 / 349.7647 | 441.3259 / 643.1508 | 0.001 / 0.0009 |
| FastForward 1 | 891.729 / 349.7675 | 441.295 / 643.144 | 0.0119 / 3.1379 |
FastForward 1 reproduces vanilla's place (within 1 mm) and prevVelocity (3.14 vs 3.15 at site 6) at both sites: the offset is the x10 steps. Not tried: ForwardStep variants.

### More set-ups (1 start each, site 4 unless noted)
| set-up | TreeHealth | mutantAI | CullingGridRenderer | place x | control |
|---|---|---|---|---|---|
| FastForward 3 | 127 | 14 | 433 | 891.7284 | 9.5 s (ff 5.8 s real) |
| FastForward 6 | 122 | 15 | 420 | 891.7361 | 7.3 s (ff 3.7 s real) |
| site 5 (planecrashPos2) shipped | 65 | 14 | 412 | - | 6.5 s |
| site 5 FastForward 1 | 79 | 12 | 489 | - | 18.9 s |
FastForward 3 already matches vanilla's trees and place at about +3 s to control; 6 is part way. Site 5: x1 gives 79 trees against 65 shipped, same direction as site 4. Site 8 not run.
