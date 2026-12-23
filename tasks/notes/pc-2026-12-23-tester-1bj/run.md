# PC tester "tester-1", part 52, 2026-12-23: b943a754 (Dev), the author's own reports

Main install, Slot 1, started through Steam, 1920x1080 window. Goes on from part 51 (`pc-2026-12-23-tester-1bi`, claude/project-thread-0z61ih). Stopped at the 250k context cap: about 100k went into setup and reading.

| Item | Result |
|---|---|
| PR 142 step 29, LINES off in a replay | PASS. Third person at 1:40 of a new run: on shows line, dot, label; off none, figure and buildings stay; on again, back. `ln_all.jpg` (left on, right off; top opacity 100, bottom 10) |
| Step 30, Opacity 10 | PASS. Figure and finished buildings as at 100, also with the live buildings destroyed, so that only the replay's copies stood there (`bl_all.jpg`: bare, 100, 10); line faint. Views > REPLAY preview: hand and hut solid, event markers faint |
| T-1520, partly | FAIL on three icons, below |
| Steps 27, 28; the rest of T-1520; T-1193; T-1418 | NOT STARTED |

## T-1520: three icons missing in the replay
Live left, replay right in `v_all.jpg` (sought while paused); `w_all.jpg` the same places while it plays, about 1.5 s later. Run `20261223_054258_162.935.run.fpk` (here).

| Run time | Live | Replay |
|---|---|---|
| 97.7 s, log holder with a log in the hand | log picture, yellow arrow, key V | none of them |
| 109.9 s, leaf shelter, log in the hand | picture above V, keys V and Z, the drop icon with G | V, Z, drop icon; no picture above V |
| 129.9 and 134.3 s, repair with the hammer | ring (white, yellow in the swing) and mouse picture | mouse picture only |

- Log: `Replay cards: watching 289 piece(s)`; `the run recorded 36 state(s) of 32 piece(s), 134 change(s)`; `card 7 with 14 piece(s)`, `card 8 with 6`, `card 9 with 12`. Nothing "not found", no exception line in the log.
- By IL the holder's is `HudGui.HolderWidgets[]` (`ItemDualActionWidget`), the ring `HudGui.RepairIcon` (`RoundStepProgressBarWidget`). NOT known: whether they are missing in the file or only when shown. The run file answers that.
- Seen, not judged: the replay's hut and trap stood beside live ones still in the world (the spot has no start state).

## Still open, in order
1. Steps 27, 28 of PR 142.
2. T-1520: the count over a blueprint (no log, one in, C held, turning away), two blueprints in reach, a trap to reset, the bar, the bag at a blueprint, third person / FREE CAM, frame time with RecordActors on / off, size of the `u*` lines.
3. T-1193 step 2 and a run with a dive and the book; T-1418.

## How
- Tools: `C:\Users\user\AppData\Local\Temp\claude\s\350138479765\scratchpad\t\tools`; copy the folder, replace that id and the worktree name `admiring-curie-c0f437`, build `scripts/build-mcp.py`. `reset.sh` (config, sends off, dead site, speedrun.com key empty), `setup.sh` (spots), `deploy.ps1 <worktree>`, `stlaunch.sh`, `load.py 1`, at the end `back.py do config plugins patchers`. `bak` there is the released v0.24.492 state. `realreg.ps1` only reads the real registry.
- Spot `zzb1` (`zz-b1.txt` = `zz-bm.txt` with id zzb1, spawn 650 95.3 -690): open meadow. The R key restarts the spot: turn a blueprint with the bridge's `press Rotate`.
- `bb0.py place(kind, tp, build)`: blueprint by `CreateBuilding`, placed by `press Build`, finished by `Craft_Structure.Build`. Stand 15 m south of the place wanted.
- Log holder: at 640 -708.4 looking down, log by `AddItem 78`; the add key is V. Two logs were given, one was carried.
- Damage: `set <hut> BuildingHealth.Hp 25`, `call SpawnRepairTrigger`; hammer = item 257 (owned in Slot 1), not with a log in the hand; one or two clicks repaired it.
- Trap: `SprungTrap` made the deadfall drop, though `sprung` stayed False; `enableTrapReset` was called and the `resetTrigger` was active, 3.2 m from the player at 630.3 -704.6, and no icon was up. Go nearer.

## End
Game closed, lock free. Config, plugins (SHA256SUMS of v0.24.492), patcher, log and saves equal my starting copy; in the real registry only Unity's session times differ, window size still 2560x1664. The test run went out with the config. Nothing sent: sends off, site address dead.
