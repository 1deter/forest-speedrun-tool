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

## Round 2 (x3 fix, 1f0913bb; forest-tester, 2026-12-17, EXPO off, v0.24.472 Dev run file alone)

Set-up: Slot1 and Slot3 backed up (Slot*.deter-backup-pr60r2, sizes 582010 / 436209, put back unchanged), cfg and categories.txt backed up and restored (one stray `ShowAttempts` true set back to false), uploads off (SendRuns / SendRunAttempts false), CheckAtStartup / RefreshAutomatically false for the session. Local category `any-newgame-test` (`start = newgame`) appended to categories.txt. `parity-drive.py P12a --side tool --site N --category any-newgame-test` (the sampler installed with `parity-side.py sampler install`), vanilla = round 5's `parity-r5/r5` samples (`--side vanilla` only; that folder also holds round 5's old tool samples). Control line of every start: `New game start: ... fast-forward x3`. Per-start fields extracted from the control+35 heavy (census TreeHealth, CullingGridRenderer, mutantAI, greebles.slots), player place and prevVelocity from control+5.

### T-0790 / T-0791 / T-0792, x3, tool vs round 5 vanilla (means)

| site | n T / V | TreeHealth T / V | CullingGridRenderer T / V | mutantAI T / V | greeble slots T / V | place x, z T / V | prevVelocity T / V |
|---|---|---|---|---|---|---|---|
| 4 | 10 / 10 | 127 (127-127) / 127 (127-127) | 433 / 433 | 13.3 / 14.4 | 636 (635-637) / 559 (643 in 6, 433 in 4) | 891.728, 349.768 / 891.729, 349.767 | 0.0124 / 0.0136 |
| 5 | 3 / 2 | 73 (all 73) / 80 (79-81) | 460 / 490 | 13.0 / 14.0 | 498 (all) / 1220 (1198-1242) | 239.745, 851.192 / 239.744, 851.192 | 0.0166 / 0.0149 |
| 6 | 3 / 2 | 86.3 (83-93) / 85.5 | 408.7 / 427 | 13.3 / 13.0 | 1249 / 1248.5 | 441.306, 643.148 / 441.294, 643.144 | 2.99 / 3.15 |
| 8 | 3 / 2 | 113 (all) / 178 (174-182) | 262 / 416.5 | 13.3 / 12.0 | 412 (all) / 512 (all) | -245.984, 415.016 / -245.974, 414.992 | 1.20 / 2.42 |

(An earlier x10 run of the same PR: site 4 113 trees, site 5 65.) Verdict: site 4 PASS (trees, culling renderers, place within 1 mm, prevVelocity, mutantAI all on vanilla; 10 of 10); site 6 PASS within noise; site 5 PARTLY (73 vs 80, up from 65 shipped, but x1 gave 79 and the greeble slots sit at 498 against 1220); site 8 FAIL (113 trees vs 178, culling 262 vs 416, slots 412 vs 512, prevVelocity 1.2 vs 2.4: the gap is as large as at any site). x3 is enough for site 4 and 6 only. At site 4 the greeble slot sum is 635-637 on the tool side every time; vanilla is bimodal (643 six times, 433 four times). parity-compare (cmp4.txt, P12a site 4 T 10 v V 10): 0 of the TreeHealth / CullingGridRenderer / mutantAI fields in the exact-diff list; `greebles.visible` V 27 / T 26 (n 10), `greebles.kind.Debris_TorchChunk_Large_High` V 36.2 / T 23 (p 0.0015), `LOD_PickUps` 24.8 / 28.7 (p 0.001); header.load_s V 3.43 / T 2.94.
Time to control: the plugin's line, `control after 9.5-10.2 s (fast-forward 5.8-6.5 s real)` at sites 4 and 5 (x10 was about 6.5 s, +3 s); the sampler's since-plane clock read 6.3-6.6 s on the tool side.
A start through the driver: about 70 s each (launch to close). The site 8 drive's first launch timed out once ("timed out after 240 s waiting for the P12a load", the game at the title: F7 did not start the run; the retry gave 3 of 3).

### FastForward 4 and 5 (bridge `set static:ForestOverlay.Game.NewGameStart FastForward n`, `newrun any-newgame-test Normal planecrashPos14`, 1 start each, site 4)
| rate | TreeHealth | CullingGridRenderer | place x | control |
|---|---|---|---|---|
| 4 | 127 | 433 | not read | not captured (log overwritten) |
| 5 | 127 | 433 | 891.7324 | 7.8 s (ff 4.1 s real, 678 frames) |
Shot r2-ff5-site4.png. At site 4 alone the trees would allow x5; site 8 stays untested at any rate here (x1 not run for site 8).

### T-0793 P1 and P4, tool (SaveLoadWaitAtFullSpeed ON, run file alone, `--tool-start menu`, Slot 3, hold 60 s, n 3) against vanilla (`parity-side.py vanilla`, same slot, n 3)
- Log: `Performance: the save load's 0.5 s wait runs at full speed (timeScale 0.1 -> 1)` seen; the switch went back to false (cfg checked) after.
- P1: exact 23,936 / exact diff 77 / equivalent 1,016 / different 0 / undecided 0 / n too small 495 / unseen 42 / tool only 3 (cmpP1.txt). header.load_s V 8.54 / T 3.78 (p 0.09, n 3).
- P4: exact 24,190 / exact diff 273 / equivalent 721 / different 0 / undecided 0 / n too small 415 / unseen 6 / tool only 242. The exact diffs are the families of round 3 / 4 (tree_cut_down 2/2 vs 2/0, camera lists, +1 counts: LOD_SmallBush 43 / 57, PickUp 93 / 94). load_s V 8.73 / T 3.03.
- n 3 a side: a numeric field cannot reach p below 0.1 ("n too small" 495 / 415), so the pass is "no field different, none undecided at n 3"; the exact diffs are a short list to read, not a verdict. No vanilla P1 / P4 samples of rounds 3-4 survive on disk, so vanilla was sampled fresh.

### Smoke
`e2e.py --smoke` with the -NoPractice deploy failed twice at "savestates idle" (the status has no savestates line when the practice file is not loaded: a set-up fault, not the build). With deploy.ps1's full Dev pair: `e2e: PASS - 2/2 journeys passed` (report tests/e2e/reports/20261217-060600.smoke.md).

### Clean-up
cfg back to the original (ShowAttempts fixed), categories.txt back, sampler removed, full Dev pair left deployed (what deploy.ps1 restores to), game closed, slots verified identical to their backups then the backups removed, lock freed. The test starts left local run attempts in the plugin's run-reports; not uploaded (sends off).

## Round 3 (frame rate, 80ef57d7; forest-tester, 2026-12-17, EXPO off, v0.24.472 Dev run file alone)

Set-up as round 2 (Slot1 / Slot3 backed up as `*.deter-backup-pr60r3`, cfg + categories.txt backed up, SendRuns / SendRunAttempts false, CheckAtStartup / RefreshAutomatically false, local `any-newgame-test`). Driver: a scratch copy of `parity-drive.py` (`parity-drive-r3.py`, untracked) that sends bridge lines at the title (env `R3_SET`) and, for the frame cap, right after the load is seen (`R3_LATE`; the title screen resets `Application.targetFrameRate` to 60 every frame, a set at the title is lost: round 3 first try had the cap NOT applied, 293 fps, 175 / 176 trees, discarded as a cap test). Sampler fields as round 2 (trees / CGR / mutantAI / slots at control+35, place and fpc.prevVelocity at control+5). fps = frames from the planecrash event to the control event / real seconds. Site 8 = planecrashPos5. Vanilla (round 5 / round 2): trees 178 (174-182), CGR 416.5, mutantAI 12.0, slots 512, prevVelocity 2.42.

