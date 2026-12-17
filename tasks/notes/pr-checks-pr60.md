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
