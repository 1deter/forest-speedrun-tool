# PC tester "tester-1", 2026-12-24 from 03:48 UTC: IL for I-1170, T-2153, T-2151, v0.24.502 cost

No game for the three IL reads (tester-2 was playing on the copy). `il/dump.sh` makes the listings again.

**The listings named below (`il/*.txt`, `il2/*.txt`) are not on main** (merge thread, 2026-12-24): about 8,900 lines of the game's own code, and the
repository is public. Run `il/dump.sh` for them; the answers are in the notes.

## I-1170: files

- `il/playerEnterCaveAction-type.txt`, `-body.txt`: every field and method, with `<doCave>c__Iterator0` (its only nested type).
- `il/callers-refs.txt` (references by member: only the type itself), `callers-strings.txt` (string messages, also looked for in the
  firstpass and UnityScript assemblies: none there), `callers-bodies.txt` (those methods whole). The one real caller is `activateCave.Update`; the
  others only hash the name `enterCave`. `doCave` invokes `resetCaveParams` by name.
- `il/activateCave-type.txt`, `activateCave-Update.txt`.
- `il/playerAnimatorControl-exitClimbMode.txt`; `writers-enteringACave.txt`, `writers-useRootMotion.txt`, `writers-lockGravity.txt` (every
  writer in the game), `playerAnimatorControl-writers.txt` (its own writers whole).
- `il/exitClimb-*`, `CaveTriggers-*` (it has `OnTriggerEnter`, `Update`, `CaveDoorRoutine`, no Stay or Exit), `CaveDoor-OnTriggerExit.txt`,
  `FirstPersonCharacter-LockView.txt`, `-UnLockView.txt`, `CaveMapDrawer-*`.
