# T-0612 - the overnight A/B on the author's PC (started 2026-12-16 04:40)

forest-researcher, 2026-12-16. The rig of tasks/notes/T-0612.md (PR 49,
`e3df6101`) is **running unattended** on the PC. This note: what runs, how
to look, how to stop, how to put the install back. Nothing here is a result
yet.

## What is running

- **Driver:** `pythonw %LOCALAPPDATA%\ForestOverlay\t0612-results\driver.py 50 8 14`,
  PID 9780 at the start (the live one is in `t0612-results\driver.pid`),
  detached from the session that started it. It keeps the PC awake and the
  display on while it runs (SetThreadExecutionState).
- **Arms** (GcHammer `plan.txt`, one key a line, always `slot=3 hold=8 cycles=0`
  = one first load a launch, then quit):
  - **D** - the run file's defaults.
  - **L** - D + `nothreadedlog=1` (events.txt: `threaded log removed`).
  - **W** - D + `nostallwatch=1` (`stall watch aborted (alive False)`), only
    after D / L are done.
- **Blocks:** 50 first loads each, order `D L L D D L L D ...` for 8 pairs
  (400 loads an arm, 16 blocks), then `W D D W ...` until 14 h after the
  start (about 18:40 local). A launch takes ~38 s, a block ~32 min: D / L
  should be done about 13:15, then ~250 W + ~250 more D.