| step / set-up (site 8) | n | TreeHealth | CGR | mutantAI | slots | place x, z | prevVelocity | fps plane->control | control (sampler tsl) |
|---|---|---|---|---|---|---|---|---|---|
| 1 FastForward 1, FFR 0 | 2 | 182, 176 | 415, 416 | 14, 12 | 512, 512 | -245.976, 415.000 / -245.971, 414.989 | 2.29, 2.40 | 297 (296 frames / game s) | 16.2 s, 16.1 s; plugin line 18.9 s (ff 15.2 s real) |
| 2 FastForward 1, cap 83 (set after the load, ~13.5 of 14.5 s capped) | 2 | 176, 176 | 415, 416 | 13, 14 | 512, 512 | -245.984, 415.02 / 415.018 | 1.41, 1.15 | 98 (99 frames / game s) | 16.2 s |
| 3 FFR 250 | 2 | 113, 113 | 262, 262 | 13, 14 | 412, 412 | -245.976, 414.994 / 414.990 | 2.35, 2.46 | 288 (250 frames / game s; 12.8 s real) | 16.2 s |
| 3 FFR 120 | 2 | 113, 113 | 262, 262 | 16, 16 | 412, 412 | -245.984, 415.013 | 1.22, 1.22 | 236 (7.5 s real) | 16.2 s |
| 3 FFR 60 | 2 | 113, 113 | 262, 262 | 13, 13 | 412, 412 | -245.991, 415.038 | 1.18, 1.18 | 197 (4.5 s real) | 16.2 s |
| extra FFR 330 | 2 | 113, 113 | 262, 262 | 13, 14 | 412, 412 | -245.973, 414.99 | 2.38, 2.41 | 302 (330 frames / game s; 16.0 s real, longer than x1's 14.5 s) | 16.2 s |

Reading (site 8): the frame theory is not supported. (a) Step 1: x1 with no capture gives 182 / 176 trees, CGR 415 / 416, slots 512, prevVelocity 2.3-2.4 = vanilla, at ~297 frames per game second. (b) Step 2: the same x1 with the frame rate held at ~83 for 13.5 of the 14.5 s (99 frames per game second) still gives 176 / 176 (not ~113). (c) Every captureFramerate run gives the x3 / x10 world (113 trees, CGR 262, slots 412) at any N from 60 to 330, including N 330 whose opening takes 16 s real (longer than the x1 run's 14.5 s) and 330 frames per game second (more than x1's 296). So neither frames per game second nor real seconds separate the 113-world from the 176-world at site 8: what separates them is x1 with nothing changed against any forward (x3, x10, any capture rate).

Further site 8 starts, 2 each, same fields (FastForward x1.1 and x2 with ForwardFrameRate 0; fps = frames per real second, plane to control):

| set-up (site 8) | TreeHealth | CGR | mutantAI | slots | prevVelocity | fps | real s plane->control |
|---|---|---|---|---|---|---|---|
| FastForward 1.1 | 113, 113 | 262 | 13, 13 | 412 | 2.33, 2.50 | 295 (278 frames / game s) | 13.8 |
| FastForward 2 | 113, 113 | 262 | 13, 12 | 412 | 2.24, 2.05 | 255 (143 frames / game s) | 8.2 |

Verdict on the frame theory: NOT supported at site 8. Plain x1 (no forward, 296 frames per game second) gives vanilla's world (trees 182 / 176, CGR 415 / 416, slots 512); x1 held at ~99 frames per game second by a frame cap (step 2) gives the same (176 / 176); but FastForward 1.1 already gives the 113-world, and every captureFramerate N from 60 to 330 does too, N 330 included (330 frames per game second and 16 s real, both more than x1's). So the missing trees (and CGR 262, slots 412) follow neither frames per game second nor real seconds to control; they follow "the opening is forwarded at all" (any time scale other than exactly 1, or any capture rate). No N matches vanilla's 178 at site 8: there is no lowest N. Steps 4 and 6 have no N to carry, so FFR 250 was run at sites 5 and 4 (2 each) to see what the capture lever does where x3 was close:

| FFR 250 | TreeHealth | CGR | mutantAI | slots | place x, z | prevVelocity | vanilla / x3 (round 2) |
|---|---|---|---|---|---|---|---|
| site 5 (planecrashPos2) | 73, 73 | 434, 434 | 14, 14 | 1198, 1198 | 239.745, 851.193 | 0.014 | vanilla 80 / 490 / 1220 (1198-1242); x3 73 / 460 / 498 |
| site 4 (planecrashPos14) | 127, 127 | 433, 433 | 13, 14 | 649, 649 | 891.727, 349.768 | 0.013 | vanilla 127 / 433 / 559 (643 or 433); x3 127 / 433 / 636 |