- `log-quickload-0.6s.txt`, `log-quickload-1.0s.txt`, `log-quickload-after-exit.txt` (v0.24.502's build d164887a2, whole lines).
- `exceptions.txt`: all that was kept of the two stacks. The plugin's line cuts a stack, and the Unity log of that start is gone.

## T-2153

Answers in `tasks/notes/T-2153-answers.md`; listings and scripts in `il2/`.

## T-2151

Who calls the timers directly: `tasks/notes/T-2151-callers.md`.

## T-2092 item 8, the game alone on the PC (04:10 to 04:45 UTC): PASS

Main install, exe start, Steam closed, saves folder 0 (borrowed Slot 1), 1920x1080, sends off, key and token empty. `new` = d164887a2 (v0.24.502's build, calls itself v0.24.501), `old` = 624ae72d1 (v0.24.499).
Three runs each: 36 buildings with ten lit fires and a large cabin; all lines in `cost-new.txt`, `cost-old.txt`.

| T-1588 | new | old | Verdict |
|---|---|---|---|
| 32, worst reading in the first 3 s beside the fires | 0.492, 0.409, 0.403 ms | 0.486, 0.368, 0.377 ms | **PASS**, 0.04 ms at most (0.5 allowed) |
| 32, mean there | 0.208, 0.176, 0.176 ms | 0.188, 0.177, 0.174 ms | |
| 35, the cabin breaks (0.5 s), mean / worst | 0.183 / 0.373 ms | 0.223 / 0.704 ms | **PASS**, not slower; broken once a build |
| 35, the minute after, mean / worst | 0.173 to 0.176 / 0.379 ms | 0.177 to 0.212 / 0.581 ms | **PASS** |

The old build's third run was slower throughout (0.21 instead of 0.18 ms, before the break too), so "faster now" is not shown. The first run after a start is the slowest on both.

**T-1670 short step 6** (new build; a 45 s run with the menu, OPTIONS and its pages; `tools/ps.py`, `SpikeMs 20`; three loads of the save, WATCH twice after each):

| | after load 1 | load 2 | load 3 |
|---|---|---|---|
| WATCH as the first thing | 589 ms | 431 ms | 456 ms |
| WATCH again | 275 ms | 297 ms | 266 ms |

One frame, the first after WATCH (705 ms was beside another game). **No freeze where the menu first shows**: 22 ms once, about 3.7 s in, only the first time after a start of the game, and 22 ms once about where OPTIONS slides in;
under 20 ms in the other five. By the spikes' frame numbers, not by pictures. 0 exceptions in this start's log; card 91 with 407 pieces, none "not in the game yet".

## NOT done (stopped at the session's 250k context cap)

- **T-1712-control: not begun in game.** The logger is ready and compiles, never run: `tools/Ctl.cs.txt`, built as `ctl\out\Ctl1.dll` in the scratchpad.
- The tag and smoke of v0.24.502.

## How to go on

- Scratchpad `C:\Users\user\AppData\Local\Temp\claude\s\321666367969\scratchpad\r` (everything of the session before, ids replaced). Copy it without `bak` and `keep`, replace `321666367969\scratchpad\r` and
  `clever-khorana-1abc13`, take your own `bak` (config, plugins, patchers, LogOutput.log, steam_appid.txt, `saves\TheForest`, `appdata\runner.txt`).
- In a new worktree build the bridge's command line twice: `python scripts/build-mcp.py`, and `dotnet build tools/BridgeMcp -c Release -o tools/BridgeMcp/bin/cli`. Without the second every `b8` script stops at once.
- `ILScan` needs `FOREST_MANAGED_PATH=C:/Program Files (x86)/Steam/steamapps/common/The Forest/TheForest_Data/Managed` (the G: path in CLAUDE.md is gone).
- Start: `steam.exe -shutdown`; `slot1-out` as `0\SinglePlayer\Slot1`; `python t/tools/spots0.py`; `bash t/tools/tc.sh`; `bash t/tools/go2.sh f502 false` (35 s to a playable slot 1).
- **The control measurement**, per process: load the dll as `mp/cell3.py` line 3 does (three bridge lines), then
  - `call static:Ctl1 Sw MergeAssetUnloads false` and `Sw CaveEntrySkipSweep true` set G / M / S live;
  - one entry: `tp 598.94 69.11 940.89 104`, `wait 6`, `call static:Ctl1 Arm <file> 12 false`, `axis Vertical 1 14`, `wait 2.7`, `press Take` (`mp/foot.py` lets go of forward before the door; here it stays held),
    `wait 13`, `call static:Ctl1 Left`. For a mouth walked through: `Arm <file> 12 true` starts at the cave state.
  - A row a frame: `f ut rt t udt run x y z vx vz flags`; `ut` = the frame's start in real time, `udt` = the length of the frame before, `run` = the run timer; flags 1 enteringACave, 2 FpCharacter enabled,
    4 MovementLocked, 8 kinematic, 16 in cave state, 32 Locked. The header has `maxdt`: 0.3333 or 9, see T-1712-control.md.
  - From the IL: the end of `doCave` sets `enteringACave` false, `FpCharacter.enabled` true and `isKinematic` false in one frame, so control back should be the first frame after it with a horizontal move. To be proved first.
  - State 1 (new game): `TitleScreen.OnSinglePlayer`, then `OnNewNormalGame` by bridge from a fresh start (names from the listing, not tried). State 3: the three `[Fixes]` false with `cfg.py` before the start.
  - The run timer needs a spot whose start lies before the door: write one into `my-segments.txt` as `spots0.py` does.
- Back: move Slot1 out, `python restore.py`, read the list, `restore.py go`, `realreg.ps1` against the start, Steam with `launch_out.py steam` from the terminal panel.

## End
Game closed. Release files of v0.24.501 installed (hashes equal), config, plugins, patchers, saves, runner.txt, LogOutput.log and `steam_appid.txt` equal to the start, borrowed save out,
real registry view equal (window 2560x1664), Steam started again. Nothing sent. No new ids used.