- Each block runs PR 49's `tools/GcHammer/rig.py <arm> 50 <minutes>`
  unchanged (a copy in `t0612-results\rig\`, with `scripts/launch-with-args.py`;
  the temp worktree is gone). The rig launches `TheForest.exe` itself and
  presses the launcher's Play.
- **It stops by itself** at 14 h, at a `STOP` file, after 5 launches in a row
  with no load, or after 2 blocks with no load. The game is then closed; the
  rig install stays until the restore.
- The game lock is held by `t0612-overnight-rig` (the restore frees it).
- The game window takes the screen every ~38 s: the PC is not usable for
  anything else meanwhile.

## The install (until the restore)

- `BepInEx/plugins`: **the released run file v0.24.449** (the release asset,
  SHA-256 `7fe54f2e...` = the note's build) + `GcHammer.dll` (built from
  `e3df6101`). No practice file, no Dev build, no bridge. Log:
  `Loading [ForestOverlay 0.24.449]`, `Practice pack: not installed`.
- Why .449 and not .469: it is the build the crash was measured on on this
  rig (1 / 69 first loads), so D's rate is known and D pools with the
  earlier arms; a D at 0 on .469 could not be told from "something in 20
  releases changed it". `Core/UnityErrorLog.cs`, `Core/StallWatch.cs` and
  `Game/LeakedThreads.cs` are identical in .449 and .469 (git diff, empty),
  so what L and W switch off is the code runners have now.
- The author's cfg, two lines changed: `[Site] Url = http://localhost:5085`
  (uploads go nowhere; `SendRuns = false` was already so) and
  `[Network] CheckAtStartup = false` - **new against the earlier arms**: with
  it on, every launch asks api.github.com (router rule 4; ~95 launches an
  hour). Log: `Update check: skipped at startup`. Both arms have it, so the
  A / B is fair, but D is not exactly rf-first: if D ends at 0 / 400, the
  startup requests are a suspect before anything else.
- Slot 3 is only loaded, never saved.

## Checked before leaving

- 3 D launches, then a 2-launch pretest with both switch-offs, then the real
  run's first launches: every one `launch -> continue -> ingame -> quit`, no
  hang. `threaded log removed` and `stall watch aborted (alive False)` are
  logged on v0.24.449 (pretest, `t0612-results\pretest\`).
- Crash folders: the rig's test (`YYYY-MM-DD_HHMMSS` + `crash.dmp`) lists the
  6 old folders in the game root; they are the baseline, a new one counts.
  The driver also copies that session's `LogOutput.log`, the plugin's
  `logs/` (unity.log: the `(off the main thread)` lines) and the last events
  to `t0612-results\crashes\<arm>-<folder>\` the moment the folder appears
  (the copy was self-tested; no real crash seen yet).
- Steam: its `Running` flag for the game (HKCU\Software\Valve\Steam\Apps\242760)
  is 1 while the rig's game runs and 0 again after a clean quit and after a
  kill - no "App Running" stuck, `steam.exe -shutdown` not needed so far.
  `blocks.jsonl` records the flag after every block, `driver.log` at the end:
  if the last one is `0x1` with no game running, Steam is stuck and needs
  `steam.exe -shutdown`.

## Look, stop, restore (PowerShell)

```powershell
python $env:LOCALAPPDATA\ForestOverlay\t0612-results\progress.py   # loads, crashes, hangs per arm, Fisher p for D vs L, is it running
python $env:LOCALAPPDATA\ForestOverlay\t0612-results\stop.py       # stop now (driver, rig, game); the install stays
python $env:LOCALAPPDATA\ForestOverlay\t0612-results\start.py 50 8 14   # start again after a stop (appends; the order starts at D again)
python $env:LOCALAPPDATA\ForestOverlay\restore-t0612.py            # stop + put everything back + free the game lock
```

Files in `%LOCALAPPDATA%\ForestOverlay\t0612-results\`: `rig-D.jsonl`,
`rig-L.jsonl`, `rig-W.jsonl` (one JSON line a launch, the rig's own),
`blocks.jsonl` (one line a block: arm, loads, ingame count, crashes, hangs,
switch-off lines seen, minutes), `crashes.jsonl` + `crashes\`, `driver.log`
(start, end and why).

**Restore** puts back, from `%LOCALAPPDATA%\ForestOverlay\backup-t0612`
(taken with the game closed, file counts and bytes checked): the whole save
folder (`LocalLow\SKS\TheForest`, every slot), the whole `BepInEx/config`
(1912 files, 1.7 GB; categories.txt also as its own copy), `BepInEx/plugins`
(the Dev pair that was installed: `ForestOverlay.dll` 75fd5bcc...,
`ForestOverlay.Practice.dll`, `.dll.bak`), `BepInEx/patchers`, and
`HKCU\Software\SKS` (deleted, then imported from the export). It mirrors, so
`GcHammer.dll`, `config/GcHammer` and the two cfg edits go. It first copies
`config/GcHammer` (events.txt), the plugin's `logs/` and `LogOutput.log` to
`t0612-results\at-restore-<time>\`. The results folder and the new crash
folders in the game root stay.

## Reading the result

- Expected if the rate holds (~1.5-2 %): 6-8 crashes in D's 400. L at 0 with
  D >= 5 names the threaded listener (Fisher p < 0.05); L crashing like D
  sends it to the switch bisection (T-0612.md, build plan step 3).
- Each crash: symbolize `crash.dmp` (`scripts/symbolize-crash.py <dmp> <exe>
  --threads`) - only `mono.dll+0x1528b5` / `+0x15252d` in the liveness walk
  is this crash; count others apart.
- **A caveat on arm L** (IL of this install's UnityEngine.dll, 5.6.5, via
  `ilscan body ... --asm UnityEngine.dll`; the native half is not readable):
  `Application.CallLogCallback(string, string, LogType, bool
  invokedOnMainThread)` is the one managed entry: it gets the message and
  stack already as managed strings, calls `s_LogCallbackHandler` only when
  the flag is true, then `s_LogCallbackHandlerThreaded` if not null. Both
  events' `add` call the same `SetLogCallbackDefined(true)`; `remove` never
  clears it. So the flag parameter means native code calls this off the main
  thread too, and - if it does so whenever a callback is "defined" -
  BepInEx's own `logMessageReceived` subscription already puts those string
  allocations on the loading thread in vanilla + BepInEx (0 / 116). Arm L
  then removes only the call into `OnMessage` (which returns at once for
  Log / Warning), not the marshalling T-0612.md's table blames. L equal to D
  would say little about "allocation on the loading thread"; L at 0 would
  still name the listener. Not proved live (it needs a count of off-thread
  `CallLogCallback` calls with and without the plugin).