At site 5 the capture lever fixes the greeble slots (1198 against x3's 498, vanilla 1198-1242) but not the trees (73 against 80) or CGR (434 against 490); site 4 stays on vanilla (trees, CGR, place). So a capture rate repairs one field at site 5 and nothing at site 8.

Step 5 (vanilla at a 60 fps cap): NOT CHECKED. The game's own VSync option (registry VSync = 0 here) would follow the display, which reports 60 and 359 Hz adapters (the one in use looks like 359 Hz, so VSync on gives ~359 fps, not 60), a 60 Hz mode is a system setting (not allowed), and vanilla has no plugin to set `targetFrameRate`. Note: the title screen resets `Application.targetFrameRate` to 60 every frame (a set there is lost); in game it is -1 here.

Not tested, what the data leave open: what a forward changes besides the rate (a time scale or capture rate other than the game's own, the muted sound / CutsceneAudio, the maximum delta cap that CapFrames sets for x > 1 but FFR does not set, so that one is not the common cause), or forwarding only part of the opening. A start at x1 costs 18.9 s to control against ~6.5 s at x10.

Clean-up: sampler removed, cfg and categories.txt copied back from the backups (byte-identical; the run file alone had rewritten the cfg without the practice keys), slots 1 and 3 verified identical then the backups removed, the scratch driver `parity-drive-r3.py` removed from the check worktree (its diff, the extractor and the fps script are in tasks/notes/pr60-r3-tools/), uploads off throughout (SendRuns / SendRunAttempts false). No screenshots: every start was driven unattended through the sampler / driver and the numbers come from its files. The full Dev pair from pr61-check is deployed afterwards.

## Round 4 (long frames, a6671a98; forest-tester, 2026-12-17, EXPO off, v0.24.472 Dev run file alone)

Set-up as rounds 2-3 (Slot1 / Slot3 backed up as `*.deter-backup-pr60r4`, cfg + categories.txt backed up, SendRuns / SendRunAttempts false, CheckAtStartup / RefreshAutomatically false, local `any-newgame-test`, sampler installed). Driver: `parity-drive-r4.py`, the r3 diff on `parity-drive.py` (env `R3_SET` sends bridge lines at the title; `set static:ForestOverlay.Game.NewGameStart ...`). `ForwardStep` default 0. Fields from the control+35 heavy (trees, CGR, mutantAI, slots), place and prevVelocity from control+5 (prevVelocity at control+5 is noisy: 0.0-2.5 between starts of one set-up). Vanilla site 8: trees 178 (174-182), CGR 416.5, slots 512, prevVelocity 2.42. Vanilla site 5: 80 / 490 / 1198-1242. Site 4: 127 / 433 / 643 or 433.

### Site 8 (planecrashPos5), 2 starts each
| set-up | TreeHealth | CGR | mutantAI | slots | place x, z | prevVelocity | control (plugin line) |
|---|---|---|---|---|---|---|---|
| 1 x3, default step (0) | 176, 176 | 415, 414 | 14, 15 | 512, 512 | -245.982, 415.014 / -245.980, 415.009 | 0.53, 0.53 | 9.8 s (ff 6.2 s real, 1180 frames) |
| 2 x1.1 | 179, 179 | 414, 412 | 14, 13 | 512, 512 | -245.972, 414.989 / -245.976, 414.998 | 2.40, 2.32 | 17.6 s (ff 13.9 s real) |
| 3 x3, ForwardStep 0.1667 (old) | 113, 113 | 262, 262 | 12, 13 | 412, 412 | -245.983, 415.018 / -245.986, 415.022 | 1.07, 1.45 | 10.3 s (ff 6.7 s real) |
| 4 x0.9 | 113, 113 | 262, 262 | 14, 13 | 412, 412 | -245.972, 414.989 (both) | 2.44, 2.41 | 20.5 s (ff 16.9 s real, 4917 frames) |
| x4 | 174, 174 | 411, 411 | 15, 14 | 512, 512 | -245.989, 415.031 / -245.989, 415.032 | 0.94, 1.40 | 8.4 s (ff 4.7 s real, 824 frames) |
| x5 | 172, 172 | 408, 408 | 14, 16 | 512, 512 | -245.981, 415.014 / -245.988, 415.029 | 1.72, 0.96 | 7.9 s (ff 4.3 s real, 645 frames) |
| x10 | 156, 159 | 371, 382 | 14, 13 | 512, 512 | -245.983, 415.012 / -245.982, 415.005 | 0.74, 0.60 | 6.5 s (ff 2.9 s real, 252 frames) |

Steps 1-3 as the suspect predicted: the default step gives vanilla's world at x3 and x1.1 (176-179 trees, CGR 412-415, slots 512), and the old step at the same x3 gives 113 again. Step 4: x0.9 gives 113. The step 4 stop condition ("any change of rate is the trigger") is not met: steps 1 and 2 show forwards that match; at x0.9 no cap is set but every frame moves the game 0.9 of its real length, so it falls under the long-frame reading too (the frame moves less than vanilla's min(real, 0.3333) in game time). (The first x1.1 try failed in the driver: "the test bridge did not take 'set ...'" right after launch; rerun gave the row above.)

### Site 5 and site 4 at x3 (default), 2 starts each
| site | TreeHealth | CGR | mutantAI | slots | place x, z | prevVelocity | control |
|---|---|---|---|---|---|---|---|
| 5 | 79, 79 | 488, 488 | 12, 14 | 498, 498 | 239.744, 851.191 | 0.015, 0.008 | 9.7 s (ff 6.1 s real) |
| 4 | 127, 127 | 433, 433 | 14, 12 | 643, 643 | 891.729, 349.767 | 0.015, 0.015 | 9.6 s (ff 5.9 s real) |
Site 5 trees 79 / CGR 488 are at vanilla's 80 / 490 (round 2: 73 / 460). The greeble slots stay at 498 against vanilla's 1198-1242 (as x1 in round 2), so that one is not a long-frame effect.

### Fastest rate at site 8
x3 176 (vanilla 174-182, CGR 415), x4 174 (edge of the range, CGR 411 against 416), x5 172 (just under, CGR 408), x10 156-159 (CGR 371-382; 113 at x10 before). The default step lifts every rate but trees keep falling with the rate: x3 is the fastest that sits clearly inside vanilla's range at site 8; x4 sits on its edge; x5 and x10 do not match. (Slots 512 at every rate.) x1.1 179, x1 matched in round 3.

### Sampler, site 4 at x3, 10 starts (P12a, `--site 4`), against round 5 vanilla (parity-r5/r5/vanilla, 10 starts)
Every one of 10: TreeHealth 127, CGR 433, greeble slots 643 (vanilla's 643 mode; vanilla has 433 in 4 of 10), mutantAI 12-15 (vanilla 14.1 mean; tool mean 13.4), place x 891.728-891.730, z 349.766-349.768 (vanilla 891.729 / 349.767: within 0.002 m), prevVelocity 0.008-0.016 (vanilla 0.014). Time to control 9.6 s (ff 5.9 s real, 1136-1162 frames), clock at control 16.34-16.54 s, time of day 303.42 (the sampler's control+35 time_of_day V 307.9 / T 308.0). parity-compare (tasks/notes/pr60-r4-tools/cmp4-site4-10v10.txt): TreeHealth, CullingGridRenderer, mutantAI, greebles.slots are in none of the exact-diff or different lists. exact_diff 58 (windGust 0 vs a value, camera flags, FocusLostAudio 2 / 1, NGUI statics), different 426 (clocks and counters: header.load_s V 3.43 / T 2.95, cost@control, atmosphere colours at the 4th digit, `WorkScheduler.CurrentTime` V 77.2 / T 57.2 at control+35, `RenderProxy.globalFrame`, `UIPanel.mUpdateFrame`, `AnimalSpawnController.lastUpdate` V 76 / T 56, `TreeWindSfxManager.sTreeInfoListPool.n` V 11 / T 24; none a world count). The greeble set that differed in round 2 (`Debris_TorchChunk_Large_High`, `LOD_PickUps`) is not in the lists any more.

### After a save load (P12b with a slot load first; scratch driver diff in tasks/notes/pr60-r4-tools/parity-drive-r4b.diff)
First step: Slot 3 loaded by the menu (held 20 s), then the reset to a new game at site 8: tool F7 hold (category `any-newgame-test`), vanilla Esc -> Exit to main menu -> New Game. (The driver stopped after each tool sample on its own "attempt 1 ended - reset" log check, which does not apply with no attempt before; the sample was written, so it was run once per sample.)
| side (site 8, after Slot 3) | n | TreeHealth | CGR | mutantAI | slots | place x, z | prevVelocity | since plane |
|---|---|---|---|---|---|---|---|---|
| tool x3 | 2 | 176, 176 | 415, 415 | 13, 15 | 512, 512 | -245.986, 415.020 / -245.980, 415.009 | 0.27, 1.60 | 6.1 s, 6.1 s (control after 10.7 s, ff 6.0 s real) |
| vanilla | 2 | 185, 180 | 417, 418 | 15, 13 | 512, 612 | -245.972, 414.989 / -245.976, 414.995 | 2.45, 2.34 | 15.4 s |
After a save load vanilla keeps 180-185 trees (fresh-process range 174-182); the tool 176 / 176, so 4-9 trees (2-5 %) fewer, CGR 415 against 417-418. That is not the 113 collapse: the long-frame fix works after a load, with a small remaining gap that n 2 cannot size (vanilla's own spread at one site is 174-182). The cap after the load was not read live (assumed 9 per game-notes).

## T-0831 / T-0832 (6a4b6c64; forest-tester, 2026-12-17, EXPO off, v0.24.472 Dev run file alone) - STOPPED EARLY on the coordinator's request (release smoke needs the game)

Set-up as rounds 2-4 (slots 1 / 3, cfg, categories.txt backed up and restored byte-identical; SendRuns false; sampler installed and removed). Driver `pr60-r5-tools/parity-drive-r5.py` = parity-drive.py + the r4b diff + a log of the bridge reply to the R3_LATE commands (`bridge-*.log`; its first line holds older out.txt text, read the last value of each reply). P12b at site 8, Slot 3 loaded by the menu (held 20 s), then F7 held (category any-newgame-test), one driver call per start.

### T-0832 (site 8 after a Slot 3 load; control+35 heavy)
| set-up | n | TreeHealth | CGR | mutantAI | slots | place x, z | maximumDeltaTime after load / at start |
|---|---|---|---|---|---|---|---|
| tool x3, default step | 5 | 176 x5 | 415, 415, 415, 414, 415 | 13, 12, 15, 15, 15 | 512 x5 | -245.980..-245.986, 415.012..415.021 | 9 / 0.1111 (0.3333 / 3) |
| tool x3, ForwardStep 9 (cap 3) | 3 (stopped) | 177 x3 | 416, 418, 417 | 14, 12, 15 | 612 x3 | -245.986..-245.987, 415.023..415.024 | 9 / 3 (9 / 3) |
| vanilla | 0 (not run) | round 4: 185, 180 (fresh-process 174-182) | 417-418 | | 512, 612 | | |
The cap is read live: 9 after the load (as game-notes say), then 0.1111 at the start with the default step, 3 with ForwardStep 9. The default step is deterministic at 176 (5 of 5); ForwardStep 9 gives 177 (3 of 3), 1 tree different, and slots 612 (vanilla after a load gave 512 and 612). Neither reaches 180-185; the vanilla n 5 side was NOT run, so the size of the gap (4-9 trees, 2-5 %) stays at round 4's n 2. Verdict: not closed; ForwardStep 9 is no better in a way n 3 can show (177 against 176); gap not sized.

### T-0831
NOT CHECKED: not started (sampler P12a site 5 at FastForward 1, the greebles.* parity compare and the IL part). The IL part needs tools/ILScan, not tried.

### T-0832 round 2 (forest-tester, 2026-12-17, v0.24.473 Dev run file alone, same set-up; vanilla via `parity-side.py vanilla`, restored with `tool`)
Site 8 after a Slot 3 load (menu, held 20 s), P12b, sampler fields at control+35 (trees / CGR / mutantAI / slots), place from control+5 (`pr60-r3-tools/ext.py`). Vanilla `aim hit` 5 of 5 (site 8, formula 8, ~3 min a start). Driver and loop as round 1 (`pr60-r5-tools/parity-drive-r5.py`); the tool ForwardStep 9 starts n 4, 5 added to round 1's three (`bridge-t0832b-tool-fs9.log`: maximumDeltaTime 9 after load, 3 at start, ForwardStep 9).
| side (site 8, after Slot 3) | n | TreeHealth | CGR | mutantAI | slots | place x, z |
|---|---|---|---|---|---|---|
| vanilla | 5 | 184, 185, 180, 179, 179 (mean 181.4) | 416, 418, 418, 418, 420 | 13, 13, 13, 15, 12 | 512, 512, 612, 612, 612 | -245.972..-245.976, 414.989..414.999 |
| tool x3, default step (round 1) | 5 | 176 x5 | 415 (414 once) | 12-15 | 512 x5 | -245.980..-245.986, 415.009..415.021 |
| tool x3, ForwardStep 9 (3 from round 1, 2 new) | 5 | 177 x5 | 416-418 | 12-16 | 612 x5 | -245.986..-245.987, 415.023..415.024 |
Gap at n 5 a side: default step -5.4 trees (-3.0 %) against vanilla's mean, the nearest vanilla start (179) is 3 above; ForwardStep 9 -4.4 trees (-2.4 %), nearest vanilla 2 above. Both tool sets are deterministic (176 x5, 177 x5); vanilla spreads 179-185 (round 4: 185, 180). Vanilla's fresh-process range (174-182) holds 176 / 177, its after-load range (179-185, n 7) does not: the gap is real but small, 2-3 %, and ForwardStep 9 shrinks it by one tree and flips slots to 612 (vanilla 612 in 3 of 5). Place: the tool sits 0.010-0.014 m further -x and 0.025-0.035 m further +z than vanilla with either step. CGR 415-418 against 416-420 and mutantAI 12-16 against 12-15: no gap. Verdict: gap sized, not closed (neither step reaches 179+).

### T-0831 (forest-tester, 2026-12-17, v0.24.473 Dev run file alone; P12a at site 5 = planecrashPos2; driver `pr60-r5-tools/parity-drive-r5.py`, tool samples `bridge-t0831-*.log` = FastForward / maximumDeltaTime read after the load)
Step 1, FastForward 1 (n 2), step 2, x3 default (n 2) and vanilla (n 3), all at control+35 (ext.py; `parity-compare.py --vanilla ... --tool ... --path P12a`):
| side | n | trees | CGR | mutantAI | greebles.slots | saved_state 252 / 253 / 254 | visible zones | drawn |
|---|---|---|---|---|---|---|---|---|
| vanilla | 3 | 81, 79, 81 | 491, 489, 491 | 13, 14, 13 | 1242, 1198, 1242 | 24 / 522 / 30294 (1198: 24 / 478 / 30338) | 26-27 | 316-320 |
| tool FastForward 1 | 2 | 79, 79 | 489, 489 | 14, 13 | 1198, 1198 | 24 / 478 / 30338 | 27 | 320-322 |
| tool x3 (default) | 2 | 78, 78 | 487, 486 | 14, 13 | 498, 498 | 24 / 124 / 30692 | 27 | 320-321 |
1. It is the forward: at FastForward 1 slots are 1198 (vanilla's own value, saved_state identical), at x3 498 on both starts (the old 498 reproduces on v0.24.473).
2. Zones (live over the bridge, scratch `greeble-zone-dump.py`: every GreebleZone's `instances.Length`, tool side only - vanilla has no bridge and the sampler records no per-zone data, so the vanilla zone list is NOT CHECKED; FastForward 1 matches vanilla's totals exactly): 1811 zones; at x3 27 zones hold an array (sum 498 = the sampler's slots; these are exactly the currently visible zones, PlaneGreebles / ferns / berry), at FastForward 1 48 zones (sum 1198). The 27 are the same zones with the same lengths in both. The 21 zones that hold NO instances array at x3 and one at FastForward 1 (700 slots; `zones-ff1-not-x3.tsv`: name, x y z, slots, distance): Greeble_ferns x11 (50 slots each), Greeble_BushesSmall x7 (15), Greeble_CliffRocks 31, CliffRocks 32, Greeble_LakePlants (15 each); x 30..277, z 392..591, 265-492 m from the start (239.7, 851.2), out of sight and past the visible set.
3. IL (tools/ILScan on Assembly-CSharp, runs with `dotnet run --project tools/ILScan -c Release -- body ...`): `GreebleZone.instances` is written only in Spawn (newarr, length InstanceCount), SpawnAll and OnDestroy; Despawn does not clear it. Spawn runs from `MainThreadRefresh` when `nextVisible != currentlyVisible`; `nextVisible` is set by `ThreadedRefresh` (a background thread) from `GreeblePlugin.GetCameraPosition()` against the zone's Radius / Size and `ToggleDistance * TheForestQualitySettings.DrawDistanceGreebleRatio`. So the array count = every zone the camera was ever near, kept after Despawn: a pass of the camera over the 21 zones that the background thread did not sample while it crossed them (the fast-forward moves the camera 3x further per real second of that thread) leaves them never spawned.
Verdict: the 498 is the fast-forward's skipping of the camera's pass over 21 far (265-492 m) fern / bush / cliff / lake zones; at the start the 27 visible zones and 320 drawn instances are the same as vanilla (visible 27 / 26-27, drawn 320-322 against 316-320), so no greeble a runner can see differs at control; the zones spawn when the player nears them (not tested: whether they then draw the same). Cost to the runner: none found; the sum is a bookkeeping difference. Not tested: the same at x3 after the player walks to one of the 21.

## Round 6 (x1 until the plane is down, dfd89702; forest-tester, 2026-12-17, EXPO off, v0.24.473 Dev run file alone)

Set-up as rounds 2-5 (Slot1 / Slot3, cfg, categories.txt backed up and restored; SendRuns / SendRunAttempts false; sampler installed then removed; local `any-newgame-test`). Driver `pr60-r5-tools/parity-drive-r5.py` unchanged (copied into the check worktree's scripts/ and removed), fields by `pr60-r3-tools/ext.py` (trees / CGR / mutantAI / slots at control+35, place from control+5). FlightRate read live: 1 (Single) after every load. Control line: "x1 until the plane was down (4.0-4.1 s real)".

| step | site / path | n | trees | CGR | mutantAI | slots | place x, z | time to control |
|---|---|---|---|---|---|---|---|---|
| 1 | 5, P12a fresh, x1 flight | 2 | 79, 79 | 489, 489 | 12, 13 | **498, 498** | 239.745, 851.192 | 11.7 s (ff 8.1 s real); was 9.7 |
| 2 | 8, P12b after a Slot 3 load | 5 | **180, 179, 180, 180, 180** | 420, 419, 420, 420, 421 | 15, 14, 14, 12, 15 | 612 x5 | -245.981..-245.987, 415.007..415.024 | 12.9 s (was 10.7 after a load) |
| 3 | 8, P12a fresh | 2 | 178, 175 | 416, 416 | 13, 14 | 512, 512 | -245.985, 415.02..415.023 | since plane at control 8.11 / 8.20 s (x3: 6.05) |
| 3 | 4, P12a fresh | 2 | 127, 127 | 433, 433 | 15, 12 | 643, 433 | 891.728/891.729, 349.768 | since plane 8.02 / 8.03 s |
| 4 | 5, FlightRate 3 (set at the title) | 1 | 78 | 486 | 13 | 498 | 239.744, 851.193 | 9.7 s (ff 6.0 s real, 1141 frames) |

Comparison: site 5 vanilla 80 trees / 490 CGR / slots 1198-1242 (round 5: 73-81); site 8 vanilla after a Slot 3 load 179-185 (mean 181.4), tool x3 176 x5; site 8 fresh vanilla 178 (174-182), CGR 416, slots 512; site 4 vanilla 127 / 433 / 643 or 433, place within 1 mm (here 891.728-891.729, 349.768).
- **T-0832 (trees after a load): fixed.** 180, 179, 180, 180, 180 (n 5; the 5 runs are 1, 3, 4, 5 with a bridge read, and 2 without) sit inside vanilla's 179-185 (x3 was 176 x5). CGR 419-421 vs vanilla 416-420, slots 612 (vanilla 512 or 612). Cost: control about 2.0-2.2 s later (since the plane 8.1-8.25 s against 6.05; site 5 11.7 s against 9.7 s). Fresh starts at sites 8 and 4 stay on vanilla's numbers (178 / 175 vs 174-182; 127 exactly).
- **T-0831 (site 5 greeble slots): NOT fixed.** At x1 until the plane is down slots are still 498 on both starts (vanilla 1198-1242; FlightRate 3 gives the same 498, so the x1 flight changes nothing for slots). The x1 flight is the trees' cause (after a load) but not the 21 far zones'. Round 4's finding stands: FastForward 1 for the whole opening gives 1198. The thread that checks zones may sample the camera on the plane's way only after the plane is down, so x3 afterwards still skips them; not tested (zone dump not run this round). The PR text's step 1 expectation (1198-1242) fails.
- Step 5 of the PR (report): step 2 passed (trees 179-185); step 1 failed. The 2.0 s control cost is real.

### T-0796 A/B (PR 64 step 6; 49ef3d92 vs main-473 7f0d13a4, full Dev pair, MeasureModules on, Continue Slot 1 from the title, fresh launch each; `_nextSlowReport` cleared every 0.2 s (main load 1) / 1 s (load 2) / 2 s (the rest))
| build | load | `Slow tick: 'collectibles'` (ms, in order) | Perf (30 s) overlay-tick max (ms) |
|---|---|---|---|
| main | 1 | 5.8, 51.7, 20.4, 19.2 | 54.28 |
| main | 2 | 5.5, 19.8, 55.9, 20.6 | 55.96 |
| main | 3 | 5.7, 67.3, 19.2 | 67.39 |
| PR 49ef3d92 | 1 | 5.6, 53.7, 19.8 | 53.75 |
| PR | 2 | 5.6, 20.6, 21.6 | 42.50 (no module named above 21.6) |
| PR | 3 | 5.6, 16.1, 38.2, 20.3 | 40.61 |
The PR build does not bring the load-window tick under 10 ms: the largest collectibles tick is 53.7 / 21.6 / 38.2 ms against main's 51.7-67.3 (the 20 ms ticks after the guide's "Nature guide: 43 entries" line are the same on both). Some starts look 15-25 ms lower but load 1 is the same as main, and the spread of main alone is 52-67. So FindHost's full scan is not (the only) cause: next candidate `Ctx.Inventory.BuildCatalog()`, as the PR text says. Verdict T-0796: not met (collectibles under 10 ms NOT reached). Collectibles tab N/44 after a Continue / death reload: NOT CHECKED (turn budget). MeasureModules put back to false.

## Round 7 (eeb7223c; forest-tester, 2026-12-17, EXPO off, v0.24.473 Dev)

Set-up: Slot1 / Slot3 copied to `*.deter-backup-pr60r7`, BepInEx config folder copied to the scratchpad, SendRuns / SendRunAttempts false, CheckAtStartup / RefreshAutomatically false, MeasureModules true. Full Dev pair from pr60-check (eeb7223c). The cfg (rewritten by the earlier run-file-alone rounds) had no feature choice, so the first start showed the "Overlay features" box and the collectibles tab was off; I picked EVERYTHING (shot `pr60-r7-100pct-after-continue.png`, nature guide 35/43 and to-do 18/21 behind the box) and restarted, so the loads below have 100% on. Driver: scratch `r7load.py` (Continue Slot 1 from the title by `TitleScreen.OnSlotSelection 1`, `_nextSlowReport.Clear` every ~0.4 s for 40 s).

### T-0839 A/B, PR side only (main's numbers = round 6, same machine, EXPO off: 51.7-67.3 ms)
| PR eeb7223c load | `Slow tick: 'collectibles'` (ms, in order) | Perf (30 s) overlay-tick max | `Collectibles refresh:` lines |
|---|---|---|---|
| 1 | 5.6, 16.6, 19.8 | 19.90 | none |
| 2 | 6.6, 24.0, 20.5 | 24.23 | none |
| 3 | 5.7, 23.5, 19.3 | 25.93 | none |
- Load-window max 19.9-25.9 ms against main's 54-67 and the previous PR build's 40-54: a clear drop, but not under 10 ms. The refresh line logs any refresh over 10 ms and never fired, so book + nature + passengers + catalogue (the timed part of the tick) were each under 10 ms in total; the 16-24 ms ticks (the first at scene loaded, the second after "Load 1 finished") are NOT in those four steps. Load 3: the "Nature guide: 43 entries" line is logged just before the 23.5 ms tick, so the guide's parse happens in that tick, but the refresh line did not log; I cannot name the step without code reading (UpdateSeen / DetectPickups / RebuildRows are 1-3 ms warm over the bridge: UpdateSeen 3 ms, DetectPickups 1 ms, Tick 1 ms). Verdict T-0839: the full scans are gone (big drop), under-10 ms NOT met; the remaining ~20 ms cold tick is outside the timed steps (or the log's `t4 - t0` gate misses it).
- Main's side not re-run (round 6 numbers used; 3 more main loads would have cost the budget).
- Collectibles tab, nature guide and to-do after a Continue: 35 / 43 and 18 / 21 (`pr60-r7-100pct-after-continue2.png`). After a Full load of savestate pr1test (scene reload, `Nature guide: 43 entries` re-parsed, collectibles tick 12.4 ms): the same 35 / 43, 18 / 21 (`pr60-r7-100pct-after-fullload.png`). Death reload: NOT CHECKED as such: with Deaths OnDeath = ReloadSave `LocalPlayer.Stats.KillPlayer` ran the game's own cave death (player moved, no reload log), so the Full load stands in for a world reload.

### Round 7, PR head moved to 40a5be9b (pr60-check checked out there for steps 4-5; forest-tester)
- **Step 1 / 2 (T-0838 FlightExtra starts, zone dump): NOT CHECKED** (turn budget; the T-0839 A/B and the new steps 4-5 came first). Driver and set-up not started.
- **Step 4, ILScan (T-0795):** `body LoadAsync::MoveNext` has no match; the loader is `LoadAsync/<LoadLevelWithProgress>c__Iterator0::MoveNext` (refs `Resources::LoadAsync` lists it). It calls `Resources::LoadAsync(String)` (the one-string overload, IL_01e6), stores the ResourceRequest, yields it, reads `isDone`, then `get_asset` and `Object.Instantiate(asset)`, then `LevelSerializer.InitPrefabList`.
- **Step 4, game (Dev pair, 40a5be9b, TitlePrefabsWhileIdle true in the cfg):** FAILS at Apply: log `Performance patch 'TitlePrefabsWhileIdle': failed: Object reference not set to an instance of an object.` No `made while the title idles` and no `handed over` line (title sat 16 s). Continue: `Load timing: hitch 1765 ms`, `Resume` 1.91 s (switch off, n 1: hitch 1773, Resume 1.92). Only 1 load each (off, on); 3 + 3 not done because the patch never applied. Likely location: `src/Game/TitlePrefabs.cs` `Apply` (the `harmony.Patch(_one, prefix: pre)` / `GetMethod("Prefix")` lines), or the patched overload; not read further.
- **Step 5 (T-0799 caves):** 1 exit (tp 428 78 -4 from the Cave 6 spot), not 2. `GC.CollectionCount(0)` read 88 at the exit and the frames right after (the bridge's calls ran in one frame, so no per-frame stamps), 92 three seconds later: +4 GCs, and no `Load timing: GC.Collect by` line in the window; the named line is `UnloadUnusedAssets by SceneUnloadInCave.DelayedCleanUp: 751 ms, 43 frame(s), longest 136 ms` (same for GreebleZonesManager.DelayedCleanUp), then `hitch 368 ms`. So the 4 GCs have no named caller. ILScan `refs GC::Collect`: no hit in SceneUnloadInCave / GreebleZonesManager / dragAwayCutScene; `refs UnloadUnusedAssets` (ResourcesHelper.UnloadUnusedAssets) is called from GreebleZonesManager::DelayedCleanUp, PlayerStats/<dragAwayCutScene>.MoveNext and SceneUnloadInCave::DelayedCleanUp. Per-frame correlation with the 113-126 ms frames NOT done.
- Clean-up: cfg restored from the pre-test copy, categories.txt unchanged, Slot1 / Slot3 identical to `*.deter-backup-pr60r7` (the backup folders are left in SinglePlayer: my rm was blocked by a safety check; delete them by hand), full Dev pair from main-473 deployed, game closed, pr60-check back at eeb7223c, lock freed.

## Round 7, rest / Round 8 (forest-tester, 2026-12-17, EXPO off since 2026-12-16 - every timing below is without the EXPO profile)

### T-0838 step 1 (40a5be9b, Dev run file alone, sampler, P12a site 5 = planecrashPos2, n 1 each; `set static:ForestOverlay.Game.NewGameStart FlightExtra N` at the title via R3_SET; fields at control+35, since = sampler `since_plane` at control)
| FlightExtra (game s after the plane is down) | trees | CGR | slots | since plane at control |
|---|---|---|---|---|
| 0 | 79 | 489 | **498** | 8.08 s |
| 0.1 | 79 | 489 | **498** | 8.15 s |
| 0.25 | 82 | 494 | **1192** | 8.17 s |
| 0.5 | 79 | 489 | **1198** | 8.43 s |
| 1 | 79 | 489 | 1198 | 8.68 s |
| 2 | 79 | 489 | 1198 | 9.15 s |
| 4 | 79 | 489 | 1198 | 10.41 s |
| 8 | 79 | 489 | 1198 | 13.07 s |
Slots flip from 498 to ~1198 between 0.1 and 0.25 game s of x1 after the plane is down; 0.5 s gives the full 1198 (vanilla 1198-1242) for +0.35 s to control over FlightExtra 0 (n 1 each, noisy). Trees/CGR unchanged. (Log line at 8: "x1 until the plane was down (4.0 s real) and 8.0 s of game time after".) Zone dump (step 2): see below if run.

Zone dump (T-0838 step 2), FastForward 1 at site 5, bridge poller (the 21 zones of zones-ff1-not-x3.tsv matched by position, `GreebleZone.instances.Length` + camera + Time.time every ~0.2 s wall = 0.2 s game time at x1): INCONCLUSIVE. Three tries: the zones are not visible to `type GreebleZone` until the scene is up (first match at game Time.time ~12.9, wall 13 s after the launch, camera at (154.8, 108.8, 472.5) on the way in, 380 m before the crash site at (240.7, 70.7, 853.1)); at the first successful read the arrays already counted 21/21 on the first poll, then 14/21, 28/21 (my reply-count regex overlapped), 21/21, so I cannot say when each got its array. The poll cannot see the zones before the plane's flight is well under way, so "when the 21 zones get arrays" would need the poller started inside the scene load (or a plugin-side log of the first non-null `instances` per zone). The slots table above (flip between 0.1 and 0.25 s of x1 after the plane is down) is the usable result.

### Main side T-0839 (main-473 7f0d13a4, v0.24.473 Dev pair, MeasureModules on, 100% features on, Continue Slot 1 from the title, a fresh launch each, `_nextSlowReport.Clear` every ~0.2 s for 40 s; EXPO off)
| load | `Slow tick: 'collectibles'` (ms, in order) | Perf (30 s) overlay-tick max |
|---|---|---|
| 1 | 16.4, 53.4, 21.2 | 53.41 |
| 2 | 19.6, 55.8, 19.2 | 55.88 |
| 3 | 5.5, 68.6, 19.7 | 68.64 |
No `Collectibles refresh:` lines on main (the line is the PR's). Round 6 main: 51.7-67.3 - same.

### Round 8 T-0839 (PR head 7152f4f8, Dev pair, same set-up; the tab's "Overlay features" box answered with A + Enter first: EVERYTHING)
| load | `Slow tick: 'collectibles'` | Perf (30 s) overlay-tick max | `Collectibles refresh:` |
|---|---|---|---|
| 1 | 5.0 | 5.07 | none |
| 2 | none (max <= 5.0) | 5.00 | none |
| 3 | none | 7.15 | none |
**PASS: collectibles tick max under 10 ms (5.0, 5.0, 7.15 against main's 53-69 and the 19.9-25.9 of round 7).** The module ran (`Nature guide: 43 entries` logged in loads 1 and 3). Collectibles tab (shot after load 3, `mcp-120311-906.png`): nature guide 35 / 43, to-do 18 / 21, Megan drawings 4 / 4, Timmy drawings 5 / 8, FOUND 142 / 201 - the same as after the first Continue (`mcp-115800-108.png`, the guide before the first load of the session) and after the death reload.

### Death reload on the PR build (7152f4f8, OnDeath = ReloadSave, QuickLoadSkipMenu true)
`Stats.KillPlayer` on the SURFACE also gives the game's own scripted death (player moved to (-682, 104, 1101), no reload): it is not the Fell path. `LocalPlayer.Stats.Fell` (the sampler's "die") does: log `Death (Capture, ReloadSave): reloads the save`, `Quick-load: loading slot 1 from in game (no menu)`, `Load 2 finished: Mono heap 584 MB`, `Nature guide: 43 entries` parsed again. Collectibles tab after the reload (`mcp-121044-348.png`): 35 / 43, 18 / 21, drawings 4 / 4 and 5 / 8: **PASS**. A `Slow tick: 'deaths' took 405 ms - a garbage collection ran inside it` during the reload.

### T-0795 (7152f4f8), switch `TitlePrefabsWhileIdle = true`: FAIL, cause found
Apply now works: `Performance: the title's prefab request patches LoadAsync(string); LoadAsync(string, Type) is an internal call, left alone.` / `Performance patch 'TitlePrefabsWhileIdle': on.` But no `made while the title idles` line in 35 s at the title with no input, no `handed over`; Continue still `hitch 1766 / 1759 ms`, `Resume` 1.91 s (n 2 on; off n 1 in round 7: 1773 / 1.92 s). Probe at the idle title: `TitlePrefabs._madeThisTitle = True`, `_ready = null`, `_madeAt = 0`, `GameLoading.Now = True`, `AtTitleScreen = True`, `Input.anyKey` False, mouse still. So `Tick` returns at `if (GameLoading.Now) { _madeThisTitle = true; return; }` (src/Game/TitlePrefabs.cs, in Tick): GameLoading.Now is already true at the idle title (the title's own scene load / PreloadSerializerPrefabs), so the request is never made. 3 + 3 loads not done (nothing to compare). Die -> title -> Continue not done for this switch.

### Other
- e2e `--smoke` on the PR pair: 2/2 journeys pass (launch 32 s, restart 8 s); its hygiene check flagged my restored cfg being regenerated by the plugin (new default keys), not a plugin fault. Report tests/e2e/reports/20261217-121051.smoke.md (not committed).

## Round 9 (PR 64 head 7db31881; forest-tester, 2026-12-17, EXPO RAM profile OFF since 2026-12-16 - every timing below is without it; v0.24.473 Dev)

Set-up: Slot1 / Slot3 copied to `*.deter-backup-pr64r9` (diff -rq identical after, removed), cfg + categories.txt backed up and restored (cmp identical), CheckAtStartup / RefreshAutomatically false, SendRuns / SendRunAttempts already false. Continue by `TitleScreen.OnSlotSelection 1` over the bridge (handle #274354, destroyed after a game-over title: re-read with `type TitleScreen`), fresh launch per Continue, title idle 10 s before it.

### T-0795 (Dev pair, `TitlePrefabsWhileIdle` on vs off; Continue Slot 1, hitch = the `Load timing: hitch` line right before Resume)
| switch | n | hitch in the load (ms) | `Resume` timer |
|---|---|---|---|
| off | 1 / 2 / 3 | 1777 / 1771 / 1799 | 1.92 / 1.92 / 1.99 s |
| on | 1 / 2 / 3 | none in the load (the 1761-1780 ms freeze is at the idle title: `made while the title idles (1761 / 1763 / 1778 ms)`) | 130 / 130 / 152 ms |
- Each on load logs `the title's prefab request handed to the game's loader (made 18.6 / 10.0 / 11.1 s before)`. **PASS**: made at the idle title, handed over, Resume 0.13-0.15 s, the in-load hitch gone (the freeze moved to the title). Load works: scene ForestMain_v08, player at (428, 78.48, -3.99), axe held, HUD up (shot r9-on1-ingame); a placed structure was not found by name (Craft_Structure / BuildingHealth 0 objects; Slot 1 is the endgame-lab save) - NOT CHECKED beyond the player and the HUD.
- Die -> game over -> title (OnDeath GameDeath, `Stats.Fell` x2): title visit 2 logs `made while the title idles (1765 ms)`, Continue from it logs `handed ... (made 58.0 s before)`, Resume 307 ms, Load 2 finished. **PASS**.
- Death reload through the title (OnDeath ReloadSave, QuickLoadSkipMenu false, switch on): the plugin presses the load itself: no request made, no `handed` line, Resume 2.07 s, Load 2 finished - as the PR says (a plugin press stops the request); no extra freeze.
- Death reload in place (OnDeath ReloadSave, QuickLoadSkipMenu true, `Stats.Fell`), hitches in the reload on / off: 481, 1058, 704, 299, 447 ms / 420, 1064, 706, 301, 444 ms; Activation 6.56 / 6.57 s. **PASS**: no extra freeze with the switch on, and no prefab request involved.
- Run start from the title (`newrun any-newgame-test Normal planecrashPos2`, run file alone, switch on, 10 s idle first): the `made` line is from the idle title before the press; after the press no further `made` and no `handed` line in that load (the new-game path never calls LoadAsync(string)). **PASS** (the press was not inside the 3 s window, so "a made line cancelled by the press" is untested).

### T-0838 at the default 0.5 (Dev run file alone, sampler, drivers as round 6; fields at control+35, since = game seconds from the plane to control)
| step | site / path | n | trees | CGR | slots | place x, z | since plane at control |
|---|---|---|---|---|---|---|---|
| 1 | 5, P12a fresh | 2 | 79, 79 | 489, 489 | **1198, 1198** | 239.745, 851.19 | 8.34, 8.42 s (round 6, 498 slots: 8.11) |
| 2 | 8, P12b after a Slot 3 load | 2 | **178**, 180 | 418, 421 | 612, 612 | -245.983/-245.986, 415.014/415.02 | 8.64, 8.52 s (round 6 after a load: 8.1-8.25) |
| 3 | 4, P12a fresh | 2 | 127, 127 | 433, 433 | 643, 643 | 891.727/891.729, 349.768 | 8.44, 8.36 s |
- Control line of every start reads `x1 until the plane was down (3.9-4.1 s real) and 0.5 s of game time after`. Manual start at site 5 (bridge): control after 12.0 s (fast-forward 8.3 s real).
- Step 1 PASS (1198, vanilla 1198-1242). Step 3 PASS (127). Step 2: 180 PASS, **178 is 1 tree under vanilla's 179-185** (round 6 gave 179-180 x5; n 2 here): within the noise of that table, flagged. Cost of 0.5: about +0.3-0.4 s to control against round 6.
- The driver stopped after the first P12b sample on its own `attempt 1 ended - reset` check (known, round 4): one call per sample, s8 and s8b.

### Smoke
`python scripts/e2e.py --smoke --by forest-tester` on the PR pair: 2/2 journeys pass (report tests/e2e/reports/20261217-130538.smoke.md, not committed); hygiene lines all ok.

### Clean-up
cfg and categories.txt restored identical, sampler removed, Slot1 / Slot3 identical and backups removed, main-473 (7f0d13a4) Dev pair deployed, game closed, pr60-check back at eeb7223c, lock freed.

## Round 10 (PR 64 head 5dee4ea8; forest-tester, 2026-12-17, EXPO RAM profile OFF since 2026-12-16 - every timing below is without it; v0.24.473 Dev pair)

Set-up: Slot1 / Slot3 backups `*.deter-backup-pr64r10` (identical after, removed), cfg + categories.txt restored identical, CheckAtStartup / RefreshAutomatically false, uploads off (bridge `uploads off`; SendRuns / SendRunAttempts already false). Switches toggled over the bridge: `call static:ForestOverlay.Game.PerfPatches _self.Toggle 27` (MainCameraOncePerFrame) / index 28 (SaveLoadCleanupsOnce, via the cfg for step 3). Continue: `TitleScreen.OnSlotSelection 1`; step 3 driver scratch `ld.py` (a game restart per load, GC.CollectionCount(0) / GetTotalMemory over the bridge, control = the `Load N finished` line).

### Step 1, T-0798 counts: PASS on the Apply line, aim not testable
- Apply: `one Camera.main lookup a frame for 5 of 5 readers; 62 other readers counted, not cached (IL scan 121 ms, scan and patches 295 ms)`, `'MainCameraOncePerFrame': on`.
- `Main camera cache:` at the start area (428,78,-4), cannibal family spot (523,56.3,10) and cave 6 (1283.92,-70.59,612.88): **0.0 calls a frame, 0.00 lookups a frame** in every 30 s window (8000-9300 frames); only `NGUITools.FindCameraForLayer (not cached) 0.0` and `gooseController.Start / StarField.InitializeStarfield (not cached)` appear at 0.0, none runs every frame. The cached readers do not read `Camera.main` every frame at these places: `mutantVis.Update` counted 42 calls in 12 s next to the active babies at (1040,54,478) (about 0.01 a frame, counting works), AfsGrassDisplacementController.Update and VirtualCursor.LateUpdate 0 in 12 s. The "~11 calls a frame" of the perf notes (counts of live instances) does not hold: the readers return before the lookup.
### Step 2, T-0798 A/B (`Frame (30 s)`, 3 windows a place, in-game order; ms/frame)
| place | on | off |
|---|---|---|
| start area | 3.66 / 3.74 / 3.74 | 3.70 / 3.78 / 3.80 (a 4th 3.80) |
| cannibal spot | 3.65 / 3.57 / 3.66 | 3.67 / 3.65 / 3.66 |
Gain about 0.03-0.06 ms a frame at the start area, 0.0-0.03 at the cannibal spot, against the ~0.25 expected: inside the window-to-window noise (0.1). Follows from step 1 (almost no calls to save). Parity sampler: NOT CHECKED (turn budget; `config/ParitySampler` is empty, no sampler build on this machine).
### Step 3, T-0794 A/B (Slot 1 Continue from the title, `SaveLoadWaitAtFullSpeed` OFF, one game restart per load, `LoadCleanups.Skip` false = count only vs true; n 4 + 4, one off load (A1) has a wrong control stamp so its GC/heap columns are not used; 5 each was not reached, turn budget)
| load | Skip | Activation | GC.Collect in the load | GCs title -> +12 s | GCs control -> +60 s | heap at +100 s (2 reads) |
|---|---|---|---|---|---|---|
| A1 | false | 6.56 s | ran 3 (244 ms) | 19 | - | (330 MB, off) |
| A2 | false | 6.55 s | ran 3 (236 ms) | 19 | +1 | 313.5 / 313.7 MB |
| A3 | false | 6.62 s | ran 3 (244 ms) | 19 | +1 | 327.4 / 327.6 MB |
| A4 | false | 6.54 s | ran 3 (230 ms) | 19 | +1 | 316.3 / 316.5 MB |
| B1 | true | 6.54 s | ran 0, held 3, one at the 0.5 s wait (91 ms) | 17 | +1 | 316.2 MB |
| B2 | true | 6.61 s | same (89 ms) | 17 | +1 | 317.2 / 317.5 MB |
| B3 | true | 6.52 s | same (90 ms) | 17 | **0** | **442.8 / 443.0 MB** |
| B4 | true | 6.52 s | same (92 ms) | 17 | +1 | 321.0 / 321.2 MB |
Every `Load clean-ups:` line with Skip true says `ran a GC.Collect at the 0.5 s wait` (the right placement, none at the load's end); the sweep is 1 in both (0 ms to start).
- Activation: on 6.52-6.61 (mean 6.55) vs off 6.54-6.62 (mean 6.58): **no real drop (0.03 s, noise)** although the 3 GCs (about 240 ms) become one (about 90 ms): the 0.5 s wait absorbs it. 2 fewer GCs by +12 s (17 vs 19). No extra GC in the first 60 s of play (0 or +1 in both). Heap: B1/B2/B4 equal to off (316-321 vs 313-327), **B3 443 MB** (no GC ran in that 60 s, so the heap stayed at the post-load level; off loads always had one). **Verdict: FAIL on "Activation goes down" (no change) and on "heap no higher" in 1 of 4 on-loads; placement and no-extra-GC pass.**
### Step 4, death reload with the switch on: PASS
Cfg `OnDeath = ReloadSave`, `QuickLoadSkipMenu = true`, `SaveLoadCleanupsOnce` on, Continue Slot 1, `Stats.Fell`: `Death (Capture, ReloadSave): reloads the save`, `Quick-load: loading slot 1 from in game (no menu)`, `Load clean-ups: GC.Collect ran 0, held 3; ... ran a GC.Collect at the 0.5 s wait (126 ms)`, Activation 6.68 s, `Load 2 finished: Mono heap 433 MB`. Player back at (428, 78.48, -3.99), timeScale 1, shot `pr64r10-deathreload.png` (forest, HUD, normal). 
### Step 5 (schedule the GcHammer rig): step 3 did NOT pass, so not yet worth the overnight run unless the author accepts "same Activation, fewer GCs" as the goal.
### Smoke
`python scripts/e2e.py --smoke --by forest-tester` on the PR pair: 2/2 pass (report tests/e2e/reports/20261217-143648.smoke.md, not committed).
### Clean-up
cfg / categories restored identical, Slot1 / Slot3 identical and backups removed, v0.24.474 Dev pair deployed from main-474 (678b43d8), game closed, pr60-check back at eeb7223c, lock freed.
